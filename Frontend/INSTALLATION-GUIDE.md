# Turna Mobile - Guida all'Installazione

## Problema Attuale: Incompatibilità npm con Node.js v24

Il progetto attualmente non può installare le dipendenze con Node.js v24.10.0 a causa di un errore noto:
```
npm error Class extends value undefined is not a constructor or null
```

## Soluzioni

### Opzione 1: Usa Node.js 20 LTS (RACCOMANDATO)

Questa è la soluzione più semplice e affidabile.

#### Con nvm (Node Version Manager)

**Windows (nvm-windows):**
```powershell
# Scarica nvm-windows da: https://github.com/coreybutler/nvm-windows/releases

# Installa Node.js 20 LTS
nvm install 20.10.0

# Usa Node.js 20
nvm use 20.10.0

# Verifica
node --version  # Dovrebbe mostrare v20.10.0

# Installa dipendenze
cd C:\Projects\Turna\Frontend
npm install
```

**macOS/Linux (nvm):**
```bash
# Installa nvm se non lo hai
curl -o- https://raw.githubusercontent.com/nvm-sh/nvm/v0.39.0/install.sh | bash

# Installa Node.js 20 LTS
nvm install 20

# Usa Node.js 20
nvm use 20

# Verifica
node --version  # Dovrebbe mostrare v20.x.x

# Installa dipendenze
cd /path/to/Turna/Frontend
npm install
```

### Opzione 2: Usa Yarn invece di npm

Yarn potrebbe funzionare meglio con Node.js v24.

```bash
# Installa Yarn globalmente
npm install -g yarn

# Oppure usa corepack (incluso con Node.js)
corepack enable
corepack prepare yarn@stable --activate

# Installa dipendenze con Yarn
cd C:\Projects\Turna\Frontend
yarn install

# Usa yarn per gli script
yarn dev
yarn build
yarn mobile:build
```

### Opzione 3: Installazione Manuale delle Dipendenze Capacitor

Se le opzioni precedenti non funzionano, puoi installare manualmente:

```bash
# 1. Installa dipendenze base (dovrebbero funzionare)
npm install react react-dom react-router-dom axios

# 2. Prova a installare Capacitor separatamente
npm install @capacitor/core@6.0.0
npm install --save-dev @capacitor/cli@6.0.0

# 3. Se funziona, aggiungi le piattaforme
npm install @capacitor/ios@6.0.0
npm install @capacitor/android@6.0.0

# 4. Installa i plugin
npm install @capacitor/app@6.0.0
npm install @capacitor/splash-screen@6.0.0
npm install @capacitor/status-bar@6.0.0
npm install @capacitor/network@6.0.0
npm install @capacitor/preferences@6.0.0
npm install @capacitor/keyboard@6.0.0
```

## Verifica Installazione

Dopo aver installato con successo:

```bash
# Verifica che Capacitor sia installato
npx cap --version

# Verifica le dipendenze
npm list @capacitor/core @capacitor/cli

# Dovresti vedere:
# @capacitor/core@6.0.0
# @capacitor/cli@6.0.0
```

## Prossimi Passi

Una volta installate le dipendenze, procedi con:

1. **Build iniziale**
   ```bash
   npm run build
   ```

2. **Aggiungi piattaforme**
   ```bash
   npm run mobile:add:ios      # Solo macOS
   npm run mobile:add:android
   ```

3. **Test**
   ```bash
   npm run mobile:build:android
   ```

## Alternative: Setup da Zero

Se continui ad avere problemi, puoi ricreare il progetto:

```bash
# 1. Backup del codice sorgente
cp -r src src_backup

# 2. Crea nuovo progetto Vite
npm create vite@latest turna-new -- --template react-ts

# 3. Copia il codice
cd turna-new
rm -rf src
cp -r ../src_backup src

# 4. Installa dipendenze
npm install

# 5. Copia le configurazioni
cp ../package.json .
cp ../vite.config.ts .
cp ../capacitor.config.ts .

# 6. Installa Capacitor
npm install
```

## Supporto

Se nessuna soluzione funziona:

1. Verifica la versione di Node.js: `node --version`
2. Verifica la versione di npm: `npm --version`
3. Pulisci la cache: `npm cache clean --force`
4. Elimina `node_modules` e `package-lock.json`: `rm -rf node_modules package-lock.json`
5. Riprova l'installazione

Per assistenza specifica, contatta il team di sviluppo con:
- Output completo dell'errore
- Versione Node.js e npm
- Sistema operativo

---

**Nota**: Questo problema è temporaneo e dovrebbe essere risolto con i prossimi aggiornamenti di npm o Node.js. Per ora, usa Node.js 20 LTS.
