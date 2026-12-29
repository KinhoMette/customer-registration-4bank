/**
 * UI error messages by code. Copied exactly from the `messages` section of
 * docs/qa/ui-validation-vectors.json (same English text as ErrorCodes.cs in the API).
 * A unit test compares this map with the vectors file.
 */
export const MESSAGES: Readonly<Record<string, string>> = {
  "field.required": "This field is required.",
  "field.not_allowed": "This field is not allowed for the selected options.",
  "string.empty": "This field must not be empty.",
  "string.too_long": "This value is too long.",
  "string.invalid_characters": "This value contains characters that are not allowed.",
  "date.invalid": "Enter a valid date in MM/DD/YYYY format.",
  "date.in_future": "This date must not be in the future.",
  "date.before_birth": "This date must not be before the date of birth.",
  "dob.too_young": "The customer must be at least 18 years old.",
  "dob.too_old": "The date of birth is out of the accepted range.",
  "ssn.invalid_format": "SSN must be 9 digits, with or without dashes.",
  "ssn.invalid_number": "This SSN is not a valid number.",
  "email.invalid": "Enter a valid email address.",
  "phone.invalid": "Enter a valid US phone number.",
  "state.invalid": "Select a valid US state.",
  "zip.invalid_format": "ZIP code must be 5 digits or ZIP+4.",
  "enum.invalid": "Select one of the allowed options.",
  "money.invalid": "Enter a valid amount in USD.",
  "money.out_of_range": "This amount is outside the accepted range.",
  "id.number_invalid": "The ID number format is not valid.",
  "id.issuing_authority_invalid": "The issuing authority is not valid for this ID type.",
  "id.expired": "The ID has expired.",
  "id.expiration_too_far": "The ID expiration date is too far in the future.",
  "consent.required": "Consent to the credit inquiry is required.",
};
