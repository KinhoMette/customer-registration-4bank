import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import axe from 'axe-core';

import { App } from './app';
import { TODAY } from './registration/registration-form';

// jsdom has no layout engine, so color-contrast cannot be computed here and is disabled.
// Contrast must be checked in a real browser.
async function seriousOrCritical(node: HTMLElement) {
  const results = await axe.run(node, { rules: { 'color-contrast': { enabled: false } } });
  return results.violations
    .filter((v) => v.impact === 'critical' || v.impact === 'serious')
    .map((v) => `${v.id}: ${v.nodes.map((n) => n.target.join(' ')).join(', ')}`);
}

describe('Accessibility (axe-core)', () => {
  let fixture: ComponentFixture<App>;
  let root: HTMLElement;
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: TODAY, useValue: () => new Date(2025, 5, 15) },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(App);
    root = fixture.nativeElement as HTMLElement;
    await fixture.whenStable();
  });

  const button = (text: string) =>
    Array.from(root.querySelectorAll('button')).find((b) => b.textContent?.trim() === text) as
      | HTMLButtonElement
      | undefined;
  const stepTitle = () => root.querySelector('#step-title')?.textContent?.trim();
  async function toStep(title: string) {
    for (let i = 0; i < 8 && stepTitle() !== title; i++) {
      button(button('Next') ? 'Next' : 'Review')!.click();
      await fixture.whenStable();
    }
    expect(stepTitle()).toBe(title);
  }

  it('has no critical or serious violations on the first step', async () => {
    expect(root.querySelector('form')).not.toBeNull();
    expect(await seriousOrCritical(root)).toEqual([]);
  });

  it('has no critical or serious violations on every step screen', async () => {
    for (const title of [
      'Contact',
      'Residential address',
      'Housing',
      'Employment',
      'Government ID',
      'Credit inquiry consent',
    ]) {
      await toStep(title);
      expect(await seriousOrCritical(root), title).toEqual([]);
    }
  });

  it('has no critical or serious violations on the review step', async () => {
    await toStep('Review');
    expect(root.querySelector('.review')).not.toBeNull();
    expect(await seriousOrCritical(root)).toEqual([]);
  });

  it('has no critical or serious violations with blurred-invalid fields and a flagged step', async () => {
    for (const id of ['name.givenName', 'dateOfBirth', 'ssn']) {
      const el = root.querySelector(`[id="${id}"]`) as HTMLInputElement;
      el.dispatchEvent(new FocusEvent('blur'));
    }
    await fixture.whenStable();
    expect(root.querySelector('[id="name.givenName-error"]')).not.toBeNull();
    expect(root.querySelector('[id="dateOfBirth"]')!.getAttribute('aria-describedby')).toContain(
      'dateOfBirth-error',
    );
    expect(root.querySelector('.stepper .step-flag')).not.toBeNull();
    expect(await seriousOrCritical(root)).toEqual([]);
  });

  it('has no critical or serious violations in the error state', async () => {
    await toStep('Review');
    root.querySelector('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
    await fixture.whenStable();
    http.expectOne((r) => r.method === 'POST').flush(
      {
        type: 't',
        title: 'Validation failed',
        status: 400,
        errors: [
          { field: 'address.zip', code: 'zip.invalid_format', message: 'ZIP code is not valid.' },
          { field: 'name.givenName', code: 'field.required', message: 'Given name is required.' },
          { field: 'unknown.path', code: 'x', message: 'Something else is wrong.' },
        ],
      },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();
    expect(root.querySelector('[id="name.givenName-error"]')).not.toBeNull();
    expect(await seriousOrCritical(root)).toEqual([]);
    http.verify();
  });
});
