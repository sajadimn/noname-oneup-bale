const DAY = 86400;
const WEEK = 7 * DAY;
const TEHRAN = 12600;
const FIRST_SATURDAY = 2 * DAY;

export function weekStart(now) {
  return Math.floor((now + TEHRAN - FIRST_SATURDAY) / WEEK) * WEEK + FIRST_SATURDAY - TEHRAN;
}

export const previousWeek = start => start - WEEK;
export const weekEnd = start => start + WEEK;
