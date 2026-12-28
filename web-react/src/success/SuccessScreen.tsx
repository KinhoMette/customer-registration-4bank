import { useEffect, useRef } from 'react'
import type { CustomerResponse } from '../api/customerApi'

export interface SuccessScreenProps {
  customer: CustomerResponse
}

/** Customer ID, name, and the SSN masked as ***-**-1234. Nothing else sensitive is shown. */
export default function SuccessScreen({ customer }: SuccessScreenProps) {
  const heading = useRef<HTMLHeadingElement>(null)
  useEffect(() => {
    heading.current?.focus()
  }, [])

  const { givenName, middleName, familyName, suffix } = customer.name
  const fullName = [givenName, middleName, familyName, suffix].filter(Boolean).join(' ')

  return (
    <section aria-labelledby="success-heading" className="success">
      <h2 id="success-heading" ref={heading} tabIndex={-1}>
        Registration complete
      </h2>
      <dl>
        <dt>Customer ID</dt>
        <dd>{customer.id}</dd>
        <dt>Name</dt>
        <dd>{fullName}</dd>
        <dt>Social Security number</dt>
        <dd>{`***-**-${customer.ssnLast4}`}</dd>
      </dl>
    </section>
  )
}
