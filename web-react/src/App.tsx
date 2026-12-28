import { useState } from 'react'
import type { CustomerResponse } from './api/customerApi'
import RegistrationForm from './registration/RegistrationForm'
import SuccessScreen from './success/SuccessScreen'

export default function App() {
  const [customer, setCustomer] = useState<CustomerResponse | null>(null)
  return (
    <main>
      <h1>Customer registration</h1>
      {customer ? <SuccessScreen customer={customer} /> : <RegistrationForm onSuccess={setCustomer} />}
    </main>
  )
}
