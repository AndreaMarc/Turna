# Architettura - Turna

Documentazione dell'architettura del sistema Turna per la gestione dei turni aziendali.

## 🏗️ Panoramica Architetturale

Turna segue un'architettura **client-server a 3 livelli** (three-tier architecture):

```
┌─────────────────────────────────────────┐
│         PRESENTATION LAYER              │
│    (React Frontend - TypeScript)        │
│                                         │
│  - Componenti React                     │
│  - State Management                     │
│  - Routing & Navigation                 │
│  - API Client (Axios)                   │
└──────────────┬──────────────────────────┘
               │ HTTPS / REST API
               │
┌──────────────▼──────────────────────────┐
│         APPLICATION LAYER               │
│    (ASP.NET Core 8 - C#)               │
│                                         │
│  - Controllers (API Endpoints)          │
│  - Services (Business Logic)            │
│  - DTOs (Data Transfer Objects)         │
│  - Middleware (Auth, Logging, etc.)     │
└──────────────┬──────────────────────────┘
               │ Entity Framework Core
               │
┌──────────────▼──────────────────────────┐
│            DATA LAYER                   │
│         (MySQL Database)                │
│                                         │
│  - User Tables                          │
│  - Company & Site Tables                │
│  - Shift Tables                         │
│  - Request Tables                       │
└─────────────────────────────────────────┘
```

## 🎯 Stack Tecnologico

### Frontend
- **Framework**: React 18+
- **Linguaggio**: TypeScript 5+
- **Build Tool**: Vite
- **HTTP Client**: Axios
- **Routing**: React Router v6
- **Styling**: CSS Modules + CSS Variables

### Backend
- **Framework**: ASP.NET Core 8.0
- **Linguaggio**: C# 12
- **ORM**: Entity Framework Core 8.0
- **Database Driver**: Pomelo.EntityFrameworkCore.MySql
- **Authentication**: JWT Bearer Tokens
- **Documentation**: Swagger/OpenAPI

### Database
- **DBMS**: MySQL 8.0
- **Hosting**: OVH VPS (193.70.84.182)
- **Charset**: utf8mb4 (supporto emoji e caratteri Unicode)

### DevOps (Futuro)
- **Containerization**: Docker + Docker Compose
- **CI/CD**: GitHub Actions
- **Web Server**: NGINX (reverse proxy)
- **SSL**: Let's Encrypt

## 📦 Struttura dei Moduli

### Frontend (`/Frontend`)

```
src/
├── components/          # Componenti riutilizzabili
│   ├── common/          # Button, Input, Modal, etc.
│   ├── layout/          # Header, Sidebar, Footer
│   └── features/        # Componenti specifici del dominio
│
├── pages/               # Pagine/Route principali
│   ├── auth/            # Login, Register
│   ├── dashboard/       # Dashboard per ruolo
│   ├── shifts/          # Gestione turni
│   ├── requests/        # Richieste ferie/cambi
│   └── admin/           # Pannello amministrazione
│
├── services/            # Client API e servizi
│   ├── api/             # Axios client e interceptors
│   ├── auth/            # Servizio autenticazione
│   └── shifts/          # Servizio turni
│
├── hooks/               # Custom React Hooks
│   ├── useAuth.ts       # Hook autenticazione
│   ├── useShifts.ts     # Hook gestione turni
│   └── usePermissions.ts
│
├── utils/               # Utility functions
│   ├── date.ts          # Manipolazione date
│   ├── validators.ts    # Validazione form
│   └── formatters.ts    # Formattazione dati
│
├── styles/              # Stili globali e variabili
└── assets/              # Immagini, icone, font
```

### Backend (`/Backend`)

