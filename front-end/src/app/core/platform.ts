import { Capacitor } from '@capacitor/core';

/** True inside the Android Capacitor shell; the system back button owns navigation there. */
export function isAndroid(): boolean {
  return Capacitor.getPlatform() === 'android';
}

/**
 * Touch context: phone-sized viewport (below `md`, 768 px) or a coarse pointer without hover.
 * Drives touch patterns such as action sheets; desktop gets anchored popovers.
 */
export function isTouchContext(): boolean {
  return window.matchMedia('(max-width: 767.98px), (hover: none) and (pointer: coarse)').matches;
}
