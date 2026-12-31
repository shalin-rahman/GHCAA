import { describe, it, expect } from 'vitest';
import {
    dateInputPattern, dateInputPlaceholder, formatPeriodRange, getEventStatus, getEventStatusMeta, localInputToUtc, parseDisplayDate, toDisplayDate, toWireDate, utcToLocal, utcToLocalInput
} from './date.util';
import { DATE_FORMATS, DATE_FORMAT_PLACEHOLDERS } from '../constants/app.constants';

describe('configurable date formats', () => {
    it('formats ISO date-only values without a timezone shift', () => {
        expect(toDisplayDate('2025-01-02', DATE_FORMATS.DMY)).toBe('02-01-2025');
        expect(toDisplayDate('2025-01-02', DATE_FORMATS.MDY)).toBe('01/02/2025');
    });

    it('parses both supported input formats as local dates', () => {
        expect(parseDisplayDate('02-01-2025', DATE_FORMATS.DMY)?.getFullYear()).toBe(2025);
        expect(parseDisplayDate('01/02/2025', DATE_FORMATS.MDY)?.getDate()).toBe(2);
        expect(parseDisplayDate('31/02/2025', DATE_FORMATS.MDY)).toBeNull();
    });

    it('writes both display formats as ISO date-only values', () => {
        expect(toWireDate('02-01-2025')).toBe('2025-01-02');
        expect(toWireDate('01/02/2025')).toBe('2025-01-02');
        expect(toWireDate('not a date')).toBeNull();
    });
});

describe('formatPeriodRange', () => {
    it.each([
        ['shows the real stored year range even while active', { startDate: '2024-12-01', endDate: '2026-06-30', isActive: true }, '2024 - 2026'],
        ['shows just the start year when endDate is missing, active or not', { startDate: '2025-01-01', isActive: true }, '2025'],
        ['shows a real range for a concluded period spanning multiple years', { startDate: '2015-01-01', endDate: '2017-12-31', isActive: false }, '2015 - 2017'],
        ['collapses to a single year when start and end fall in the same year', { startDate: '2020-01-01', endDate: '2020-11-30', isActive: false }, '2020']
    ] as const)('%s', (_label, period, expected) => {
        expect(formatPeriodRange(period)).toBe(expected);
    });
});

// 54.6/58.6: event lifecycle status is computed from dates, not just the admin's IsActive flag —
// added after that flag alone was found to stay "Active" forever, even long past an event's end.
describe('getEventStatus', () => {
    const YEAR_3000 = '3000-01-01';
    const YEAR_2000 = '2000-01-01';

    it.each([
        ['is Unpublished when isActive is false, regardless of dates', false, YEAR_2000, YEAR_3000, 'Unpublished'],
        ['is Upcoming when now is before startDate', true, YEAR_3000, YEAR_3000, 'Upcoming'],
        ['is Ended when now is after endDate', true, YEAR_2000, YEAR_2000, 'Ended'],
        ['is Ongoing when now falls between startDate and endDate', true, YEAR_2000, YEAR_3000, 'Ongoing']
    ] as const)('%s', (_label, isActive, startDate, endDate, expected) => {
        expect(getEventStatus({ isActive, startDate, endDate })).toBe(expected);
    });

    // Same inputs and outcome as the "is Unpublished when isActive is false" case above —
    // flagged as a genuine duplicate, kept as-is pending a call on whether to drop it.
    it('Unpublished takes priority over date-computed status even mid-event', () => {
        expect(getEventStatus({ isActive: false, startDate: YEAR_2000, endDate: YEAR_3000 })).toBe('Unpublished');
    });
});

describe('getEventStatusMeta', () => {
    it('maps each status to the expected label and central .status-badge state class', () => {
        expect(getEventStatusMeta({ isActive: false, startDate: '2000-01-01', endDate: '2000-01-01' }))
            .toEqual({ label: 'Unpublished', class: 'inactive' });
        expect(getEventStatusMeta({ isActive: true, startDate: '3000-01-01', endDate: '3000-01-01' }))
            .toEqual({ label: 'Upcoming', class: 'pending' });
        expect(getEventStatusMeta({ isActive: true, startDate: '2000-01-01', endDate: '3000-01-01' }))
            .toEqual({ label: 'Ongoing', class: 'active' });
        expect(getEventStatusMeta({ isActive: true, startDate: '2000-01-01', endDate: '2000-01-01' }))
            .toEqual({ label: 'Ended', class: 'terminated' });
    });
});

// 37.14m. The server sends UTC times without a zone; these turn them into local inputs and back.
describe('UTC and datetime-local helpers', () => {
    it('reads a time with no zone as UTC', () => {
        expect(utcToLocal('2026-10-21T08:30:00')?.toISOString()).toBe('2026-10-21T08:30:00.000Z');
        expect(utcToLocal('2026-10-21T08:30:00Z')?.toISOString()).toBe('2026-10-21T08:30:00.000Z');
        expect(utcToLocal('2026-10-21T14:30:00+06:00')?.toISOString()).toBe('2026-10-21T08:30:00.000Z');
    });

    it('leaves a Date as it is', () => {
        const d = new Date(2026, 9, 21, 9, 5);
        expect(utcToLocal(d)).toBe(d);
    });

    it('gives null for empty or bad values', () => {
        expect(utcToLocal(null)).toBeNull();
        expect(utcToLocal('')).toBeNull();
        expect(utcToLocal('not a date')).toBeNull();
        expect(utcToLocalInput(undefined)).toBe('');
        expect(localInputToUtc('')).toBeNull();
        expect(localInputToUtc('garbage')).toBeNull();
    });

    it('fills a datetime-local input in local time', () => {
        const local = new Date(2026, 9, 21, 9, 5);
        expect(utcToLocalInput(local.toISOString())).toBe('2026-10-21T09:05');
    });

    it('round-trips a datetime-local value through UTC', () => {
        const sent = localInputToUtc('2026-10-21T09:05');
        expect(sent).toBe(new Date(2026, 9, 21, 9, 5).toISOString());
        expect(utcToLocalInput(sent)).toBe('2026-10-21T09:05');
    });
});

describe('date input helpers', () => {
    it.each(Object.values(DATE_FORMATS))('give the placeholder and an unanchored pattern for %s', format => {
        expect(dateInputPlaceholder(format)).toBe(DATE_FORMAT_PLACEHOLDERS[format]);
        const pattern = dateInputPattern(format);
        expect(pattern.startsWith('^')).toBe(false);
        expect(pattern.endsWith('$')).toBe(false);
        const sample = toDisplayDate('2027-06-15', format);
        expect(new RegExp(`^(?:${pattern})$`).test(sample)).toBe(true);
    });

    it('falls back to the default format for an unknown value', () => {
        expect(dateInputPlaceholder('yyyy.MM.dd' as any)).toBe(DATE_FORMAT_PLACEHOLDERS[DATE_FORMATS.DMY]);
    });
});
