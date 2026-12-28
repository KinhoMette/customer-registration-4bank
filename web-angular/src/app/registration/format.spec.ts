import {
  dateToIso,
  formatMoney,
  maskDate,
  maskMoney,
  maskPhone,
  maskSsn,
  moneyToNumber,
  phoneForRequest,
  yearsMonthsToIso,
} from './format';

describe('masks', () => {
  it('masks dates as MM/DD/YYYY', () => {
    expect(maskDate('0')).toBe('0');
    expect(maskDate('052')).toBe('05/2');
    expect(maskDate('05221988')).toBe('05/22/1988');
    expect(maskDate('05/22/1988999')).toBe('05/22/1988');
  });

  it('masks SSN as ###-##-####', () => {
    expect(maskSsn('98765')).toBe('987-65');
    expect(maskSsn('987654320')).toBe('987-65-4320');
  });

  it('masks phone as (###) ###-#### and drops a pasted country code', () => {
    expect(maskPhone('5125')).toBe('(512) 5');
    expect(maskPhone('5125550198')).toBe('(512) 555-0198');
    expect(maskPhone('+1 512 555 0198')).toBe('(512) 555-0198');
    expect(phoneForRequest('(512) 555-0198')).toBe('+1 (512) 555-0198');
    expect(phoneForRequest('')).toBe('');
  });

  it('masks and formats money in US style', () => {
    expect(maskMoney('1850')).toBe('1,850');
    expect(maskMoney('$115000.5')).toBe('115,000.5');
    expect(formatMoney('1,850')).toBe('1,850.00');
    expect(formatMoney('')).toBe('');
    expect(moneyToNumber('115,000.50')).toBe(115000.5);
    expect(moneyToNumber('')).toBeNull();
  });
});

describe('dateToIso', () => {
  it('reshapes MM/DD/YYYY to YYYY-MM-DD', () => {
    expect(dateToIso('05/22/1988')).toBe('1988-05-22');
  });

  it('does not judge the calendar and passes incomplete text through', () => {
    expect(dateToIso('13/45/2020')).toBe('2020-13-45');
    expect(dateToIso('05/22')).toBe('05/22');
  });
});

describe('yearsMonthsToIso', () => {
  const at = (y: number, m: number, d: number) => new Date(y, m - 1, d);

  it('subtracts years and months', () => {
    expect(yearsMonthsToIso('3', '6', at(2025, 6, 15))).toBe('2021-12-15');
    expect(yearsMonthsToIso('0', '0', at(2025, 6, 15))).toBe('2025-06-15');
  });

  it('clamps the day to the month length', () => {
    expect(yearsMonthsToIso('0', '1', at(2025, 3, 31))).toBe('2025-02-28');
    expect(yearsMonthsToIso('1', '0', at(2024, 2, 29))).toBe('2023-02-28');
    expect(yearsMonthsToIso('1', '1', at(2025, 3, 31))).toBe('2024-02-29');
    expect(yearsMonthsToIso('0', '12', at(2025, 6, 15))).toBe(yearsMonthsToIso('1', '0', at(2025, 6, 15)));
  });

  it('treats one empty part as zero and returns empty when both are empty or invalid', () => {
    expect(yearsMonthsToIso('2', '', at(2025, 6, 15))).toBe('2023-06-15');
    expect(yearsMonthsToIso('', '', at(2025, 6, 15))).toBe('');
    expect(yearsMonthsToIso('x', '1', at(2025, 6, 15))).toBe('');
  });
});
