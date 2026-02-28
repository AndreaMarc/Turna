# Setup e Installazione - Turna

Guida completa per configurare e avviare il progetto Turna in ambiente di sviluppo.

## 📋 Prerequisiti

### Software Richiesto
- **Node.js**: versione 20.x o superiore
- **Yarn**: package manager (installabile con `npm install -g yarn`)
- **.NET SDK**: versione 8.0
- **MySQL**: versione 8.0+ (o accesso al server remoto OVH)
- **Git**: per version control

### Editor Consigliati
- **Visual Studio Code** con estensioni:
  - ESLint
  - Prettier
  - C# Dev Kit
  - Vite
- **Visual Studio 2022** (opzionale, per backend)

## 🚀 Installazione

### 1. Clone del Repository

```bash
git clone <repository-url>
cd Turna
```

### 2. Setup Frontend

```bash
cd Frontend
yarn install
```

Crea il file `.env` copiando `.env.example`:
```bash
cp .env.example .env
```

Modifica `.env` se necessario:
```env
VITE_API_URL=https://localhost:5001/api
VITE_APP_ENV=development
```

### 3. Setup Backend

```bash
cd Backend
dotnet restore
```

Il file `appsettings.json` contiene già la configurazione del database MySQL OVH:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=193.70.84.182;Port=3306;Database=myshop;User=offertajob;Password=Maestrale2004!;CharSet=utf8mb4;"
  }
}
```

**Nota**: Per ambiente di produzione, usa `appsettings.Production.json` con credenziali sicure.

### 4. Setup Database

#### Verifica Connessione MySQL

Testa la connessione al database OVH:
```bash
mysql -h 193.70.84.182 -P 3306 -u offertajob -p myshop
# Password: Maestrale2004!
```

#### Esegui Migration EF Core

Dalla cartella `Backend/`:
```bash
# Crea la prima migration (se necessario)
dotnet ef migrations add InitialCreate

# Applica migration al database
dotnet ef database update
```

Questo creerà tutte le tabelle necessarie nel database `myshop` su OVH.

## ▶️ Avvio Applicazione

### Avvio Frontend

```bash
cd Frontend
yarn dev
```

L'applicazione sarà disponibile su: `http://localhost:5173`

### Avvio Backend

```bash
cd Backend
dotnet run
```

oppure con hot reload:
```bash
dotnet watch run
```

L'API sarà disponibile su:
- HTTPS: `https://localhost:5001`
- HTTP: `http://localhost:5000`
- Swagger UI: `https://localhost:5001/swagger`

### Verifica Health Check

Testa che l'API risponda:
```bash
curl https://localhost:5001/health
```

Risposta attesa:
```json
{
  "status": "healthy",
  "timestamp": "2025-11-24T10:00:00Z",
  "service": "Turna API"
}
```

## 🧪 Esecuzione Test

### Test Frontend
```bash
cd Frontend
yarn test
```

### Test Backend
```bash
cd Backend
dotnet test
```

## 🔧 Comandi Utili

### Frontend
```bash
yarn dev          # Avvia development server
yarn build        # Build per produzione
yarn preview      # Preview build di produzione
yarn lint         # Controlla codice con ESLint
yarn format       # Formatta codice con Prettier
```

### Backend
```bash
dotnet run                           # Avvia applicazione
dotnet watch run                     # Avvia con hot reload
dotnet build                         # Compila progetto
dotnet test                          # Esegue test
dotnet ef migrations add <Nome>      # Crea nuova migration
dotnet ef database update            # Applica migration
dotnet ef database drop              # Elimina database (⚠️ attenzione!)
```

## 🐛 Troubleshooting

### Errore: "Unable to connect to MySQL server"

**Problema**: Backend non riesce a connettersi al database.

**Soluzioni**:
1. Verifica che il server MySQL OVH sia raggiungibile:
   ```bash
   ping 193.70.84.182
   ```
2. Controlla che le porte siano aperte (firewall)
3. Verifica credenziali in `appsettings.json`
4. Controlla i log del backend per dettagli

### Errore: "Port 5173 is already in use"

**Problema**: Un altro processo sta usando la porta del frontend.

**Soluzioni**:
```bash
# Windows
netstat -ano | findstr :5173
taskkill /PID <PID> /F

# Linux/Mac
lsof -i :5173
kill -9 <PID>
```

### Errore: "Certificate validation failed"

**Problema**: Certificato SSL self-signed non fidato in sviluppo.

**Soluzioni**:
```bash
# Fidati del certificato di sviluppo .NET
dotnet dev-certs https --trust
```

### Errore Migration: "Table already exists"

**Problema**: Migration applicata quando tabelle esistono già.

**Soluzioni**:
```bash
# Opzione 1: Resetta database (⚠️ perde tutti i dati!)
dotnet ef database drop
dotnet ef database update

# Opzione 2: Crea baseline migration
dotnet ef migrations add InitialCreate --context ApplicationDbContext
```

## 🌐 Configurazione Ambiente

### Variabili d'Ambiente Frontend

Crea `Frontend/.env`:
```env
VITE_API_URL=https://localhost:5001/api
VITE_APP_ENV=development
VITE_APP_NAME=Turna
VITE_APP_VERSION=1.0.0
```

### Variabili d'Ambiente Backend

Usa `appsettings.Development.json` per override locali (non committare):
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Port=3306;Database=turna_local;User=root;Password=local;"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```

## 📚 Prossimi Passi

Dopo aver completato il setup:

1. **Crea lo schema database**: Usa `mysql-manager` agent per definire le tabelle
2. **Popola dati di test**: Usa `data-seeder` agent per inserire dati demo
3. **Crea API endpoints**: Usa `api-creator-dotnet` per backend endpoints
4. **Crea componenti React**: Usa `component-creator` per UI
5. **Scrivi test**: Usa `test-engineer` per test suite

## 💡 Suggerimenti

- Usa **Visual Studio Code** con workspace multi-root per gestire frontend e backend insieme
- Abilita **hot reload** su entrambi gli ambienti per sviluppo rapido
- Consulta **Swagger UI** (`/swagger`) per documentazione API interattiva
- Monitora i **log del backend** per debugging
- Usa **React DevTools** nel browser per debugging frontend

---

Per domande o problemi, consulta la [documentazione completa](./ARCHITECTURE.md) o apri una issue.
