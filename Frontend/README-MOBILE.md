# Turna Mobile - Guida alla Distribuzione Mobile

Documentazione completa per la configurazione, build e deployment dell'applicazione Turna su piattaforme iOS e Android utilizzando Capacitor.

## Indice

1. [Prerequisiti](#prerequisiti)
2. [Configurazione Iniziale](#configurazione-iniziale)
3. [Installazione Dipendenze](#installazione-dipendenze)
4. [Configurazione Ambiente](#configurazione-ambiente)
5. [Inizializzazione Piattaforme](#inizializzazione-piattaforme)
6. [Build e Sync](#build-e-sync)
7. [Testing](#testing)
8. [Deployment](#deployment)
9. [Troubleshooting](#troubleshooting)
10. [Best Practices](#best-practices)

---

## Prerequisiti

### Strumenti Richiesti

#### Per iOS:
- **macOS** (obbligatorio per build iOS)
- **Xcode 14+** installato da App Store
- **Xcode Command Line Tools**:
  ```bash
  xcode-select --install
  ```
- **CocoaPods** (gestione dipendenze iOS):
  ```bash
  sudo gem install cocoapods
  ```

#### Per Android:
- **Android Studio** (ultima versione)
- **Android SDK** installato tramite Android Studio
- **Java Development Kit (JDK) 11 o superiore**
- Variabili ambiente configurate:
  ```bash
  export ANDROID_HOME=$HOME/Library/Android/sdk  # macOS
  export PATH=$PATH:$ANDROID_HOME/platform-tools
  export PATH=$PATH:$ANDROID_HOME/tools
  ```

#### Per entrambe le piattaforme:
- **Node.js 18+** e **npm 9+**
- **Git** per version control

---

## Configurazione Iniziale

### 1. Verifica Installazione

```bash
# Verifica Node.js e npm
node --version  # Dovrebbe essere v18+
npm --version   # Dovrebbe essere v9+

# Verifica Capacitor CLI
npx cap --version
```

---

## Installazione Dipendenze

### 1. Installare Dipendenze Node

**IMPORTANTE**: A causa di un problema con npm e Node.js v24, potrebbe essere necessario usare una versione precedente di Node (18.x o 20.x LTS).

```bash
# Naviga alla directory Frontend
cd C:\Projects\Turna\Frontend

# Opzione 1: Installazione normale
npm install

# Opzione 2: Se hai problemi con npm, usa yarn
npm install -g yarn
yarn install

# Opzione 3: Se usi nvm, passa a Node 20 LTS
nvm install 20
nvm use 20
npm install
```

### 2. Verifica Dipendenze Capacitor

Dopo l'installazione, verifica che le dipendenze Capacitor siano installate:

```bash
npm list @capacitor/core @capacitor/cli @capacitor/ios @capacitor/android
```

Dovresti vedere:
- `@capacitor/core@^6.0.0`
- `@capacitor/cli@^6.0.0`
- `@capacitor/ios@^6.0.0`
- `@capacitor/android@^6.0.0`
- Plugin vari (@capacitor/app, @capacitor/splash-screen, etc.)

---

## Configurazione Ambiente

### 1. File di Configurazione Ambiente

Il progetto include tre file di configurazione:

#### `.env.development` (Development locale)
```env
VITE_API_URL=https://localhost:5001/api
VITE_ENV=development
VITE_APP_NAME=Turna
VITE_APP_VERSION=1.0.0
```

#### `.env.production` (Production)
```env
VITE_API_URL=https://api.turna.com/api  # CAMBIA CON IL TUO URL
VITE_ENV=production
VITE_APP_NAME=Turna
VITE_APP_VERSION=1.0.0
```

#### Per testing su dispositivo fisico:
```env
# Trova il tuo IP locale:
# Windows: ipconfig
# macOS/Linux: ifconfig

VITE_API_URL=http://192.168.1.100:5001/api  # Usa il TUO IP
```

### 2. Configurazione Backend

**IMPORTANTE**: Il backend deve accettare connessioni dalla rete locale.

#### ASP.NET Core Configuration
Nel file `appsettings.Development.json` del backend:

```json
{
  "Urls": "https://0.0.0.0:5001;http://0.0.0.0:5000",
  "Kestrel": {
    "Endpoints": {
      "Http": {
        "Url": "http://0.0.0.0:5000"
      },
      "Https": {
        "Url": "https://0.0.0.0:5001"
      }
    }
  }
}
```

#### CORS Configuration
Nel file `Program.cs` del backend:

```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowMobile", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// ...

app.UseCors("AllowMobile");
```

---

## Inizializzazione Piattaforme

### 1. Build Iniziale

Prima di aggiungere le piattaforme, fai un build del progetto:

```bash
npm run build
```

### 2. Aggiungi Piattaforme iOS e Android

```bash
# Aggiungi iOS (solo su macOS)
npm run mobile:add:ios

# Aggiungi Android
npm run mobile:add:android
```

Questo creerà le cartelle:
- `ios/` - Progetto Xcode nativo
- `android/` - Progetto Android Studio nativo

### 3. Verifica Configurazione Capacitor

Il file `capacitor.config.ts` è già configurato con:

```typescript
{
  appId: 'com.turna.app',
  appName: 'Turna',
  webDir: 'dist',
  // ... altre configurazioni
}
```

**IMPORTANTE**: Modifica `appId` con il tuo bundle identifier:
- iOS: Deve corrispondere al Bundle ID in Apple Developer
- Android: Deve corrispondere al package name

---

## Build e Sync

### Script Disponibili

Il `package.json` include questi script:

```bash
# Build web standard
npm run build

# Build + sync per tutte le piattaforme
npm run mobile:build

# Build + sync + open iOS (solo macOS)
npm run mobile:build:ios

# Build + sync + open Android
npm run mobile:build:android

# Solo sync (senza rebuild)
npm run mobile:sync

# Apri progetti nativi
npm run mobile:open:ios      # Apre Xcode
npm run mobile:open:android  # Apre Android Studio
```

### Workflow Tipico

#### Development:

```bash
# 1. Fai modifiche al codice React
# 2. Build e sync
npm run mobile:build

# 3. Apri il progetto nativo
npm run mobile:open:ios     # o mobile:open:android

# 4. Run dall'IDE nativo (Xcode o Android Studio)
```

#### Dopo modifiche al codice:

```bash
# 1. Rebuild
npm run build

# 2. Sync con piattaforme native
npm run mobile:sync

# 3. L'app verrà aggiornata automaticamente
```

---

## Testing

### 1. Testing su Emulatore iOS

```bash
# Build e apri in Xcode
npm run mobile:build:ios

# In Xcode:
# 1. Seleziona un simulatore (es: iPhone 15)
# 2. Clicca il pulsante Play
```

#### Oppure da CLI:
```bash
npm run mobile:run:ios
```

### 2. Testing su Emulatore Android

```bash
# Build e apri in Android Studio
npm run mobile:build:android

# In Android Studio:
# 1. Avvia un emulatore AVD
# 2. Clicca Run
```

#### Oppure da CLI:
```bash
npm run mobile:run:android
```

### 3. Testing su Dispositivo Fisico

#### iOS (dispositivo fisico):
1. Collega l'iPhone/iPad al Mac
2. In Xcode, seleziona il tuo dispositivo
3. **Importante**: Configura il Team di sviluppo:
   - Xcode > Preferences > Accounts
   - Aggiungi il tuo Apple ID
   - Nel progetto, sotto Signing & Capabilities, seleziona il tuo Team
4. Clicca Run

#### Android (dispositivo fisico):
1. Attiva la modalità Developer sul dispositivo Android
2. Attiva il Debug USB
3. Collega il dispositivo al computer
4. Autorizza il debug USB sul dispositivo
5. In Android Studio, seleziona il tuo dispositivo
6. Clicca Run

#### Configurazione Network per Dispositivi Fisici:
```bash
# 1. Trova il tuo IP locale
ipconfig  # Windows
ifconfig  # macOS/Linux

# 2. Crea un file .env.local
VITE_API_URL=http://192.168.1.100:5001/api  # Usa il TUO IP

# 3. Rebuild
npm run mobile:build

# 4. L'app sul dispositivo potrà connettersi al backend locale
```

---

## Deployment

### iOS App Store

#### 1. Preparazione

```bash
# Build production
npm run build

# Sync con iOS
npm run mobile:sync:ios

# Apri Xcode
npm run mobile:open:ios
```

#### 2. Configurazione Xcode

1. **Bundle Identifier**: Verifica che sia corretto
2. **Versione e Build Number**: Incrementa per ogni release
3. **Signing & Capabilities**:
   - Seleziona il provisioning profile corretto
   - Verifica che il Team sia impostato
4. **App Icons**: Aggiungi le icone in `Assets.xcassets`
5. **Splash Screen**: Configurato automaticamente da Capacitor

#### 3. Build per Archive

1. In Xcode: Product > Archive
2. Una volta completato, clicca "Distribute App"
3. Scegli "App Store Connect"
4. Segui il wizard per upload

#### 4. App Store Connect

1. Vai su [App Store Connect](https://appstoreconnect.apple.com)
2. Crea una nuova app o seleziona quella esistente
3. Compila le informazioni (descrizione, screenshot, etc.)
4. Seleziona il build caricato
5. Invia per review

### Android Play Store

#### 1. Preparazione

```bash
# Build production
npm run build

# Sync con Android
npm run mobile:sync:android

# Apri Android Studio
npm run mobile:open:android
```

#### 2. Configurazione Android Studio

1. **Application ID**: Verifica in `build.gradle`
2. **Version Code e Version Name**: Incrementa in `build.gradle`
3. **Icone**: Aggiungi in `res/mipmap-*`
4. **Splash Screen**: Configurato da Capacitor

#### 3. Genera Signed APK/Bundle

1. In Android Studio: Build > Generate Signed Bundle / APK
2. Scegli "Android App Bundle" (raccomandato) o "APK"
3. Crea un nuovo keystore o usa uno esistente:
   ```
   Key store path: /path/to/my-release-key.keystore
   Key store password: ********
   Key alias: my-key-alias
   Key password: ********
   ```
   **IMPORTANTE**: Salva queste informazioni in modo sicuro!
4. Scegli "release" come build variant
5. Clicca "Finish"

#### 4. Upload su Play Console

1. Vai su [Google Play Console](https://play.google.com/console)
2. Crea una nuova app o seleziona quella esistente
3. Nella sezione "Release" > "Production":
   - Clicca "Create new release"
   - Upload l'App Bundle
   - Compila le note di rilascio
4. Completa le informazioni dello store (descrizione, screenshot, etc.)
5. Invia per review

---

## Troubleshooting

### Problemi Comuni

#### 1. Errore: "Class extends value undefined"

**Causa**: Incompatibilità con Node.js v24

**Soluzione**:
```bash
# Usa Node.js 18 o 20 LTS
nvm install 20
nvm use 20
npm install
```

#### 2. Errore: "Cannot find module '@capacitor/core'"

**Soluzione**:
```bash
# Reinstalla dipendenze
rm -rf node_modules package-lock.json
npm install
```

#### 3. API non raggiungibile su mobile

**Causa**: Uso di localhost su dispositivo mobile

**Soluzione**:
```bash
# 1. Trova il tuo IP
ipconfig  # Windows

# 2. Aggiorna .env
VITE_API_URL=http://192.168.1.100:5001/api

# 3. Configura backend per accettare connessioni esterne
# Vedi sezione "Configurazione Backend"

# 4. Rebuild
npm run mobile:build
```

#### 4. Errore CORS su mobile

**Soluzione**: Configura CORS nel backend per accettare richieste da qualsiasi origine (solo development) o specifiche origini (production).

#### 5. Splash Screen non appare

**Soluzione**:
```bash
# iOS: Aggiungi immagini splash in Xcode
# Android: Aggiungi splash.png in res/drawable

# O usa Capacitor Assets CLI
npm install -g @capacitor/assets
npx capacitor-assets generate --iconPath ./icon.png --splashPath ./splash.png
```

#### 6. Build iOS fallisce

**Possibili cause**:
- CocoaPods non installato: `sudo gem install cocoapods`
- Dipendenze non aggiornate: `cd ios && pod install`
- Cache corrotta: `cd ios && pod deintegrate && pod install`

#### 7. Build Android fallisce

**Possibili cause**:
- SDK non configurato: Verifica in Android Studio > SDK Manager
- Gradle cache corrotta:
  ```bash
  cd android
  ./gradlew clean
  ./gradlew build
  ```
- Variabili ambiente non configurate: Verifica ANDROID_HOME

---

## Best Practices

### 1. Gestione Versioni

Mantieni sincronizzate le versioni:
- `package.json` → `"version": "1.0.0"`
- iOS: Xcode → Target → General → Version & Build
- Android: `android/app/build.gradle` → `versionName` & `versionCode`

### 2. Icone e Splash Screen

Usa [Capacitor Assets](https://github.com/ionic-team/capacitor-assets) per generare automaticamente:

```bash
npm install -g @capacitor/assets

# Prepara:
# - icon.png (1024x1024)
# - splash.png (2732x2732)

npx capacitor-assets generate
```

### 3. Sicurezza

- **Non committare** file `.env` con credenziali reali
- Usa **HTTPS** in production
- Abilita **App Transport Security** su iOS
- Implementa **Certificate Pinning** per API critiche
- Usa **Capacitor Preferences** invece di localStorage per dati sensibili

### 4. Performance

- **Lazy Loading**: Carica componenti solo quando necessario
- **Code Splitting**: Vite lo fa automaticamente
- **Image Optimization**: Comprimi immagini prima del deploy
- **Bundle Size**: Monitora con `npm run build -- --analyze`

### 5. Testing

Testa sempre su:
- Emulatore iOS (diversi modelli)
- Emulatore Android (diversi API level)
- Dispositivi fisici (iOS e Android)
- Diverse dimensioni di schermo
- Modalità offline (Network plugin)

### 6. CI/CD

Considera setup automatico con:
- **GitHub Actions** per build automatiche
- **Fastlane** per deployment iOS e Android
- **Codemagic** o **Bitrise** per CI/CD mobile

### 7. Analytics e Monitoring

Integra:
- **Firebase Analytics**
- **Sentry** per error tracking
- **App Store Connect Analytics** / **Google Play Console**

---

## Aggiornamenti

### Aggiornare Capacitor

```bash
# Aggiorna tutte le dipendenze Capacitor
npm run mobile:update

# O manualmente
npm install @capacitor/cli@latest @capacitor/core@latest
npm install @capacitor/ios@latest @capacitor/android@latest
npm install @capacitor/app@latest @capacitor/splash-screen@latest
# ... altri plugin

# Sync dopo aggiornamento
npm run mobile:sync
```

### Aggiornare Piattaforme Native

```bash
# Aggiorna piattaforme native
npx cap update

# iOS: Aggiorna pods
cd ios && pod update && cd ..

# Android: Aggiorna Gradle se necessario
```

---

## Risorse Utili

### Documentazione
- [Capacitor Official Docs](https://capacitorjs.com/docs)
- [Ionic Capacitor Plugins](https://capacitorjs.com/docs/plugins)
- [Vite Docs](https://vitejs.dev/)

### Community
- [Capacitor Discord](https://discord.gg/UPYYRhtyzp)
- [Ionic Forum](https://forum.ionicframework.com/)
- [Stack Overflow - Capacitor](https://stackoverflow.com/questions/tagged/capacitor)

### Tools
- [Capacitor Assets Generator](https://github.com/ionic-team/capacitor-assets)
- [App Icon Generator](https://www.appicon.co/)
- [Android Asset Studio](https://romannurik.github.io/AndroidAssetStudio/)

---

## Supporto

Per problemi specifici al progetto Turna, contatta il team di sviluppo.

Per problemi con Capacitor, consulta:
- [Capacitor GitHub Issues](https://github.com/ionic-team/capacitor/issues)
- [Community Forum](https://forum.ionicframework.com/c/capacitor)

---

## Changelog

### v1.0.0 (2025-11-24)
- Configurazione iniziale Capacitor
- Setup iOS e Android
- Integrazione plugin essenziali
- Documentazione completa

---

**Buon sviluppo mobile con Turna!**