```
Backend/
├── Controllers/         # API Controllers
│   ├── AuthController.cs
│   ├── ShiftsController.cs
│   ├── UsersController.cs
│   └── CompaniesController.cs
│
├── Services/            # Business Logic Layer
│   ├── AuthService.cs
│   ├── ShiftService.cs
│   ├── UserService.cs
│   └── NotificationService.cs
│
├── Models/              # Entity Models (Database)
│   ├── User.cs
│   ├── Company.cs
│   ├── Site.cs
│   ├── Shift.cs
│   └── Request.cs
│
├── DTOs/                # Data Transfer Objects
│   ├── Auth/
│   ├── Shifts/
│   └── Users/
│
├── Middleware/          # Custom Middleware
│   ├── ErrorHandlerMiddleware.cs
│   ├── JwtMiddleware.cs
│   └── LoggingMiddleware.cs
│
└── Configuration/       # Configurazioni
    ├── ApplicationDbContext.cs
    ├── JwtSettings.cs
    └── ServiceExtensions.cs
```

## 🔐 Autenticazione e Autorizzazione

### Flusso di Autenticazione

```
1. User invia credenziali → POST /api/auth/login
2. Backend valida credenziali
3. Backend genera JWT token con claims (userId, role, companyId)
4. Token ritornato al client
5. Client salva token (localStorage/sessionStorage)
6. Client invia token in header Authorization: Bearer <token>
7. Backend valida token e autorizza richiesta
```

### Ruoli e Permessi

```csharp
public enum UserRole
{
    SuperAdmin,    // Amministratore piattaforma
    Owner,         // Proprietario azienda
    Manager,       // Responsabile sede
    Employee       // Dipendente
}
```

**Matrice Permessi** (esempio):

| Azione | SuperAdmin | Owner | Manager | Employee |
|--------|------------|-------|---------|----------|
| Gestire aziende | ✅ | ❌ | ❌ | ❌ |
| Vedere tutte le sedi | ✅ | ✅ | ❌ | ❌ |
| Creare turni | ✅ | ✅ | ✅ (propria sede) | ❌ |
| Vedere propri turni | ✅ | ✅ | ✅ | ✅ |
| Richiedere ferie | ❌ | ❌ | ✅ | ✅ |

## 🗄️ Schema Database (Semplificato)

```sql
-- Tabelle principali

Users
├── Id (PK)
├── Email (Unique)
├── PasswordHash
├── Role (SuperAdmin, Owner, Manager, Employee)
├── CompanyId (FK)
├── SiteId (FK, nullable)
├── FirstName
├── LastName
├── CreatedAt
└── UpdatedAt

Companies
├── Id (PK)
├── Name
├── Type (Restaurant, Bar, Hotel, etc.)
├── OwnerId (FK → Users)
├── SubscriptionPlan
├── CreatedAt
└── UpdatedAt

Sites
├── Id (PK)
├── CompanyId (FK → Companies)
├── Name
├── Address
├── ManagerId (FK → Users)
└── CreatedAt

Shifts
├── Id (PK)
├── SiteId (FK → Sites)
├── EmployeeId (FK → Users)
├── Role (Cameriere, Cuoco, Barista, etc.)
├── StartTime
├── EndTime
├── Status (Scheduled, Completed, Cancelled)
├── Notes
├── CreatedBy (FK → Users)
└── CreatedAt

ShiftRequests
├── Id (PK)
├── EmployeeId (FK → Users)
├── ShiftId (FK → Shifts, nullable)
├── Type (Leave, SwapShift, ExtraShift)
├── Status (Pending, Approved, Rejected)
├── RequestedDate
├── ApprovedBy (FK → Users)
└── CreatedAt
```

Documentazione completa dello schema: [DATABASE.md](./DATABASE.md)

## 🔄 Pattern e Best Practices

### Design Patterns Utilizzati

1. **Repository Pattern** (Entity Framework Core DbContext)
   - Astrazione accesso ai dati
   - Facilita testing e mocking

2. **Service Layer Pattern**
   - Business logic separata dai controller
   - Riutilizzabilità e manutenibilità

3. **DTO Pattern**
   - Disaccoppiamento tra entità DB e API contracts
   - Controllo esposizione dati

4. **Dependency Injection**
   - Inversione delle dipendenze
   - Testabilità e modularità

### Convenzioni di Codice

