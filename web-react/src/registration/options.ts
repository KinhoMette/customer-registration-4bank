import type { components } from '../api/schema'

type Schemas = components['schemas']
export type HousingStatus = Schemas['HousingStatus']
export type EmploymentStatus = Schemas['EmploymentStatus']
export type GovernmentIdType = Schemas['GovernmentIdType']

export interface Option<T extends string> {
  value: T
  label: string
}

// Display names come from design.md, "Enum display names".
export const HOUSING_OPTIONS: Option<HousingStatus>[] = [
  { value: 'OWN_MORTGAGE', label: 'Own, with mortgage' },
  { value: 'OWN_FREE_AND_CLEAR', label: 'Own, no mortgage' },
  { value: 'RENT', label: 'Rent' },
  { value: 'LIVING_WITH_FAMILY', label: 'Living with family' },
  { value: 'OTHER', label: 'Other' },
]

export const EMPLOYMENT_OPTIONS: Option<EmploymentStatus>[] = [
  { value: 'EMPLOYED_FULL_TIME', label: 'Employed full-time' },
  { value: 'EMPLOYED_PART_TIME', label: 'Employed part-time' },
  { value: 'SELF_EMPLOYED', label: 'Self-employed' },
  { value: 'RETIRED', label: 'Retired' },
  { value: 'STUDENT', label: 'Student' },
  { value: 'MILITARY', label: 'Military' },
  { value: 'HOMEMAKER', label: 'Homemaker' },
  { value: 'UNEMPLOYED', label: 'Unemployed' },
]

export const ID_TYPE_OPTIONS: Option<GovernmentIdType>[] = [
  { value: 'DRIVERS_LICENSE', label: "Driver's license" },
  { value: 'STATE_ID', label: 'State ID card' },
  { value: 'US_PASSPORT', label: 'U.S. passport' },
  { value: 'FOREIGN_PASSPORT', label: 'Foreign passport' },
  { value: 'PERMANENT_RESIDENT_CARD', label: 'Permanent resident card' },
  { value: 'MILITARY_ID', label: 'Military ID' },
]

export const US_STATES: Option<string>[] = [
  { value: 'AL', label: 'Alabama' },
  { value: 'AK', label: 'Alaska' },
  { value: 'AZ', label: 'Arizona' },
  { value: 'AR', label: 'Arkansas' },
  { value: 'CA', label: 'California' },
  { value: 'CO', label: 'Colorado' },
  { value: 'CT', label: 'Connecticut' },
  { value: 'DE', label: 'Delaware' },
  { value: 'DC', label: 'District of Columbia' },
  { value: 'FL', label: 'Florida' },
  { value: 'GA', label: 'Georgia' },
  { value: 'HI', label: 'Hawaii' },
  { value: 'ID', label: 'Idaho' },
  { value: 'IL', label: 'Illinois' },
  { value: 'IN', label: 'Indiana' },
  { value: 'IA', label: 'Iowa' },
  { value: 'KS', label: 'Kansas' },
  { value: 'KY', label: 'Kentucky' },
  { value: 'LA', label: 'Louisiana' },
  { value: 'ME', label: 'Maine' },
  { value: 'MD', label: 'Maryland' },
  { value: 'MA', label: 'Massachusetts' },
  { value: 'MI', label: 'Michigan' },
  { value: 'MN', label: 'Minnesota' },
  { value: 'MS', label: 'Mississippi' },
  { value: 'MO', label: 'Missouri' },
  { value: 'MT', label: 'Montana' },
  { value: 'NE', label: 'Nebraska' },
  { value: 'NV', label: 'Nevada' },
  { value: 'NH', label: 'New Hampshire' },
  { value: 'NJ', label: 'New Jersey' },
  { value: 'NM', label: 'New Mexico' },
  { value: 'NY', label: 'New York' },
  { value: 'NC', label: 'North Carolina' },
  { value: 'ND', label: 'North Dakota' },
  { value: 'OH', label: 'Ohio' },
  { value: 'OK', label: 'Oklahoma' },
  { value: 'OR', label: 'Oregon' },
  { value: 'PA', label: 'Pennsylvania' },
  { value: 'RI', label: 'Rhode Island' },
  { value: 'SC', label: 'South Carolina' },
  { value: 'SD', label: 'South Dakota' },
  { value: 'TN', label: 'Tennessee' },
  { value: 'TX', label: 'Texas' },
  { value: 'UT', label: 'Utah' },
  { value: 'VT', label: 'Vermont' },
  { value: 'VA', label: 'Virginia' },
  { value: 'WA', label: 'Washington' },
  { value: 'WV', label: 'West Virginia' },
  { value: 'WI', label: 'Wisconsin' },
  { value: 'WY', label: 'Wyoming' },
]

// Display-only: which conditional fields are shown. The API decides what is valid.
export const HOUSING_WITH_PAYMENT: HousingStatus[] = ['RENT', 'OWN_MORTGAGE', 'OTHER']
export const EMPLOYMENT_WITH_DETAILS: EmploymentStatus[] = [
  'EMPLOYED_FULL_TIME',
  'EMPLOYED_PART_TIME',
  'SELF_EMPLOYED',
  'MILITARY',
]

export const CONSENT_TEXT =
  'I authorize a credit inquiry about me. (Placeholder text for development, not legal wording.)'
