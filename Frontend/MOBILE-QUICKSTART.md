# Turna Mobile - Quick Start Guide

Guida rapida per iniziare con lo sviluppo mobile.

## Setup Rapido (5 minuti)

### Windows

```powershell
# 1. Esegui lo script di setup
.\setup-mobile.ps1

# 2. Configura l'URL del backend
# Modifica .env.development con il tuo IP locale
notepad .env.development

# 3. Build e test
npm run mobile:build:android
```

### macOS/Linux

```bash
# 1. Esegui lo script di setup
chmod +x setup-mobile.sh
./setup-mobile.sh

# 2. Configura l'URL del backend
nano .env.development

# 3. Build e test
npm run mobile:build:ios     # Per iOS
npm run mobile:build:android # Per Android
```

## Comandi Essenziali

```bash
# Development
npm run dev                    # Dev server web (http://localhost:5173)
npm run build                  # Build production

# Mobile - Build e Sync
npm run mobile:build          # Build + sync tutte le piattaforme
npm run mobile:build:ios      # Build + sync + apri Xcode
npm run mobile:build:android  # Build + sync + apri Android Studio

# Mobile - Solo Sync (dopo modifiche)
npm run mobile:sync           # Sync tutte le piattaforme
npm run mobile:sync:ios       # Sync solo iOS
npm run mobile:sync:android   # Sync solo Android

# Mobile - Apri IDE nativi
npm run mobile:open:ios       # Apri Xcode
npm run mobile:open:android   # Apri Android Studio
```

## Configurazione API per Testing Mobile

### Su Emulatore

Gli emulatori possono usare `localhost`:

```env
# .env.development
VITE_API_URL=https://localhost:5001/api
```

### Su Dispositivo Fisico

I dispositivi fisici NON possono usare `localhost`. Usa il tuo IP locale:

#### 1. Trova il tuo IP:

**Windows:**
```powershell
ipconfig
# Cerca "IPv4 Address" sotto la tua connessione WiFi/Ethernet
# Esempio: 192.168.1.100
```

**macOS/Linux:**
```bash
ifconfig | grep "inet "
# O
ip addr show
```

#### 2. Configura Backend

Il backend deve accettare connessioni dalla rete locale.

**ASP.NET Core - launchSettings.json:**
```json
{
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": false,
      "applicationUrl": "http://0.0.0.0:5000",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
```

**Firewall:** Assicurati che il firewall permetta connessioni sulla porta 5000/5001.

#### 3. Aggiorna URL Frontend

```env
# .env.development
VITE_API_URL=http://192.168.1.100:5001/api  # USA IL TUO IP!
```

#### 4. Rebuild

```bash
npm run mobile:build
```

## Workflow Tipico

### Prima Volta

```bash
# 1. Setup iniziale
npm install
npm run build

# 2. Aggiungi piattaforme
npm run mobile:add:ios      # Solo macOS
npm run mobile:add:android

# 3. Test
npm run mobile:build:android
# In Android Studio: Run > Run 'app'
```

### Sviluppo Quotidiano

```bash
# 1. Fai modifiche al codice React

# 2. Build
npm run build

# 3. Sync
npm run mobile:sync

# 4. L'app si aggiornerà automaticamente nell'emulatore/dispositivo
```

## Testing

### Emulatore iOS (solo macOS)

```bash
npm run mobile:build:ios

# In Xcode:
# 1. Seleziona un simulatore (es: iPhone 15)
# 2. Clicca Play ▶️
```

### Emulatore Android

```bash
npm run mobile:build:android

# In Android Studio:
# 1. Avvia un emulatore (AVD Manager)
# 2. Clicca Run > Run 'app'
```

### Dispositivo Fisico

#### iOS:
1. Collega iPhone al Mac
2. In Xcode > Preferences > Accounts, aggiungi Apple ID
3. Nel progetto, seleziona il tuo Team
4. Seleziona il dispositivo e clicca Run

#### Android:
1. Attiva "Opzioni sviluppatore" sul dispositivo
2. Attiva "Debug USB"
3. Collega il dispositivo
4. In Android Studio, seleziona il dispositivo e Run

## Troubleshooting Rapido

### Problema: "Cannot find module '@capacitor/core'"
```bash
rm -rf node_modules package-lock.json
npm install
```

### Problema: "Class extends value undefined" (npm)
```bash
# Passa a Node.js 20 LTS
nvm install 20
nvm use 20
npm install
```

### Problema: API non raggiungibile su mobile
1. Verifica che NON stai usando `localhost` su dispositivo fisico
2. Usa il tuo IP locale: `http://192.168.1.X:5001/api`
3. Configura il backend per accettare connessioni esterne
4. Verifica il firewall
5. Rebuild: `npm run mobile:build`

### Problema: Build iOS fallisce
```bash
cd ios
pod deintegrate
pod install
cd ..
npm run mobile:sync:ios
```

### Problema: Build Android fallisce
```bash
cd android
./gradlew clean
cd ..
npm run mobile:sync:android
```

## Risorse

- **Documentazione completa:** `README-MOBILE.md`
- **Capacitor Docs:** https://capacitorjs.com/docs
- **Ionic Forum:** https://forum.ionicframework.com/

## Supporto

Per problemi specifici del progetto Turna, contatta il team di sviluppo.

---

**Buon sviluppo! 🚀**
