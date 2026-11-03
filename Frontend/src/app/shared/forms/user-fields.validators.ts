import { ValidatorFn } from '@angular/forms';

export function latestBirthDate(): string {
  const today = new Date();
  const year = today.getFullYear() - 13;
  const month = today.getMonth();
  const day = Math.min(today.getDate(), new Date(year, month + 1, 0).getDate());
  return `${year}-${String(month + 1).padStart(2, '0')}-${String(day).padStart(2, '0')}`;
}

export const minimumAge: ValidatorFn = (control) => {
  const value: string = control.value;
  if (!value) {
    return null;
  }
  return /^\d{4}-\d{2}-\d{2}$/.test(value) && value >= '0001-01-01' && value <= latestBirthDate()
    ? null
    : { minimumAge: true };
};

export const passwordRequirements: ValidatorFn = (control) => {
  const value: string = control.value;
  if (!value) {
    return null;
  }
  return value.length >= 15 &&
    value.length <= 25 &&
    /\p{Lu}/u.test(value) &&
    /\p{Ll}/u.test(value) &&
    /\p{Nd}/u.test(value) &&
    /[^\p{L}\p{Nd}]/u.test(value)
    ? null
    : { passwordRequirements: true };
};
