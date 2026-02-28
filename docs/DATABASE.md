# Schema Database - Turna

Documentazione completa dello schema database MySQL per il sistema Turna.

## 🗄️ Informazioni Connessione

**Server**: 193.70.84.182
**Porta**: 3306
**Database**: myshop
**User**: offertajob
**Charset**: utf8mb4

## 📊 Diagramma ER (Entity-Relationship)

```mermaid
erDiagram
    Users ||--o{ Companies : owns
    Companies ||--o{ Sites : has
    Sites ||--o{ Shifts : has
    Users ||--o{ Shifts : "assigned to"
    Users ||--o{ ShiftRequests : creates
    Shifts ||--o{ ShiftRequests : "relates to"
    Users ||--o{ Notifications : receives
    Companies ||--o{ Subscriptions : has

    Users {
        int Id PK
        string Email UK
        string PasswordHash
        enum Role
        int CompanyId FK
        int SiteId FK
        string FirstName
        string LastName
        bool IsActive
        datetime CreatedAt
        datetime UpdatedAt
    }

    Companies {
        int Id PK
        string Name
        enum Type
        int OwnerId FK
        string SubscriptionPlan
        datetime CreatedAt
        datetime UpdatedAt
    }

    Sites {
        int Id PK
        int CompanyId FK
        string Name
        string Address
        int ManagerId FK
        datetime CreatedAt
        datetime UpdatedAt
    }

    Shifts {
        int Id PK
        int SiteId FK
        int EmployeeId FK
        string Role
        datetime StartTime
        datetime EndTime
        enum Status
        string Notes
        int CreatedBy FK
        datetime CreatedAt
        datetime UpdatedAt
    }
```

## 📋 Tabelle Dettagliate

### 1. Users (Utenti)

Gestisce tutti gli utenti del sistema con i loro ruoli.

