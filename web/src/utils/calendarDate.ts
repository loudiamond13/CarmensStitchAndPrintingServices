// Plain YYYY-MM-DD calendar dates, read with no zone shift. Kept apart from format.ts so the legal pages load only this
// small part (PERF-01, 14 D-127); format.ts re-exports formatCalendarDate.

/** True when year-month-day names a real calendar day (no Feb 30, no month 13). */
function isCalendarDay(year: number, month: number, day: number): boolean {
  const probe = new Date(Date.UTC(year, month - 1, day));
  return probe.getUTCFullYear() === year && probe.getUTCMonth() === month - 1 && probe.getUTCDate() === day;
}

export const CALENDAR_DATE = /^(\d{4})-(\d{2})-(\d{2})$/;

/** Reads the year, month and day captures of a date pattern; null when the day does not exist. */
export function calendarParts(match: RegExpExecArray | null): readonly [number, number, number] | null {
  if (match === null) return null;
  const [, year, month, day] = match.map(Number) as [number, number, number, number];
  return isCalendarDay(year, month, day) ? [year, month, day] : null;
}

let utcFormatter: Intl.DateTimeFormat | undefined;

/** "Oct 6, 2026" for a plain YYYY-MM-DD business date, with no zone shift. Any other text gives null (render EmptyValue). */
export function formatCalendarDate(ymd: string): string | null {
  const parts = calendarParts(CALENDAR_DATE.exec(ymd));
  if (parts === null) return null;
  const [year, month, day] = parts;
  utcFormatter ??= new Intl.DateTimeFormat('en-US', {
    timeZone: 'UTC',
    month: 'short',
    day: 'numeric',
    year: 'numeric',
  });
  return utcFormatter.format(new Date(Date.UTC(year, month - 1, day)));
}
