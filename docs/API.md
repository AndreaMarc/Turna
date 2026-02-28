# Documentazione API - Turna

Documentazione completa delle API REST del sistema Turna.

**Base URL**: `https://localhost:5001/api` (development)

**Versione API**: v1.0.0

## 🔐 Autenticazione

Tutte le API (eccetto login/register) richiedono autenticazione JWT.

### Header Richiesto
```http
Authorization: Bearer <jwt_token>
```

### Ottenere il Token

**POST** `/api/auth/login`

Request:
```json
{
  "email": "user@example.com",
  "password": "Password123!"
}
```

Response (200 OK):
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIs...",
    "expiresAt": "2025-11-25T10:00:00Z",
    "user": {
      "id": 1,
      "email": "user@example.com",
      "firstName": "Mario",
      "lastName": "Rossi",
      "role": "Employee",
      "companyId": 5,
      "siteId": 12
    }
  }
}
```

---

## 📚 Endpoints

### 1. Authentication (`/api/auth`)

#### POST `/api/auth/register`
Registra un nuovo utente (solo SuperAdmin può creare Owner, Owner può creare Manager/Employee).

**Request Body**:
```json
{
  "email": "newuser@example.com",
  "password": "Password123!",
  "firstName": "Mario",
  "lastName": "Rossi",
  "role": "Employee",
  "companyId": 5,
  "siteId": 12
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "data": {
    "id": 15,
    "email": "newuser@example.com",
    "firstName": "Mario",
    "lastName": "Rossi",
    "role": "Employee"
  },
  "message": "User registered successfully"
}
```

---

#### POST `/api/auth/login`
Effettua login e riceve JWT token.

_(Vedi sezione Autenticazione sopra)_

---

#### POST `/api/auth/refresh-token`
Rinnova il token JWT scaduto.

**Request Body**:
```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "abc123xyz..."
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIs...",
    "expiresAt": "2025-11-26T10:00:00Z"
  }
}
```

---

### 2. Users (`/api/users`)

#### GET `/api/users`
Lista tutti gli utenti (filtrata per ruolo).

**Query Parameters**:
- `companyId` (int, optional): Filtra per azienda
- `siteId` (int, optional): Filtra per sede
- `role` (string, optional): Filtra per ruolo
- `page` (int, default: 1): Numero pagina
- `pageSize` (int, default: 20): Elementi per pagina

**Permissions**:
- SuperAdmin: vede tutti
- Owner: vede solo della propria azienda
- Manager: vede solo della propria sede
- Employee: solo se stesso

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": 1,
        "email": "user@example.com",
        "firstName": "Mario",
        "lastName": "Rossi",
        "role": "Employee",
        "companyId": 5,
        "siteId": 12,
        "isActive": true,
        "createdAt": "2025-01-15T08:00:00Z"
      }
    ],
    "totalCount": 45,
    "page": 1,
    "pageSize": 20,
    "totalPages": 3
  }
}
```

---

