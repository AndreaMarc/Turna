/**
 * Servizio per l'integrazione dei plugin Capacitor
 * Fornisce un'interfaccia centralizzata per le funzionalità native
 */

import { App, AppInfo } from '@capacitor/app';
import { Network, ConnectionStatus } from '@capacitor/network';
import { StatusBar, Style } from '@capacitor/status-bar';
import { SplashScreen } from '@capacitor/splash-screen';
import { Preferences } from '@capacitor/preferences';
import { Capacitor } from '@capacitor/core';

export class CapacitorService {
  /**
   * Inizializza i plugin Capacitor
   * Chiamare all'avvio dell'app
   */
  static async initialize(): Promise<void> {
    if (!Capacitor.isNativePlatform()) {
      console.log('🌐 Running on web, skipping native plugin initialization');
      return;
    }

    console.log('📱 Initializing Capacitor plugins...');

    try {
      // Configura Status Bar
      await this.configureStatusBar();

      // Nascondi Splash Screen dopo inizializzazione
      await SplashScreen.hide();

      // Setup listener per App State
      this.setupAppListeners();

      // Setup listener per Network Status
      this.setupNetworkListeners();

      console.log('✅ Capacitor plugins initialized');
    } catch (error) {
      console.error('❌ Error initializing Capacitor plugins:', error);
    }
  }

  /**
   * Configura la status bar
   */
  private static async configureStatusBar(): Promise<void> {
    try {
      await StatusBar.setStyle({ style: Style.Light });

      // Solo Android
      if (Capacitor.getPlatform() === 'android') {
        await StatusBar.setBackgroundColor({ color: '#ffffff' });
      }
    } catch (error) {
      console.error('Error configuring status bar:', error);
    }
  }

  /**
   * Setup listener per eventi dell'app
   */
  private static setupAppListeners(): void {
    // App in background
    App.addListener('appStateChange', ({ isActive }) => {
      console.log(`App state changed. Is active: ${isActive}`);

      if (isActive) {
        console.log('App resumed');
        // Puoi fare refresh dei dati qui
      } else {
        console.log('App went to background');
        // Puoi salvare lo stato qui
      }
    });

    // Back button (Android)
    App.addListener('backButton', ({ canGoBack }) => {
      console.log('Back button pressed, can go back:', canGoBack);

      if (!canGoBack) {
        // Se non possiamo tornare indietro, chiedi conferma prima di uscire
        App.exitApp();
      } else {
        window.history.back();
      }
    });
  }

  /**
   * Setup listener per lo stato della rete
   */
  private static setupNetworkListeners(): void {
    Network.addListener('networkStatusChange', (status: ConnectionStatus) => {
      console.log('Network status changed:', status);

      if (!status.connected) {
        console.warn('⚠️ No internet connection');
        // Puoi mostrare un toast/alert all'utente
      } else {
        console.log('✅ Internet connection restored');
      }
    });
  }

  /**
   * Ottiene informazioni sull'app
   */
  static async getAppInfo(): Promise<AppInfo> {
    return await App.getInfo();
  }

  /**
   * Ottiene lo stato della rete
   */
  static async getNetworkStatus(): Promise<ConnectionStatus> {
    return await Network.getStatus();
  }

  /**
   * Controlla se l'app è online
   */
  static async isOnline(): Promise<boolean> {
    const status = await Network.getStatus();
    return status.connected;
  }

  /**
   * Storage sicuro - Salva un valore
   */
  static async setStorage(key: string, value: string): Promise<void> {
    await Preferences.set({ key, value });
  }

  /**
   * Storage sicuro - Legge un valore
   */
  static async getStorage(key: string): Promise<string | null> {
    const { value } = await Preferences.get({ key });
    return value;
  }

  /**
   * Storage sicuro - Rimuove un valore
   */
  static async removeStorage(key: string): Promise<void> {
    await Preferences.remove({ key });
  }

  /**
   * Storage sicuro - Pulisce tutto
   */
  static async clearStorage(): Promise<void> {
    await Preferences.clear();
  }

  /**
   * Mostra la splash screen
   */
  static async showSplash(): Promise<void> {
    await SplashScreen.show({
      autoHide: false,
      showDuration: 2000,
    });
  }

  /**
   * Nascondi la splash screen
   */
  static async hideSplash(): Promise<void> {
    await SplashScreen.hide();
  }

  /**
   * Cambia lo stile della status bar
   */
  static async setStatusBarStyle(style: 'light' | 'dark'): Promise<void> {
    try {
      await StatusBar.setStyle({
        style: style === 'light' ? Style.Light : Style.Dark,
      });
    } catch (error) {
      console.error('Error setting status bar style:', error);
    }
  }

  /**
   * Utility per verificare se siamo su piattaforma nativa
   */
  static isNative(): boolean {
    return Capacitor.isNativePlatform();
  }

  /**
   * Utility per ottenere il nome della piattaforma
   */
  static getPlatform(): string {
    return Capacitor.getPlatform();
  }

  /**
   * Esce dall'app (solo Android)
   */
  static async exitApp(): Promise<void> {
    if (Capacitor.getPlatform() === 'android') {
      await App.exitApp();
    }
  }
}

// Export singleton pattern
export const capacitorService = CapacitorService;

/**
 * Hook di esempio per usare il servizio in componenti React
 *
 * @example
 * ```tsx
 * import { useEffect, useState } from 'react';
 * import { capacitorService } from '@/services/capacitor.service';
 *
 * function MyComponent() {
 *   const [isOnline, setIsOnline] = useState(true);
 *
 *   useEffect(() => {
 *     capacitorService.isOnline().then(setIsOnline);
 *   }, []);
 *
 *   return <div>{isOnline ? 'Online' : 'Offline'}</div>;
 * }
 * ```
 */
