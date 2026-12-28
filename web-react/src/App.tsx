import { useState } from 'react'
import type { CustomerResponse } from './api/customerApi'
import RegistrationForm from './registration/RegistrationForm'
import SuccessScreen from './success/SuccessScreen'
import ThemeToggle from './theme/ThemeToggle'
import './theme/theme.css'

export default function App() {
  const [customer, setCustomer] = useState<CustomerResponse | null>(null)
  return (
    <main className="page">
      <header className="page-header">
        <h1>Customer registration</h1>
        <ThemeToggle />
      </header>
      {customer ? <SuccessScreen customer={customer} /> : <RegistrationForm onSuccess={setCustomer} />}
    </main>
  )
}
