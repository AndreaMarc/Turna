# Turna API - Guida Utilizzo

Guida rapida per utilizzare le API REST di Turna.

## 🚀 Avvio dell'API

```bash
cd Backend
dotnet run
```

L'API sarà disponibile su:
- **HTTPS**: https://localhost:5001
- **HTTP**: http://localhost:5000
- **Swagger UI**: https://localhost:5001/swagger

## 🔐 Autenticazione

Tutti gli endpoint (eccetto login/register) richiedono autenticazione JWT.

### Header Richiesto
```http
Authorization: Bearer {your_jwt_token}
```

## 📘 Endpoints Disponibili

### 1. Auth - Autenticazione

#### POST `/api/auth/login`
Login utente e ottenimento token JWT.

**Request Body**:
```json
{
  "email": "admin@turna.com",
  "password": "Demo123!"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresAt": "2025-11-25T12:00:00Z",
    "user": {
      "id": 1,
      "email": "admin@turna.com",
      "firstName": "Super",
      "lastName": "Admin",
      "fullName": "Super Admin",
      "role": "SuperAdmin",
      "companyId": null,
      "siteId": null
    }
  },
  "message": "Login effettuato con successo",
  "timestamp": "2025-11-24T12:00:00Z"
}
```

#### POST `/api/auth/register`
Registrazione nuovo utente.

**Request Body**:
```json
{
  "email": "nuovo@test.com",
  "password": "Password123!",
  "firstName": "Mario",
  "lastName": "Rossi",
  "phoneNumber": "+39 340 1234567",
  "role": 3,
  "companyId": 1,
  "siteId": 1
}
```

**Ruoli Disponibili**:
- `0` = SuperAdmin
- `1` = Owner
- `2` = Manager
- `3` = Employee

**Response** (201 Created):
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiresAt": "2025-11-25T12:00:00Z",
    "user": { ... }
  },
  "message": "Registrazione completata con successo"
}
```

#### GET `/api/auth/me`
Ottieni informazioni utente corrente (richiede autenticazione).

**Headers**:
```
Authorization: Bearer {token}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "id": 1,
    "email": "admin@turna.com",
    "firstName": "Super",
    "lastName": "Admin",
    "fullName": "Super Admin",
    "role": "SuperAdmin",
    "companyId": null,
    "siteId": null
  }
}
```

#### GET `/api/auth/test`
Test endpoint (senza autenticazione).

**Response** (200 OK):
```json
{
  "success": true,
  "message": "API Auth funzionante",
  "data": {
    "serverTime": "2025-11-24T12:00:00Z",
    "version": "1.0.0"
  }
}
```

### 2. Health - Diagnostica

#### GET `/health`
Verifica stato dell'API (senza autenticazione).

**Response** (200 OK):
```json
{
  "status": "healthy",
  "timestamp": "2025-11-24T12:00:00Z",
  "service": "Turna API"
}
```

## 🧪 Test con cURL

### Login
```bash
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{
    "email": "admin@turna.com",
    "password": "Demo123!"
  }' \
  -k
```

### Ottenere info utente corrente
```bash
curl -X GET https://localhost:5001/api/auth/me \
  -H "Authorization: Bearer YOUR_TOKEN_HERE" \
  -k
```

### Registrazione nuovo utente
```bash
curl -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "email": "nuovo@test.com",
    "password": "Password123!",
    "firstName": "Mario",
    "lastName": "Rossi",
    "role": 3,
    "siteId": 1
  }' \
  -k
```

## 🔑 Credenziali Demo

Puoi usare questi account per testare:

**SuperAdmin**:
- Email: `admin@turna.com`
- Password: `Demo123!`

**Owner**:
- Email: `Apuleio_Poletti@gmail.com`
- Password: `Demo123!`

**Manager**:
- Email: `Orio53@email.it`
- Password: `Demo123!`

**Employee**:
- Email: `Antigone.Serafini7@hotmail.com`
- Password: `Demo123!`

## 📊 Formato Risposte API

### Successo
```json
{
  "success": true,
  "data": { ... },
  "message": "Operazione completata",
  "timestamp": "2025-11-24T12:00:00Z"
}
```

### Errore
```json
{
  "success": false,
  "message": "Descrizione errore",
  "errors": ["Dettaglio 1", "Dettaglio 2"],
  "timestamp": "2025-11-24T12:00:00Z"
}
```

## 🔐 Sicurezza

### Password Requirements
Le password devono:
- Essere almeno 8 caratteri
- Contenere almeno una maiuscola
- Contenere almeno una minuscola
- Contenere almeno un numero
- Contenere almeno un carattere speciale (@$!%*?&)

### Token JWT
- **Durata**: 1440 minuti (24 ore)
- **Algorithm**: HS256
- **Claims inclusi**: userId, email, nome, ruolo, companyId, siteId

## 📝 Codici di Stato HTTP

| Codice | Significato |
|--------|-------------|
| 200 | OK - Successo |
| 201 | Created - Risorsa creata |
| 400 | Bad Request - Dati invalidi |
| 401 | Unauthorized - Non autenticato |
| 403 | Forbidden - Non autorizzato |
| 404 | Not Found - Risorsa non trovata |
| 409 | Conflict - Conflitto (es. email duplicata) |
| 500 | Internal Server Error - Errore server |

## 🌐 CORS

L'API accetta richieste da:
- `http://localhost:5173` (Vite dev server)
- `https://localhost:5173`