#### GET `/api/users/{id}`
Dettagli di un utente specifico.

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "id": 1,
    "email": "user@example.com",
    "firstName": "Mario",
    "lastName": "Rossi",
    "phoneNumber": "+39 123 456 7890",
    "role": "Employee",
    "companyId": 5,
    "companyName": "Ristorante Da Mario",
    "siteId": 12,
    "siteName": "Sede Centro",
    "isActive": true,
    "lastLoginAt": "2025-11-24T09:30:00Z",
    "createdAt": "2025-01-15T08:00:00Z"
  }
}
```

---

#### PUT `/api/users/{id}`
Aggiorna dati utente.

**Request Body**:
```json
{
  "firstName": "Mario",
  "lastName": "Rossi",
  "phoneNumber": "+39 123 456 7890",
  "siteId": 15
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "data": { /* user object */ },
  "message": "User updated successfully"
}
```

---

#### DELETE `/api/users/{id}`
Disattiva un utente (soft delete).

**Response** (200 OK):
```json
{
  "success": true,
  "message": "User deactivated successfully"
}
```

---

### 3. Companies (`/api/companies`)

#### GET `/api/companies`
Lista aziende (solo SuperAdmin vede tutte, Owner vede solo la propria).

**Response** (200 OK):
```json
{
  "success": true,
  "data": [
    {
      "id": 5,
      "name": "Ristorante Da Mario",
      "type": "Restaurant",
      "ownerId": 10,
      "ownerName": "Mario Rossi",
      "subscriptionPlan": "Premium",
      "subscriptionExpiresAt": "2026-01-15T00:00:00Z",
      "sitesCount": 3,
      "employeesCount": 45,
      "isActive": true,
      "createdAt": "2025-01-01T00:00:00Z"
    }
  ]
}
```

---

#### POST `/api/companies`
Crea nuova azienda (solo SuperAdmin).

**Request Body**:
```json
{
  "name": "Nuovo Ristorante",
  "type": "Restaurant",
  "ownerId": 15,
  "vatNumber": "IT12345678901",
  "address": "Via Roma 123",
  "city": "Milano",
  "subscriptionPlan": "Basic"
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "data": { /* company object */ },
  "message": "Company created successfully"
}
```

---

### 4. Sites (`/api/sites`)

#### GET `/api/sites`
Lista sedi.

**Query Parameters**:
- `companyId` (int, optional): Filtra per azienda

**Response** (200 OK):
```json
{
  "success": true,
  "data": [
    {
      "id": 12,
      "companyId": 5,
      "name": "Sede Centro",
      "address": "Via Dante 45, Milano",
      "managerId": 8,
      "managerName": "Luca Bianchi",
      "employeesCount": 15,
      "isActive": true
    }
  ]
}
```

---

#### POST `/api/sites`
Crea nuova sede (Owner/SuperAdmin).

**Request Body**:
```json
{
  "companyId": 5,
  "name": "Sede Periferia",
  "address": "Via Verdi 100",
  "city": "Milano",
  "postalCode": "20100",
  "phoneNumber": "+39 02 123456",
  "managerId": 8,
  "openingHours": {
    "monday": {"open": "08:00", "close": "22:00"},
    "tuesday": {"open": "08:00", "close": "22:00"},
    "wednesday": {"open": "08:00", "close": "22:00"},
    "thursday": {"open": "08:00", "close": "22:00"},
    "friday": {"open": "08:00", "close": "23:00"},
    "saturday": {"open": "10:00", "close": "23:00"},
    "sunday": {"open": "10:00", "close": "22:00"}
  }
}
```

---

### 5. Shifts (`/api/shifts`)

#### GET `/api/shifts`
Lista turni con filtri.

**Query Parameters**:
- `siteId` (int, optional): Filtra per sede
- `employeeId` (int, optional): Filtra per dipendente
- `startDate` (date, optional): Data inizio range
- `endDate` (date, optional): Data fine range
- `status` (string, optional): Filtra per stato
- `page` (int): Paginazione
- `pageSize` (int): Elementi per pagina

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "items": [
      {
        "id": 1234,
        "siteId": 12,
        "siteName": "Sede Centro",
        "employeeId": 50,
        "employeeName": "Mario Rossi",
        "role": "Cameriere",
        "startTime": "2025-11-25T08:00:00Z",
        "endTime": "2025-11-25T16:00:00Z",
        "status": "Scheduled",
        "notes": "Turno pranzo",
        "createdBy": 8,
        "createdAt": "2025-11-20T10:00:00Z"
      }
    ],
    "totalCount": 120,
    "page": 1,
    "pageSize": 20
  }
}
```

---

#### GET `/api/shifts/{id}`
Dettagli turno specifico.

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "id": 1234,
    "siteId": 12,
    "siteName": "Sede Centro",
    "employeeId": 50,
    "employeeName": "Mario Rossi",
    "employeePhone": "+39 123 456 7890",
    "role": "Cameriere",
    "startTime": "2025-11-25T08:00:00Z",
    "endTime": "2025-11-25T16:00:00Z",
    "actualStartTime": null,
    "actualEndTime": null,
    "status": "Scheduled",
    "notes": "Turno pranzo affollato",
    "createdBy": 8,
    "createdByName": "Luca Bianchi (Manager)",
    "createdAt": "2025-11-20T10:00:00Z",
    "updatedAt": "2025-11-20T10:00:00Z"
  }
}
```

---

#### POST `/api/shifts`
Crea nuovo turno (Manager/Owner).

**Request Body**:
```json
{
  "siteId": 12,
  "employeeId": 50,
  "role": "Cameriere",
  "startTime": "2025-11-25T08:00:00Z",
  "endTime": "2025-11-25T16:00:00Z",
  "notes": "Turno pranzo"
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "data": { /* shift object */ },
  "message": "Shift created successfully"
}
```

---

#### PUT `/api/shifts/{id}`
Aggiorna turno esistente.

**Request Body**:
```json
{
  "employeeId": 52,
  "startTime": "2025-11-25T09:00:00Z",
  "endTime": "2025-11-25T17:00:00Z",
  "status": "Scheduled",
  "notes": "Modificato orario"
}
```

---

#### DELETE `/api/shifts/{id}`
Cancella turno (cambia status a Cancelled).

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Shift cancelled successfully"
}
```

---

#### GET `/api/shifts/my-shifts`
Turni del dipendente loggato (Employee).

**Query Parameters**:
- `startDate`, `endDate`: Range date

**Response**: Come GET `/api/shifts` ma filtrato per utente corrente

---

