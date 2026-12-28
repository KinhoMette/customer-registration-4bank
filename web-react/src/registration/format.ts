// Input masks and format conversions only. No validation: the API decides what is valid.

const digitsOnly = (value: string): string => value.replace(/\D/g, '')

export function maskDate(value: string): string {
  const d = digitsOnly(value).slice(0, 8)
  if (d.length <= 2) return d
  if (d.length <= 4) return `${d.slice(0, 2)}/${d.slice(2)}`
  return `${d.slice(0, 2)}/${d.slice(2, 4)}/${d.slice(4)}`
}

export function maskSsn(value: string): string {
  const d = digitsOnly(value).slice(0, 9)
  if (d.length <= 3) return d
  if (d.length <= 5) return `${d.slice(0, 3)}-${d.slice(3)}`
  return `${d.slice(0, 3)}-${d.slice(3, 5)}-${d.slice(5)}`
}

export function maskPhone(value: string): string {
  let d = digitsOnly(value)
  if (d.startsWith('1') && d.length > 10) d = d.slice(1)
  d = d.slice(0, 10)
  if (d.length === 0) return ''
  if (d.length <= 3) return `(${d}`
  if (d.length <= 6) return `(${d.slice(0, 3)}) ${d.slice(3)}`
  return `(${d.slice(0, 3)}) ${d.slice(3, 6)}-${d.slice(6)}`
}

export function maskZip(value: string): string {
  const d = digitsOnly(value).slice(0, 9)
  return d.length <= 5 ? d : `${d.slice(0, 5)}-${d.slice(5)}`
}

export function maskMoney(value: string): string {
  const cleaned = value.replace(/[^\d.]/g, '')
  const dot = cleaned.indexOf('.')
  const intPart = (dot === -1 ? cleaned : cleaned.slice(0, dot)).replace(/^0+(?=\d)/, '')
  const grouped = intPart.replace(/\B(?=(\d{3})+(?!\d))/g, ',')
  if (dot === -1) return grouped
  const decimals = cleaned.slice(dot + 1).replace(/\./g, '').slice(0, 2)
  return `${grouped || '0'}.${decimals}`
}

export function maskCount(value: string): string {
  return digitsOnly(value).slice(0, 3)
}

export function maskAuthority(value: string): string {
  return value.replace(/[^A-Za-z]/g, '').slice(0, 2).toUpperCase()
}

/** "05/22/1988" becomes "1988-05-22". Anything else is passed on unchanged so the API reports it. */
export function usDateToIso(value: string): string {
  const match = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value)
  return match ? `${match[3]}-${match[1]}-${match[2]}` : value
}

/** "1,850.5" becomes 1850.5. Returns undefined for an empty or unparseable value. */
export function parseMoney(value: string): number | undefined {
  const cleaned = value.replace(/,/g, '')
  if (cleaned === '' || cleaned === '.') return undefined
  const parsed = Number(cleaned)
  return Number.isFinite(parsed) ? parsed : undefined
}

function pad(value: number, length: number): string {
  return String(value).padStart(length, '0')
}

/**
 * Subtracts years, then months, from `today` (browser local date) and clamps the day
 * to the month length. Returns an ISO date, or undefined when both inputs are empty.
 */
export function yearsMonthsToIsoDate(years: string, months: string, today: Date): string | undefined {
  if (years === '' && months === '') return undefined
  const y = Number(years || '0')
  const m = Number(months || '0')
  const totalMonths = (today.getFullYear() - y) * 12 + today.getMonth() - m
  const year = Math.floor(totalMonths / 12)
  const month = ((totalMonths % 12) + 12) % 12
  const daysInMonth = new Date(year, month + 1, 0).getDate()
  const day = Math.min(today.getDate(), daysInMonth)
  return `${pad(year, 4)}-${pad(month + 1, 2)}-${pad(day, 2)}`
}
