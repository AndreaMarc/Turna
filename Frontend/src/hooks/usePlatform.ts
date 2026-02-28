import { useEffect, useState } from 'react';
import { Capacitor } from '@capacitor/core';

export interface PlatformInfo {
  isNative: boolean;
  isWeb: boolean;
  isIOS: boolean;
  isAndroid: boolean;
  platform: 'web' | 'ios' | 'android';
  isHybrid: boolean;
}

/**
 * Hook personalizzato per rilevare la piattaforma su cui l'app è in esecuzione
 * @returns PlatformInfo - Informazioni sulla piattaforma corrente
 *
 * @example
 * ```tsx
 * const { isNative, isIOS, isAndroid, platform } = usePlatform();
 *
 * if (isNative) {
 *   // Codice specifico per mobile
 * }
 *
 * if (isIOS) {
 *   // Codice specifico per iOS
 * }
 * ```
 */
export const usePlatform = (): PlatformInfo => {
  const [platformInfo] = useState<PlatformInfo>(() => {
    const platform = Capacitor.getPlatform();
    const isNative = Capacitor.isNativePlatform();

    return {
      isNative,
      isWeb: platform === 'web',
      isIOS: platform === 'ios',
      isAndroid: platform === 'android',
      platform: platform as 'web' | 'ios' | 'android',
      isHybrid: isNative,
    };
  });

  useEffect(() => {
    console.log(`📱 Platform detected: ${platformInfo.platform}`);
    console.log(`Native: ${platformInfo.isNative}`);
  }, [platformInfo]);

  return platformInfo;
};

/**
 * Utility per verificare se l'app è in esecuzione su mobile
 * @returns boolean - true se l'app è su piattaforma nativa
 */
export const isNativePlatform = (): boolean => {
  return Capacitor.isNativePlatform();
};

/**
 * Utility per ottenere il nome della piattaforma corrente
 * @returns string - Nome della piattaforma ('web', 'ios', 'android')
 */
export const getPlatformName = (): string => {
  return Capacitor.getPlatform();
};

/**
 * Utility per verificare se l'app è in esecuzione su iOS
 * @returns boolean - true se la piattaforma è iOS
 */
export const isIOSPlatform = (): boolean => {
  return Capacitor.getPlatform() === 'ios';
};

/**
 * Utility per verificare se l'app è in esecuzione su Android
 * @returns boolean - true se la piattaforma è Android
 */
export const isAndroidPlatform = (): boolean => {
  return Capacitor.getPlatform() === 'android';
};

/**
 * Utility per verificare se l'app è in esecuzione sul web
 * @returns boolean - true se la piattaforma è web
 */
export const isWebPlatform = (): boolean => {
  return Capacitor.getPlatform() === 'web';
};
