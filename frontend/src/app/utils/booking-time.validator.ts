import { AbstractControl, ValidationErrors, ValidatorFn } from '@angular/forms';

const WORK_DAY_START_MINUTES = 8 * 60; // 08:00
const WORK_DAY_END_MINUTES = 20 * 60; // 20:00
const MAX_DURATION_MINUTES = 4 * 60; // 4 hours

export function formatLocalDate(date: Date = new Date()): string {
  const year = date.getFullYear();
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${year}-${month}-${day}`;
}

export function combineDateAndTime(date: string, time: string): string {
  const normalizedTime = time.length === 5 ? `${time}:00` : time;
  return `${date}T${normalizedTime}`;
}

export function formatTimeDisplay(isoDateTime: string): string {
  const match = isoDateTime.match(/T(\d{2}:\d{2})/);
  return match ? match[1] : isoDateTime;
}

export function nonWhitespaceValidator(): ValidatorFn {
  return (control: AbstractControl): ValidationErrors | null => {
    const value = control.value;
    if (typeof value !== 'string' || value.trim().length === 0) {
      return { required: true };
    }
    return null;
  };
}

export function bookingTimeSlotValidator(): ValidatorFn {
  return (group: AbstractControl): ValidationErrors | null => {
    const date = group.get('date')?.value as string | null | undefined;
    const startTime = group.get('startTime')?.value as string | null | undefined;
    const endTime = group.get('endTime')?.value as string | null | undefined;

    if (!date || !startTime || !endTime) {
      return null;
    }

    const parsedDate = parseDateParts(date);
    const parsedStart = parseTimeParts(startTime);
    const parsedEnd = parseTimeParts(endTime);

    if (!parsedDate || !parsedStart || !parsedEnd) {
      return { timeSlotError: 'Please enter a valid date, start time, and end time.' };
    }

    const startMinutes = parsedStart.hours * 60 + parsedStart.minutes;
    const endMinutes = parsedEnd.hours * 60 + parsedEnd.minutes;

    if (endMinutes <= startMinutes) {
      return { timeSlotError: 'End time must be strictly after start time.' };
    }

    const startDateTime = new Date(
      parsedDate.year,
      parsedDate.month - 1,
      parsedDate.day,
      parsedStart.hours,
      parsedStart.minutes,
      0,
      0
    );

    if (startDateTime.getTime() < Date.now()) {
      return { timeSlotError: 'Bookings cannot be made in the past.' };
    }

    if (startMinutes < WORK_DAY_START_MINUTES || endMinutes > WORK_DAY_END_MINUTES) {
      return { timeSlotError: 'Bookings must be within working hours (08:00 to 20:00).' };
    }

    if (endMinutes - startMinutes > MAX_DURATION_MINUTES) {
      return { timeSlotError: 'Booking duration cannot exceed 4 hours.' };
    }

    return null;
  };
}

function parseDateParts(value: string): { year: number; month: number; day: number } | null {
  const match = value.match(/^(\d{4})-(\d{2})-(\d{2})$/);
  if (!match) {
    return null;
  }
  return {
    year: Number(match[1]),
    month: Number(match[2]),
    day: Number(match[3])
  };
}

function parseTimeParts(value: string): { hours: number; minutes: number } | null {
  const match = value.match(/^(\d{2}):(\d{2})(?::\d{2})?$/);
  if (!match) {
    return null;
  }
  const hours = Number(match[1]);
  const minutes = Number(match[2]);
  if (hours > 23 || minutes > 59) {
    return null;
  }
  return { hours, minutes };
}
