import { HttpErrorResponse, provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import {
  API_BASE_URL,
  CreateCustomerRequest,
  CustomerApi,
  CustomerResponse,
  ValidationProblem,
} from './customer-api';

// Fictitious data based on the contract example (docs/api/openapi.yaml).
const request: CreateCustomerRequest = {
  name: { givenName: 'Michael', middleName: 'Robert', familyName: 'Davis' },
  dateOfBirth: '1988-05-22',
  ssn: '987-65-4321',
  email: 'michael.davis@example.com',
  phone: '+1 (512) 555-0198',
  address: {
    street: '412 W 4th St',
    unit: 'Apt 12',
    city: 'Austin',
    state: 'TX',
    zip: '78701',
    livingSince: '2022-06-01',
  },
  housing: { status: 'RENT', monthlyPayment: 1850 },
  employment: {
    status: 'EMPLOYED_FULL_TIME',
    employerName: 'Example Technologies',
    jobTitle: 'Senior Systems Analyst',
    startDate: '2021-12-01',
  },
  grossAnnualIncome: 115000,
  governmentId: {
    type: 'DRIVERS_LICENSE',
    number: '00000000',
    issuingAuthority: 'TX',
    expirationDate: '2029-05-31',
  },
  creditInquiryConsent: true,
};

const response: CustomerResponse = {
  id: '3f2b8c1e-0000-4000-8000-000000000001',
  createdAtUtc: '2025-06-15T12:00:00Z',
  name: request.name,
  dateOfBirth: request.dateOfBirth,
  ssnLast4: '4321',
  email: request.email,
  phone: '+15125550198',
  address: request.address,
  housing: request.housing,
  employment: request.employment,
  grossAnnualIncome: request.grossAnnualIncome,
  governmentId: { type: 'DRIVERS_LICENSE', issuingAuthority: 'TX', expirationDate: '2029-05-31' },
};

describe('CustomerApi', () => {
  let api: CustomerApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: 'https://api.example.com/' },
      ],
    });
    api = TestBed.inject(CustomerApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('createCustomer posts the request body as is to /api/v1/customers', () => {
    let result: CustomerResponse | undefined;
    api.createCustomer(request).subscribe((r) => (result = r));

    const req = http.expectOne('https://api.example.com/api/v1/customers');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual(request);
    req.flush(response, { status: 201, statusText: 'Created' });

    expect(result).toEqual(response);
  });

  it('createCustomer passes a validation problem through as an HttpErrorResponse', () => {
    const problem: ValidationProblem = {
      type: 'https://example.com/problems/validation',
      title: 'Validation failed',
      status: 400,
      errors: [
        {
          field: 'address.zip',
          code: 'zip.invalid_format',
          message: 'ZIP code must be 5 digits or ZIP+4.',
        },
      ],
    };
    let error: HttpErrorResponse | undefined;
    api.createCustomer(request).subscribe({ error: (e: HttpErrorResponse) => (error = e) });

    http
      .expectOne('https://api.example.com/api/v1/customers')
      .flush(problem, { status: 400, statusText: 'Bad Request' });

    expect(error?.status).toBe(400);
    expect(error?.error).toEqual(problem);
  });

  it('getCustomer requests /api/v1/customers/{id} with an encoded ID', () => {
    let result: CustomerResponse | undefined;
    api.getCustomer(response.id).subscribe((r) => (result = r));

    const req = http.expectOne(`https://api.example.com/api/v1/customers/${response.id}`);
    expect(req.request.method).toBe('GET');
    req.flush(response);
    expect(result).toEqual(response);

    api.getCustomer('a/b').subscribe();
    http.expectOne('https://api.example.com/api/v1/customers/a%2Fb').flush(response);
  });
});
