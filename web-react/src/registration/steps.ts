/** Step titles equal the section display names, plus the final review step. */
export const STEP_TITLES = [
  'Personal',
  'Contact',
  'Residential address',
  'Housing',
  'Employment',
  'Government ID',
  'Consent',
  'Review',
] as const

export const REVIEW_STEP = STEP_TITLES.length - 1

/** Maps an API error field to the step that shows it. Returns undefined for unknown fields. */
export function stepForField(field: string): number | undefined {
  if (field.startsWith('name.') || field === 'dateOfBirth' || field === 'ssn') return 0
  if (field === 'email' || field === 'phone') return 1
  if (field.startsWith('address.')) return 2
  if (field.startsWith('housing.')) return 3
  if (field.startsWith('employment.') || field === 'grossAnnualIncome') return 4
  if (field.startsWith('governmentId.')) return 5
  if (field === 'creditInquiryConsent') return 6
  return undefined
}