```sql
CREATE TABLE Users (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Email VARCHAR(255) NOT NULL UNIQUE,
    PasswordHash VARCHAR(255) NOT NULL,
    Role ENUM('SuperAdmin', 'Owner', 'Manager', 'Employee') NOT NULL,
    CompanyId INT NULL,
    SiteId INT NULL,
    FirstName VARCHAR(100) NOT NULL,
    LastName VARCHAR(100) NOT NULL,
    PhoneNumber VARCHAR(20) NULL,
    IsActive BOOLEAN DEFAULT TRUE,
    LastLoginAt DATETIME NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

    FOREIGN KEY (CompanyId) REFERENCES Companies(Id) ON DELETE SET NULL,
    FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE SET NULL,

    INDEX idx_email (Email),
    INDEX idx_company_role (CompanyId, Role),
    INDEX idx_site (SiteId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Campi**:
- `Id`: Identificativo univoco
- `Email`: Email univoca (usata per login)
- `PasswordHash`: Password hashata con BCrypt
- `Role`: Ruolo utente (SuperAdmin, Owner, Manager, Employee)
- `CompanyId`: Azienda di appartenenza (NULL per SuperAdmin)
- `SiteId`: Sede di assegnazione (NULL per Owner e SuperAdmin)
- `IsActive`: Flag per disabilitare utente senza eliminarlo
- `LastLoginAt`: Ultimo accesso per audit

---

### 2. Companies (Aziende)

Rappresenta le aziende registrate sulla piattaforma.

```sql
CREATE TABLE Companies (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    Name VARCHAR(255) NOT NULL,
    Type ENUM('Restaurant', 'Bar', 'Hotel', 'Cafe', 'Other') NOT NULL,
    OwnerId INT NOT NULL,
    VatNumber VARCHAR(50) NULL,
    Address VARCHAR(500) NULL,
    City VARCHAR(100) NULL,
    Country VARCHAR(100) DEFAULT 'Italy',
    SubscriptionPlan ENUM('Free', 'Basic', 'Premium', 'Enterprise') DEFAULT 'Free',
    SubscriptionExpiresAt DATETIME NULL,
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

    FOREIGN KEY (OwnerId) REFERENCES Users(Id) ON DELETE RESTRICT,

    INDEX idx_owner (OwnerId),
    INDEX idx_subscription (SubscriptionPlan, SubscriptionExpiresAt)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Campi**:
- `Type`: Tipologia azienda (Ristorante, Bar, Hotel, etc.)
- `OwnerId`: Proprietario/titolare dell'azienda
- `SubscriptionPlan`: Piano abbonamento attivo
- `SubscriptionExpiresAt`: Scadenza abbonamento
- `IsActive`: Flag per sospendere azienda

---

### 3. Sites (Sedi)

Sedi/punti vendita di un'azienda.

```sql
CREATE TABLE Sites (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    CompanyId INT NOT NULL,
    Name VARCHAR(255) NOT NULL,
    Address VARCHAR(500) NOT NULL,
    City VARCHAR(100) NOT NULL,
    PostalCode VARCHAR(20) NULL,
    PhoneNumber VARCHAR(20) NULL,
    ManagerId INT NULL,
    OpeningHours JSON NULL,
    IsActive BOOLEAN DEFAULT TRUE,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

    FOREIGN KEY (CompanyId) REFERENCES Companies(Id) ON DELETE CASCADE,
    FOREIGN KEY (ManagerId) REFERENCES Users(Id) ON DELETE SET NULL,

    INDEX idx_company (CompanyId),
    INDEX idx_manager (ManagerId)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Campi**:
- `CompanyId`: Azienda di appartenenza
- `ManagerId`: Manager/responsabile della sede
- `OpeningHours`: Orari di apertura in formato JSON
  ```json
  {
    "monday": {"open": "08:00", "close": "22:00"},
    "tuesday": {"open": "08:00", "close": "22:00"},
    ...
  }
  ```

---

### 4. Shifts (Turni)

Turni di lavoro assegnati ai dipendenti.

```sql
CREATE TABLE Shifts (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    SiteId INT NOT NULL,
    EmployeeId INT NULL,
    Role VARCHAR(100) NOT NULL,
    StartTime DATETIME NOT NULL,
    EndTime DATETIME NOT NULL,
    Status ENUM('Scheduled', 'InProgress', 'Completed', 'Cancelled', 'NoShow') DEFAULT 'Scheduled',
    Notes TEXT NULL,
    ActualStartTime DATETIME NULL,
    ActualEndTime DATETIME NULL,
    CreatedBy INT NOT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

    FOREIGN KEY (SiteId) REFERENCES Sites(Id) ON DELETE CASCADE,
    FOREIGN KEY (EmployeeId) REFERENCES Users(Id) ON DELETE SET NULL,
    FOREIGN KEY (CreatedBy) REFERENCES Users(Id) ON DELETE RESTRICT,

    INDEX idx_site_date (SiteId, StartTime),
    INDEX idx_employee_date (EmployeeId, StartTime),
    INDEX idx_status (Status),
    INDEX idx_date_range (StartTime, EndTime)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Campi**:
- `Role`: Ruolo/mansione (Cameriere, Cuoco, Barista, Cassiere, etc.)
- `Status`: Stato del turno
  - `Scheduled`: Pianificato
  - `InProgress`: In corso
  - `Completed`: Completato
  - `Cancelled`: Cancellato
  - `NoShow`: Dipendente non si è presentato
- `ActualStartTime/ActualEndTime`: Orari reali di presenza (clock in/out)
- `CreatedBy`: Chi ha creato il turno (Manager/Owner)

---

### 5. ShiftRequests (Richieste Turno)

Richieste di ferie, cambio turno, turni extra.

```sql
CREATE TABLE ShiftRequests (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    EmployeeId INT NOT NULL,
    ShiftId INT NULL,
    Type ENUM('Leave', 'SwapShift', 'ExtraShift', 'Absence') NOT NULL,
    Status ENUM('Pending', 'Approved', 'Rejected', 'Cancelled') DEFAULT 'Pending',
    RequestedDateStart DATE NOT NULL,
    RequestedDateEnd DATE NULL,
    Reason TEXT NULL,
    SwapWithEmployeeId INT NULL,
    ApprovedBy INT NULL,
    ApprovedAt DATETIME NULL,
    RejectionReason TEXT NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

    FOREIGN KEY (EmployeeId) REFERENCES Users(Id) ON DELETE CASCADE,
    FOREIGN KEY (ShiftId) REFERENCES Shifts(Id) ON DELETE SET NULL,
    FOREIGN KEY (SwapWithEmployeeId) REFERENCES Users(Id) ON DELETE SET NULL,
    FOREIGN KEY (ApprovedBy) REFERENCES Users(Id) ON DELETE SET NULL,

    INDEX idx_employee_status (EmployeeId, Status),
    INDEX idx_type_status (Type, Status),
    INDEX idx_dates (RequestedDateStart, RequestedDateEnd)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Campi**:
- `Type`: Tipo richiesta
  - `Leave`: Ferie/permessi
  - `SwapShift`: Scambio turno con collega
  - `ExtraShift`: Richiesta turno extra
  - `Absence`: Segnalazione assenza
- `SwapWithEmployeeId`: Collega con cui scambiare (per SwapShift)
- `ApprovedBy`: Manager/Owner che ha approvato

---

### 6. Notifications (Notifiche)

Sistema di notifiche per utenti.

```sql
CREATE TABLE Notifications (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    UserId INT NOT NULL,
    Type ENUM('ShiftAssigned', 'ShiftChanged', 'RequestApproved', 'RequestRejected', 'SwapRequest', 'Reminder', 'Announcement') NOT NULL,
    Title VARCHAR(255) NOT NULL,
    Message TEXT NOT NULL,
    RelatedEntityType VARCHAR(50) NULL,
    RelatedEntityId INT NULL,
    IsRead BOOLEAN DEFAULT FALSE,
    ReadAt DATETIME NULL,
    SentAt DATETIME DEFAULT CURRENT_TIMESTAMP,

    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE CASCADE,

    INDEX idx_user_read (UserId, IsRead),
    INDEX idx_sent (SentAt)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Campi**:
- `Type`: Tipo notifica (assegnazione turno, approvazione, reminder, etc.)
- `RelatedEntityType/Id`: Entità correlata (es. "Shift" + shiftId)
- `IsRead`: Indica se notifica è stata letta

---

### 7. Availabilities (Disponibilità Dipendenti)

Disponibilità settimanali dichiarate dai dipendenti.

```sql
CREATE TABLE Availabilities (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    EmployeeId INT NOT NULL,
    DayOfWeek TINYINT NOT NULL,
    StartTime TIME NOT NULL,
    EndTime TIME NOT NULL,
    IsAvailable BOOLEAN DEFAULT TRUE,
    Notes VARCHAR(255) NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt DATETIME DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,

    FOREIGN KEY (EmployeeId) REFERENCES Users(Id) ON DELETE CASCADE,

    INDEX idx_employee_day (EmployeeId, DayOfWeek),

    CONSTRAINT check_day_of_week CHECK (DayOfWeek BETWEEN 0 AND 6)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Campi**:
- `DayOfWeek`: Giorno settimana (0=Domenica, 1=Lunedì, ..., 6=Sabato)
- `IsAvailable`: TRUE se disponibile, FALSE se indisponibile

---

### 8. AuditLogs (Log di Audit)

Tracciamento azioni importanti per sicurezza e compliance.

```sql
CREATE TABLE AuditLogs (
    Id BIGINT AUTO_INCREMENT PRIMARY KEY,
    UserId INT NULL,
    Action VARCHAR(100) NOT NULL,
    EntityType VARCHAR(50) NOT NULL,
    EntityId INT NOT NULL,
    OldValues JSON NULL,
    NewValues JSON NULL,
    IpAddress VARCHAR(45) NULL,
    UserAgent VARCHAR(500) NULL,
    CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,

    FOREIGN KEY (UserId) REFERENCES Users(Id) ON DELETE SET NULL,

    INDEX idx_user_action (UserId, Action),
    INDEX idx_entity (EntityType, EntityId),
    INDEX idx_created (CreatedAt)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
```

**Esempio di log**:
```json
{
  "action": "ShiftUpdated",
  "entityType": "Shift",
  "entityId": 123,
  "oldValues": {"status": "Scheduled", "employeeId": 5},
  "newValues": {"status": "Cancelled", "employeeId": null}
}
```

---

## 🔑 Relazioni Principali

### One-to-Many
- `Companies` → `Sites`: Un'azienda ha molte sedi
- `Sites` → `Shifts`: Una sede ha molti turni
- `Users` → `Shifts`: Un dipendente ha molti turni assegnati
- `Users` → `ShiftRequests`: Un dipendente può fare molte richieste

### Many-to-One
- `Users` → `Companies`: Molti utenti appartengono a un'azienda
- `Users` → `Sites`: Molti utenti sono assegnati a una sede

## 📈 Indici e Performance

### Indici Critici
1. **Users.Email**: Ricerca veloce durante login (UNIQUE)
2. **Shifts (SiteId, StartTime)**: Query turni per sede e data
3. **Shifts (EmployeeId, StartTime)**: Query turni personali
4. **ShiftRequests (EmployeeId, Status)**: Richieste pendenti per dipendente

### Query Frequenti Ottimizzate
```sql
-- Turni di un dipendente in un range di date
SELECT * FROM Shifts
WHERE EmployeeId = ? AND StartTime BETWEEN ? AND ?
ORDER BY StartTime;
-- ✅ Usa indice idx_employee_date

-- Turni di una sede per una data specifica
SELECT * FROM Shifts
WHERE SiteId = ? AND DATE(StartTime) = ?
ORDER BY StartTime;
-- ✅ Usa indice idx_site_date

-- Richieste pendenti per un manager
SELECT sr.* FROM ShiftRequests sr
JOIN Shifts s ON sr.ShiftId = s.Id
WHERE s.SiteId = ? AND sr.Status = 'Pending';
-- ✅ Usa indici su entrambe le tabelle
```

## 🔒 Sicurezza e Constraints

### Soft Delete
Per sicurezza, alcune entità usano **soft delete** invece di eliminazione fisica:
- `Users.IsActive`: Disattiva utente senza perdere storico
- `Companies.IsActive`: Sospendi azienda senza eliminare dati
- `Sites.IsActive`: Chiudi sede temporaneamente

### Foreign Key Constraints
- `ON DELETE CASCADE`: Elimina record dipendenti (es. Shifts quando si elimina Site)
- `ON DELETE SET NULL`: Mantiene record ma rimuove riferimento (es. EmployeeId in Shifts)
- `ON DELETE RESTRICT`: Impedisce eliminazione se ci sono riferimenti (es. Company se ha Sites)

## 🚀 Migration Strategy

### Naming Convention
```
YYYYMMDDHHMMSS_DescriptionOfChange.cs
```

Esempi:
- `20251124100000_InitialCreate.cs`
- `20251125120000_AddShiftRequestsTable.cs`
- `20251126150000_AddAvailabilitiesTable.cs`

### Comandi EF Core
```bash
# Crea nuova migration
dotnet ef migrations add MigrationName

# Applica migration al database
dotnet ef database update

# Rollback all'ultima migration
dotnet ef database update PreviousMigrationName

# Genera script SQL
dotnet ef migrations script
```

## 📊 Stime di Crescita Dati

Per un'azienda media (50 dipendenti, 3 sedi):

| Tabella | Record/anno | Dimensione stimata |
|---------|-------------|--------------------|
| Users | ~60 | ~100 KB |
| Shifts | ~73,000 | ~30 MB |
| ShiftRequests | ~1,200 | ~500 KB |
| Notifications | ~50,000 | ~20 MB |
| AuditLogs | ~100,000 | ~50 MB |

**Totale**: ~100 MB/anno per azienda media

### Retention Policy (Futura)
- **Shifts**: Mantieni 2 anni, poi archivia
- **Notifications**: Mantieni 6 mesi, poi elimina
- **AuditLogs**: Mantieni 5 anni per compliance

---

Per informazioni su backup e manutenzione database, consulta [devops-agent](../agents/deployment/devops-agent.md).
