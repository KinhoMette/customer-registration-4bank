import type { components } from '../../api/schema';

type Schemas = components['schemas'];

export interface Option<T extends string = string> {
  value: T;
  label: string;
}

/** Display names from the design ("Enum display names"). */
export const HOUSING_OPTIONS: Option<Schemas['HousingStatus']>[] = [
  { value: 'OWN_MORTGAGE', label: 'Own, with mortgage' },
  { value: 'OWN_FREE_AND_CLEAR', label: 'Own, no mortgage' },
  { value: 'RENT', label: 'Rent' },
  { value: 'LIVING_WITH_FAMILY', label: 'Living with family' },
  { value: 'OTHER', label: 'Other' },
];

export const EMPLOYMENT_OPTIONS: Option<Schemas['EmploymentStatus']>[] = [
  { value: 'EMPLOYED_FULL_TIME', label: 'Employed full-time' },
  { value: 'EMPLOYED_PART_TIME', label: 'Employed part-time' },
  { value: 'SELF_EMPLOYED', label: 'Self-employed' },
  { value: 'RETIRED', label: 'Retired' },
  { value: 'STUDENT', label: 'Student' },
  { value: 'MILITARY', label: 'Military' },
  { value: 'HOMEMAKER', label: 'Homemaker' },
  { value: 'UNEMPLOYED', label: 'Unemployed' },
];

export const ID_TYPE_OPTIONS: Option<Schemas['GovernmentIdType']>[] = [
  { value: 'DRIVERS_LICENSE', label: "Driver's license" },
  { value: 'STATE_ID', label: 'State ID card' },
  { value: 'US_PASSPORT', label: 'U.S. passport' },
  { value: 'FOREIGN_PASSPORT', label: 'Foreign passport' },
  { value: 'PERMANENT_RESIDENT_CARD', label: 'Permanent resident card' },
  { value: 'MILITARY_ID', label: 'Military ID' },
];

/** Presentation only: which statuses show the extra fields. The API enforces the rules. */
export const HOUSING_WITH_PAYMENT: readonly string[] = ['RENT', 'OWN_MORTGAGE', 'OTHER'];
export const EMPLOYMENT_WITH_EMPLOYER: readonly string[] = [
  'EMPLOYED_FULL_TIME',
  'EMPLOYED_PART_TIME',
  'SELF_EMPLOYED',
  'MILITARY',
];

/** The 50 states and DC: value is the uppercase code sent to the API. */
export const STATE_OPTIONS: Option[] = [
  ['AL', 'Alabama'], ['AK', 'Alaska'], ['AZ', 'Arizona'], ['AR', 'Arkansas'],
  ['CA', 'California'], ['CO', 'Colorado'], ['CT', 'Connecticut'], ['DE', 'Delaware'],
  ['DC', 'District of Columbia'], ['FL', 'Florida'], ['GA', 'Georgia'], ['HI', 'Hawaii'],
  ['ID', 'Idaho'], ['IL', 'Illinois'], ['IN', 'Indiana'], ['IA', 'Iowa'],
  ['KS', 'Kansas'], ['KY', 'Kentucky'], ['LA', 'Louisiana'], ['ME', 'Maine'],
  ['MD', 'Maryland'], ['MA', 'Massachusetts'], ['MI', 'Michigan'], ['MN', 'Minnesota'],
  ['MS', 'Mississippi'], ['MO', 'Missouri'], ['MT', 'Montana'], ['NE', 'Nebraska'],
  ['NV', 'Nevada'], ['NH', 'New Hampshire'], ['NJ', 'New Jersey'], ['NM', 'New Mexico'],
  ['NY', 'New York'], ['NC', 'North Carolina'], ['ND', 'North Dakota'], ['OH', 'Ohio'],
  ['OK', 'Oklahoma'], ['OR', 'Oregon'], ['PA', 'Pennsylvania'], ['RI', 'Rhode Island'],
  ['SC', 'South Carolina'], ['SD', 'South Dakota'], ['TN', 'Tennessee'], ['TX', 'Texas'],
  ['UT', 'Utah'], ['VT', 'Vermont'], ['VA', 'Virginia'], ['WA', 'Washington'],
  ['WV', 'West Virginia'], ['WI', 'Wisconsin'], ['WY', 'Wyoming'],
].map(([value, name]) => ({ value, label: `${name} (${value})` }));
