import { Component, computed, input } from '@angular/core';

import type { CustomerResponse } from '../../api/customer-api';

/** Shows only masked data: the customer ID, the name, and the SSN as ***-**-1234. */
@Component({
  selector: 'app-success',
  styleUrl: './success.css',
  templateUrl: './success.html',
})
export class Success {
  readonly customer = input.required<CustomerResponse>();

  protected readonly fullName = computed(() => {
    const n = this.customer().name;
    return [n.givenName, n.middleName, n.familyName, n.suffix].filter(Boolean).join(' ');
  });
  protected readonly maskedSsn = computed(() => `***-**-${this.customer().ssnLast4}`);
}
