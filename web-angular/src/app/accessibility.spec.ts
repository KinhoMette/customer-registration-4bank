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

  it('has no critical or serious violations on the empty form', async () => {
    expect(root.querySelector('form')).not.toBeNull();
    expect(await seriousOrCritical(root)).toEqual([]);
  });

  it('has no critical or serious violations in the error state', async () => {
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