Per aggiungere altri origin, modifica `Program.cs`:
```csharp
policy.WithOrigins("http://localhost:5173", "http://tuodominio.com")
```

## 📄 Swagger UI

Accedi a Swagger UI per testare interattivamente le API:
```
https://localhost:5001/swagger
```

### Come usare Swagger con JWT:
1. Chiama `/api/auth/login` per ottenere il token
2. Clicca sul pulsante "Authorize" in alto a destra
3. Inserisci: `Bearer {il_tuo_token}`
4. Clicca "Authorize"
5. Ora puoi chiamare gli endpoint protetti

## 📋 Shifts - Gestione Turni

### GET `/api/shifts`
Lista turni con filtri e paginazione.

**Query Parameters**:
- `SiteId` (int, optional)
- `EmployeeId` (int, optional)
- `StartDate` (DateTime, optional)
- `EndDate` (DateTime, optional)
- `Status` (ShiftStatus, optional): 0=Scheduled, 1=InProgress, 2=Completed, 3=Cancelled
- `Page` (int, default: 1)
- `PageSize` (int, default: 20)

**Authorization**: Bearer token richiesto

### POST `/api/shifts`
Crea nuovo turno (Manager+).

**Body**:
```json
{
  "siteId": 1,
  "employeeId": 5,
  "role": "Cameriere",
  "startTime": "2025-11-25T09:00:00Z",
  "endTime": "2025-11-25T17:00:00Z",
  "notes": "Turno pranzo"
}
```

**Authorization**: Manager, Owner, SuperAdmin

### POST `/api/shifts/{id}/clock-in`
Dipendente inizia il turno.

**Authorization**: Employee

### POST `/api/shifts/{id}/clock-out`
Dipendente termina il turno.

**Authorization**: Employee

## 📝 Shift Requests - Richieste Turno

### GET `/api/shiftrequests`
Lista richieste con filtri.

**Query Parameters**:
- `EmployeeId` (int, optional)
- `ApprovedBy` (int, optional)
- `Type` (RequestType, optional): 0=Leave, 1=SwapShift, 2=ExtraShift, 3=Absence
- `Status` (RequestStatus, optional): 0=Pending, 1=Approved, 2=Rejected, 3=Cancelled
- `StartDate` (DateTime, optional)
- `EndDate` (DateTime, optional)
- `Page` (int, default: 1)
- `PageSize` (int, default: 20)

### POST `/api/shiftrequests`
Crea nuova richiesta (Employee).

**Body**:
```json
{
  "type": 0,
  "requestedDateStart": "2025-12-01T00:00:00Z",
  "requestedDateEnd": "2025-12-05T00:00:00Z",
  "reason": "Ferie natalizie"
}
```

### POST `/api/shiftrequests/{id}/review`
Approva o rifiuta richiesta (Manager+).

**Body**:
```json
{
  "approved": true,
  "rejectionReason": null
}
```

**Authorization**: Manager, Owner, SuperAdmin

## 🔔 Notifications - Notifiche

### GET `/api/notifications`
Lista notifiche dell'utente corrente.

**Query Parameters**:
- `IsRead` (bool, optional)
- `Type` (NotificationType, optional): 0=ShiftAssigned, 1=ShiftChanged, 2=ShiftCancelled, 3=RequestApproved, 4=RequestRejected, 5=SwapRequest, 6=Reminder, 7=Announcement
- `Page` (int, default: 1)
- `PageSize` (int, default: 20)

### GET `/api/notifications/unread/count`
Conta notifiche non lette.

**Response**:
```json
{
  "success": true,
  "data": 5,
  "message": "5 notifiche non lette"
}
```

### PUT `/api/notifications/{id}/mark-read`
Segna notifica come letta.

### PUT `/api/notifications/mark-all-read`
Segna tutte le notifiche come lette.

### DELETE `/api/notifications/{id}`
Elimina notifica.

## 👥 Users - Gestione Utenti

### GET `/api/users`
Lista utenti (Manager+).

**Query Parameters**:
- `Role` (UserRole, optional): 0=SuperAdmin, 1=Owner, 2=Manager, 3=Employee
- `CompanyId` (int, optional)
- `SiteId` (int, optional)
- `IsActive` (bool, optional)
- `Search` (string, optional) - Cerca per nome, cognome, email
- `Page` (int, default: 1)
- `PageSize` (int, default: 20)

**Authorization**: Manager, Owner, SuperAdmin

**Note**: Manager vede solo utenti della propria sede, Owner solo della propria azienda.

### POST `/api/users`
Crea nuovo utente (Manager+).

**Body**:
```json
{
  "email": "nuovo@esempio.com",
  "password": "Password123!",
  "firstName": "Mario",
  "lastName": "Rossi",
  "phoneNumber": "+39 340 1234567",
  "role": 3,
  "siteId": 1
}
```

### PUT `/api/users/{id}`
Aggiorna utente esistente (Manager+).

### DELETE `/api/users/{id}`
Disattiva utente (Manager+).

---

**Versione API**: 1.0.0
**Ultima modifica**: 2025-11-24
**Endpoint implementati**: 25+