#### Backend (C#)
```csharp
// PascalCase per classi, metodi, proprietà
public class ShiftService { }
public async Task<ShiftDto> GetShiftByIdAsync(int id) { }

// camelCase per parametri e variabili locali
var shiftId = 1;
string userName = "John";

// Async suffix per metodi asincroni
public async Task<User> GetUserAsync(int id) { }

// Commenti in italiano
// Questo metodo valida le credenziali dell'utente
```

#### Frontend (TypeScript/React)
```typescript
// PascalCase per componenti React
const ShiftCard: React.FC<ShiftCardProps> = ({ shift }) => { }

// camelCase per funzioni, variabili, props
const handleSubmit = () => { }
const userId = 123;

// Arrow functions per componenti e callbacks
const MyComponent = () => { }

// Commenti in italiano
// Questo hook gestisce lo stato dei turni
```

## 📡 API Design

### Struttura Endpoint

```
/api
├── /auth
│   ├── POST /login
│   ├── POST /register
│   ├── POST /refresh-token
│   └── POST /logout
│
├── /users
│   ├── GET    /               (list users)
│   ├── GET    /{id}           (get user)
│   ├── POST   /               (create user)
│   ├── PUT    /{id}           (update user)
│   └── DELETE /{id}           (delete user)
│
├── /companies
│   └── ... (CRUD operations)
│
├── /sites
│   └── ... (CRUD operations)
│
└── /shifts
    ├── GET    /                       (list shifts)
    ├── GET    /{id}                   (get shift)
    ├── POST   /                       (create shift)
    ├── PUT    /{id}                   (update shift)
    ├── DELETE /{id}                   (delete shift)
    ├── GET    /my-shifts              (shifts for current user)
    └── GET    /site/{siteId}          (shifts for site)
```

### Formato Risposte API

**Successo** (2xx):
```json
{
  "success": true,
  "data": { ... },
  "message": "Operation successful"
}
```

**Errore** (4xx, 5xx):
```json
{
  "success": false,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Email already exists",
    "details": { ... }
  }
}
```

## 🚀 Scalabilità e Performance

### Strategie di Ottimizzazione

1. **Database**
   - Indici su foreign keys e campi frequentemente cercati
   - Connection pooling
   - Query eager loading (evita N+1)

2. **Backend**
   - Caching con MemoryCache/Redis (futuro)
   - Async/await per I/O operations
   - Paginazione per liste

3. **Frontend**
   - Code splitting e lazy loading
   - Memoization con React.memo, useMemo, useCallback
   - Virtual scrolling per liste lunghe

## 📈 Monitoring e Logging

### Logging Levels
- **Debug**: Informazioni dettagliate per sviluppo
- **Information**: Eventi normali dell'applicazione
- **Warning**: Eventi anomali ma gestiti
- **Error**: Errori che bloccano operazioni
- **Critical**: Errori critici che richiedono intervento immediato

### Logging Backend (Serilog)
```csharp
_logger.LogInformation("User {UserId} created shift {ShiftId}", userId, shiftId);
_logger.LogError(ex, "Failed to update shift {ShiftId}", shiftId);
```

## 🔮 Roadmap Architetturale

### Fase 1 - MVP (Attuale)
- ✅ Architettura monolitica
- ✅ Autenticazione JWT
- ✅ CRUD operations base

### Fase 2 - Ottimizzazione
- ⏳ Caching Redis
- ⏳ Background jobs (Hangfire)
- ⏳ Real-time notifications (SignalR)

### Fase 3 - Scalabilità
- 🔜 Microservizi (opzionale)
- 🔜 Message queue (RabbitMQ)
- 🔜 CDN per frontend

### Fase 4 - Advanced
- 🔜 Machine Learning per suggerimenti turni
- 🔜 Analytics avanzata
- 🔜 Multi-tenancy database isolation

---

Per dettagli implementativi consulta:
- [SETUP.md](./SETUP.md) - Installazione e configurazione
- [DATABASE.md](./DATABASE.md) - Schema database dettagliato
- [API.md](./API.md) - Documentazione API completa
