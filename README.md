# Turna - Sistema di Gestione Turni

Applicazione web e mobile per la gestione dei turni del personale in aziende (bar, ristoranti, hotel, etc.)

## 🚀 Tecnologie Utilizzate

### Frontend
- React 18+ con TypeScript
- Vite (build tool)
- React Router (navigazione)
- Axios (HTTP client)
- CSS Modules (styling)

### Backend
- ASP.NET Core 8.0
- Entity Framework Core (ORM)
- MySQL Database
- JWT Authentication
- Swagger/OpenAPI

### Database
- MySQL 8.0+
- Server OVH: 193.70.84.182
- Database: myshop

## 📁 Struttura del Progetto

```
Turna/
├── Frontend/              # Applicazione React
│   ├── src/
│   │   ├── components/    # Componenti riutilizzabili
│   │   ├── pages/         # Pagine/views
│   │   ├── services/      # Servizi API
│   │   ├── utils/         # Utilità e helper
│   │   ├── hooks/         # Custom React hooks
│   │   ├── styles/        # Stili globali
│   │   ├── assets/        # Immagini, font, etc.
│   │   ├── App.tsx        # Componente principale
│   │   └── main.tsx       # Entry point
│   └── public/            # File statici
│
├── Backend/               # API ASP.NET Core
│   ├── Controllers/       # Controller API
│   ├── Services/          # Business logic
│   ├── Models/            # Entity models
│   ├── DTOs/              # Data Transfer Objects
│   ├── Middleware/        # Custom middleware
│   ├── Configuration/     # Configurazioni
│   └── Program.cs         # Entry point
│
├── Database/              # Script database
│   ├── Migrations/        # Migration EF Core
│   └── Seeds/             # Dati iniziali
│
├── Tests/                 # Test suite
│   ├── Backend.UnitTests/
│   ├── Backend.IntegrationTests/
│   └── Frontend.Tests/
│
└── docs/                  # Documentazione
    ├── SETUP.md           # Guida installazione
    ├── ARCHITECTURE.md    # Architettura
    ├── API.md             # Documentazione API
    └── DATABASE.md        # Schema database
```

## 🔧 Setup e Installazione

### Prerequisiti
- Node.js 20+ e Yarn
- .NET 8.0 SDK
- MySQL 8.0+ (o accesso al server OVH)
- Visual Studio 2022 o Visual Studio Code

### Frontend

```bash
cd Frontend
yarn install
yarn dev
```

Il frontend sarà disponibile su `http://localhost:5173`

### Backend

```bash
cd Backend
dotnet restore
dotnet run
```

Il backend sarà disponibile su `https://localhost:5001` (Swagger: `/swagger`)

### Database

1. Configura le variabili d'ambiente nel backend (vedi `appsettings.json`)
2. Esegui le migration:
   ```bash
   cd Backend
   dotnet ef database update
   ```

## 🔑 Credenziali Demo

Dopo il seeding del database, potrai accedere con:

**Super Admin**
- Email: admin@turna.com
- Password: Admin123!

**Owner di Test**
- Email: owner@test.com
- Password: Owner123!

**Manager di Test**
- Email: manager@test.com
- Password: Manager123!

**Dipendente di Test**
- Email: dipendente@test.com
- Password: Dipendente123!

## 👥 Ruoli e Funzionalità

### Super Admin
- Gestione di tutte le aziende sulla piattaforma
- Dashboard globale e reportistica
- Configurazione abbonamenti

### Owner/Titolare
- Gestione completa della propria azienda
- Gestione multi-sede
- Reportistica avanzata
- Approvazione richieste

### Manager/Responsabile
- Gestione turni della propria sede
- Approvazione richieste dipendenti
- Monitoraggio presenze
- Comunicazioni con il team

### Dipendente/Staff
- Visualizzazione turni personali
- Richieste ferie e cambi turno
- Scambio turni con colleghi
- Clock in/out

## 📱 App Mobile

L'applicazione supporta anche versioni native mobile per Android e iOS tramite React Native (da configurare).

## 📄 Licenza

Proprietario - Tutti i diritti riservati

## 📧 Contatti

Per supporto o informazioni: [email da definire]

---

**Versione**: 1.0.0
**Ultimo aggiornamento**: 2025-11-24
