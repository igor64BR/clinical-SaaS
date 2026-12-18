import { Capacitor } from '@capacitor/core';

/** True inside the Android Capacitor shell; the system back button owns navigation there. */
export function isAndroid(): boolean {
  return Capacitor.getPlatform() === 'android';
}
