import type { PickerLabels } from './date-time-panel.component';

/** Picker texts from the i18n dictionary (`design.picker.*`). `t` is the Transloco function. */
export function pickerLabels(t: (key: string) => string): PickerLabels {
  return {
    calendar: t('design.picker.calendar'),
    slots: t('design.picker.slots'),
    prevMonth: t('design.picker.prevMonth'),
    nextMonth: t('design.picker.nextMonth'),
    busy: t('design.picker.busy'),
    blocked: t('design.picker.blocked'),
    today: t('design.picker.today'),
  };
}