#### POST `/api/shifts/{id}/clock-in`
Clock in (segna inizio turno).

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "shiftId": 1234,
    "actualStartTime": "2025-11-25T08:05:32Z"
  },
  "message": "Clocked in successfully"
}
```

---

#### POST `/api/shifts/{id}/clock-out`
Clock out (segna fine turno).

**Response** (200 OK):
```json
{
  "success": true,
  "data": {
    "shiftId": 1234,
    "actualStartTime": "2025-11-25T08:05:32Z",
    "actualEndTime": "2025-11-25T16:02:15Z",
    "hoursWorked": 7.95
  },
  "message": "Clocked out successfully"
}
```

---

### 6. Shift Requests (`/api/shift-requests`)

#### GET `/api/shift-requests`
Lista richieste (ferie, scambi, etc.).

**Query Parameters**:
- `employeeId` (int, optional): Filtra per dipendente
- `status` (string, optional): Pending, Approved, Rejected
- `type` (string, optional): Leave, SwapShift, ExtraShift

**Response** (200 OK):
```json
{
  "success": true,
  "data": [
    {
      "id": 78,
      "employeeId": 50,
      "employeeName": "Mario Rossi",
      "shiftId": null,
      "type": "Leave",
      "status": "Pending",
      "requestedDateStart": "2025-12-20",
      "requestedDateEnd": "2025-12-27",
      "reason": "Ferie natalizie",
      "createdAt": "2025-11-20T10:00:00Z"
    }
  ]
}
```

---

#### POST `/api/shift-requests`
Crea nuova richiesta (Employee).

**Request Body** (Ferie):
```json
{
  "type": "Leave",
  "requestedDateStart": "2025-12-20",
  "requestedDateEnd": "2025-12-27",
  "reason": "Ferie natalizie"
}
```

**Request Body** (Scambio turno):
```json
{
  "type": "SwapShift",
  "shiftId": 1234,
  "swapWithEmployeeId": 55,
  "reason": "Impegno personale"
}
```

**Response** (201 Created):
```json
{
  "success": true,
  "data": { /* request object */ },
  "message": "Request submitted successfully"
}
```

---

#### PUT `/api/shift-requests/{id}/approve`
Approva richiesta (Manager/Owner).

**Request Body** (optional):
```json
{
  "notes": "Approvato"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Request approved successfully"
}
```

---

#### PUT `/api/shift-requests/{id}/reject`
Rifiuta richiesta (Manager/Owner).

**Request Body**:
```json
{
  "rejectionReason": "Periodo troppo occupato"
}
```

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Request rejected"
}
```

---

### 7. Notifications (`/api/notifications`)

#### GET `/api/notifications`
Lista notifiche utente corrente.

**Query Parameters**:
- `isRead` (bool, optional): Filtra lette/non lette
- `page`, `pageSize`: Paginazione

**Response** (200 OK):
```json
{
  "success": true,
  "data": [
    {
      "id": 456,
      "type": "ShiftAssigned",
      "title": "Nuovo turno assegnato",
      "message": "Ti è stato assegnato un turno per il 25/11/2025 dalle 08:00 alle 16:00",
      "relatedEntityType": "Shift",
      "relatedEntityId": 1234,
      "isRead": false,
      "sentAt": "2025-11-20T10:00:00Z"
    }
  ]
}
```

---

#### PUT `/api/notifications/{id}/mark-read`
Segna notifica come letta.

**Response** (200 OK):
```json
{
  "success": true,
  "message": "Notification marked as read"
}
```

---

#### PUT `/api/notifications/mark-all-read`
Segna tutte le notifiche come lette.

---

## ⚠️ Gestione Errori

### Codici di Stato HTTP

- `200 OK`: Successo
- `201 Created`: Risorsa creata
- `204 No Content`: Successo senza body
- `400 Bad Request`: Dati invalidi
- `401 Unauthorized`: Non autenticato
- `403 Forbidden`: Non autorizzato
- `404 Not Found`: Risorsa non trovata
- `500 Internal Server Error`: Errore server

### Formato Errore

```json
{
  "success": false,
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Invalid input data",
    "details": {
      "Email": ["Email is required"],
      "Password": ["Password must be at least 8 characters"]
    }
  }
}
```

### Codici Errore Comuni

- `VALIDATION_ERROR`: Dati input non validi
- `UNAUTHORIZED`: Token mancante o invalido
- `FORBIDDEN`: Permessi insufficienti
- `NOT_FOUND`: Risorsa non esistente
- `CONFLICT`: Conflitto (es. email già esistente)
- `INTERNAL_ERROR`: Errore interno server

---

## 🧪 Testing API

### Swagger UI
Documentazione interattiva disponibile su:
```
https://localhost:5001/swagger
```

### Esempio cURL

```bash
# Login
curl -X POST https://localhost:5001/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"Password123!"}'

# Get shifts (autenticato)
curl -X GET https://localhost:5001/api/shifts?siteId=12 \
  -H "Authorization: Bearer <token>"
```

### Postman Collection
_(Da creare e includere nel repository)_

---

Per integrare queste API nel frontend, consulta [SETUP.md](./SETUP.md) e gli esempi nei servizi React (`Frontend/src/services/`).
