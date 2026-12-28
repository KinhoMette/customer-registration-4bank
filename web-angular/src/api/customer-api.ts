import { HttpClient } from '@angular/common/http';
import { inject, Injectable, InjectionToken } from '@angular/core';
import { Observable } from 'rxjs';

import { environment } from '../environments/environment';
import type { components } from './schema';

export type CreateCustomerRequest = components['schemas']['CreateCustomerRequest'];
export type CustomerResponse = components['schemas']['CustomerResponse'];
export type Problem = components['schemas']['Problem'];
export type ValidationProblem = components['schemas']['ValidationProblem'];
export type FieldError = components['schemas']['FieldError'];

/** Base URL of the API, without a trailing slash. Defaults to the environment file. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => environment.apiBaseUrl,
});

const CUSTOMERS_PATH = '/api/v1/customers';

/**
 * Thin client for the customer endpoints in docs/api/openapi.yaml.
 * No validation or business rules here: the API decides. Errors are passed
 * through as HttpErrorResponse so callers can read the problem body.
 */
@Injectable({ providedIn: 'root' })
export class CustomerApi {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = inject(API_BASE_URL).replace(/\/+$/, '');

  createCustomer(request: CreateCustomerRequest): Observable<CustomerResponse> {
    return this.http.post<CustomerResponse>(`${this.baseUrl}${CUSTOMERS_PATH}`, request);
  }

  getCustomer(id: string): Observable<CustomerResponse> {
    return this.http.get<CustomerResponse>(
      `${this.baseUrl}${CUSTOMERS_PATH}/${encodeURIComponent(id)}`,
    );
  }
}
