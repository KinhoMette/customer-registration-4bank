/**
 * Format helpers for the registration form: input masks and conversions only.
 * No business rules here. Anything that does not look like a complete value is
 * passed through so the API can reject it and explain why.
 */

const digitsOnly = (value: string): string => value.replace(/\D/g, '');

/** Masks typed text as MM/DD/YYYY. */
export function maskDate(value: string): string {
  const d = digitsOnly(value).slice(0, 8);
  if (d.length <= 2) return d;
  if (d.length <= 4) return `${d.slice(0, 2)}/${d.slice(2)}`;
  return `${d.slice(0, 2)}/${d.slice(2, 4)}/${d.slice(4)}`;
}

/** Masks typed text as ###-##-####. */
export function maskSsn(value: string): string {
  const d = digitsOnly(value).slice(0, 9);
  if (d.length <= 3) return d;
  if (d.length <= 5) return `${d.slice(0, 3)}-${d.slice(3)}`;
  return `${d.slice(0, 3)}-${d.slice(3, 5)}-${d.slice(5)}`;
}

/** Masks typed text as (###) ###-####. The +1 prefix is shown by the form, not typed. */
export function maskPhone(value: string): string {
  let d = digitsOnly(value);
  // A pasted "+1 ..." or "1..." number keeps only the 10 national digits.
  if (d.length > 10 && d.startsWith('1')) d = d.slice(1);
  d = d.slice(0, 10);
  if (d.length === 0) return '';
  if (d.length <= 3) return `(${d}`;
  if (d.length <= 6) return `(${d.slice(0, 3)}) ${d.slice(3)}`;
  return `(${d.slice(0, 3)}) ${d.slice(3, 6)}-${d.slice(6)}`;
}

/** Phone as sent to the API: "+1 (512) 555-0198". Empty stays empty. */
export function phoneForRequest(masked: string): string {
  return masked === '' ? '' : `+1 ${masked}`;
}

/** Keeps digits, one decimal point, and shows thousands separators: "1,850.5". */
export function maskMoney(value: string): string {
  const cleaned = value.replace(/[^\d.]/g, '');
  const dot = cleaned.indexOf('.');
  const intPart = (dot === -1 ? cleaned : cleaned.slice(0, dot)).replace(/^0+(?=\d)/, '');
  const frac = dot === -1 ? null : cleaned.slice(dot + 1).replace(/\./g, '');
  const grouped = intPart.replace(/\B(?=(\d{3})+(?!\d))/g, ',');
  return frac === null ? grouped : `${grouped}.${frac}`;
}

/** Formats a money text with two decimals ("1,850.00"). Unparsable text is returned unchanged. */
export function formatMoney(value: string): string {
  const n = moneyToNumber(value);
  if (n === null) return value;
  return n.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}

/** Parses a money text to a number. Returns null when empty or not a number. */
export function moneyToNumber(value: string): number | null {
  const text = value.replace(/[$,\s]/g, '');
  if (text === '' || !/^\d*\.?\d*$/.test(text) || text === '.') return null;
  return Number(text);
}

/**
 * MM/DD/YYYY to YYYY-MM-DD. Only reshapes. It does not check the calendar:
 * "13/45/2020" becomes "2020-13-45" and the API reports the invalid date.
 * Text that is not a complete MM/DD/YYYY is returned unchanged for the same reason.
 */
export function dateToIso(value: string): string {
  const m = /^(\d{2})\/(\d{2})\/(\d{4})$/.exec(value);
  return m ? `${m[3]}-${m[1]}-${m[2]}` : value;
}

const pad = (n: number, size = 2): string => String(n).padStart(size, '0');

/**
 * Years and months to a start date, from the browser's local date:
 * subtract the years, then the months, then clamp the day to the month length.
 * Returns '' when both are empty or not whole numbers, so the field is omitted
 * and the API reports it as missing.
 */
export function yearsMonthsToIso(years: string, months: string, today: Date): string {
  if (years.trim() === '' && months.trim() === '') return '';
  const y = years.trim() === '' ? 0 : Number(years);
  const m = months.trim() === '' ? 0 : Number(months);
  if (!Number.isInteger(y) || !Number.isInteger(m) || y < 0 || m < 0) return '';

  const total = today.getFullYear() * 12 + today.getMonth() - (y * 12 + m);
  const year = Math.floor(total / 12);
  const month = total - year * 12; // 0-based
  const lastDay = new Date(year, month + 1, 0).getDate();
  const day = Math.min(today.getDate(), lastDay);
  return `${pad(year, 4)}-${pad(month + 1)}-${pad(day)}`;
}
