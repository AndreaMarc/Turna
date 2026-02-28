# TODO: IMPLEMENTAZIONE SISTEMA MULTI-SEDE

## 📋 ANALISI COMPLETATA - PRONTO PER IMPLEMENTAZIONE

### ✅ STATO ATTUALE (GIÀ IMPLEMENTATO - 70% FATTO!)

**Backend:**
- ✅ Modello `Site.cs` esiste con tutti i campi (CompanyId, Name, Address, City, ManagerId, ecc.)
- ✅ Relazioni database configurate: Company -> Sites, Site -> Users, Site -> Shifts
- ✅ `User.SiteId` e `Shift.SiteId` già presenti
- ✅ UserService già filtra per SiteId quando utente è Manager (righe 40-46)
- ✅ ShiftService già filtra turni per SiteId quando utente è Manager (righe 44-50)
- ✅ DbContext configurato con DbSet<Site>

**Frontend:**
- ✅ User interface ha `siteId` e `siteName`
- ✅ Shift interface ha `siteId` e `siteName`
- ✅ Dashboard mostra `siteName` dell'utente (riga 129)
- ✅ Users.tsx mostra colonna "Sede" (righe 300, 315)
- ✅ Form utenti ha campo siteId (righe 33, 119, 149)

### ❌ COSA MANCA (DA IMPLEMENTARE)

**Backend:**
- ❌ SitesController (CRUD endpoints /api/sites)
- ❌ SiteService (business logic gestione sedi)
- ❌ DTOs: SiteDto, CreateSiteDto, UpdateSiteDto, SiteFilterDto
- ❌ DashboardService per statistiche per sede
- ❌ Validazioni: SiteId obbligatorio per Manager/Employee

**Frontend:**
- ❌ Site types interface
- ❌ SiteService (chiamate API)
- ❌ Pagina Sites.tsx (CRUD sedi per Owner/SuperAdmin)
- ❌ Dropdown selezione sede nei form User/Shift
- ❌ Filtro per sede in Users/Shifts
- ❌ Dashboard multi-sede per Owner

---

## 🚀 PIANO DI IMPLEMENTAZIONE

### **FASE 1: Backend - CRUD Sedi** (Priorità ALTA - ~4-6 ore)

#### Step 1.1: Creare DTOs Site
**File:** `Backend/DTOs/Sites/SiteDto.cs`

```csharp
public class SiteDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; }
    public string Name { get; set; }
    public string Address { get; set; }
    public string City { get; set; }
    public string? PostalCode { get; set; }
    public string? PhoneNumber { get; set; }
    public int? ManagerId { get; set; }
    public string? ManagerName { get; set; }
    public string? OpeningHours { get; set; }
    public bool IsActive { get; set; }
    public int EmployeeCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateSiteDto
{
    [Required] public int CompanyId { get; set; }
    [Required][MaxLength(255)] public string Name { get; set; }
    [Required][MaxLength(500)] public string Address { get; set; }
    [Required][MaxLength(100)] public string City { get; set; }
    [MaxLength(20)] public string? PostalCode { get; set; }
    [Phone] public string? PhoneNumber { get; set; }
    public int? ManagerId { get; set; }
    public string? OpeningHours { get; set; }
}

public class UpdateSiteDto
{
    [MaxLength(255)] public string? Name { get; set; }
    [MaxLength(500)] public string? Address { get; set; }
    [MaxLength(100)] public string? City { get; set; }
    [MaxLength(20)] public string? PostalCode { get; set; }
    [Phone] public string? PhoneNumber { get; set; }
    public int? ManagerId { get; set; }
    public string? OpeningHours { get; set; }
    public bool? IsActive { get; set; }
}

public class SiteFilterDto
{
    public int? CompanyId { get; set; }
    public bool? IsActive { get; set; }
    public string? Search { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
```

#### Step 1.2: Creare SiteService
**File:** `Backend/Services/SiteService.cs`

**Metodi da implementare:**
- `GetSitesAsync(SiteFilterDto filter)` - Lista con filtri e paginazione
- `GetSiteByIdAsync(int id)` - Dettagli sede singola
- `CreateSiteAsync(CreateSiteDto dto)` - Crea nuova sede
- `UpdateSiteAsync(int id, UpdateSiteDto dto)` - Aggiorna sede
- `DeactivateSiteAsync(int id)` - Soft delete

**Validazioni critiche:**
- Owner può creare sedi SOLO per la sua CompanyId
- Manager può vedere SOLO la sua sede
- Quando si assegna Manager, verificare che appartenga alla Company
- NON permettere eliminazione se ci sono turni attivi o dipendenti assegnati

#### Step 1.3: Creare SitesController
**File:** `Backend/Controllers/SitesController.cs`

**Endpoints:**
- `GET /api/sites` - Lista sedi (filtri: companyId, isActive, search)
- `GET /api/sites/{id}` - Dettagli sede
- `POST /api/sites` - Crea sede (Owner/SuperAdmin)
- `PUT /api/sites/{id}` - Aggiorna sede
- `DELETE /api/sites/{id}` - Disattiva sede

**Autorizzazione:**
- GET: Owner (sue sedi), Manager (sua sede), SuperAdmin (tutto)
- POST/PUT/DELETE: Owner (sue sedi), SuperAdmin (tutto)

#### Step 1.4: Aggiungere validazioni
**File da modificare:** `Backend/Services/UserService.cs`
- Metodo `CreateUserAsync`: Validare che se role=Manager/Employee, SiteId sia OBBLIGATORIO
- Metodo `UpdateUserAsync`: Validare che SiteId.CompanyId == User.CompanyId

**File da modificare:** `Backend/Services/ShiftService.cs`
- Metodo `CreateShiftAsync`: Validare che se Manager crea turno, SiteId == Manager.SiteId

**File da modificare:** `Backend/Program.cs`
- Registrare SiteService: `builder.Services.AddScoped<SiteService>();`

---

### **FASE 2: Frontend - Gestione Sedi** (Priorità ALTA - ~8-10 ore)

#### Step 2.1: Creare Types
**File:** `Frontend/src/types/site.types.ts`

```typescript
export interface Site {
  id: number;
  companyId: number;
  companyName: string;
  name: string;
  address: string;
  city: string;
  postalCode?: string;
  phoneNumber?: string;
  managerId?: number;
  managerName?: string;
  openingHours?: string;
  isActive: boolean;
  employeeCount: number;
  createdAt: string;
}

export interface CreateSiteRequest {
  companyId: number;
  name: string;
  address: string;
  city: string;
  postalCode?: string;
  phoneNumber?: string;
  managerId?: number;
  openingHours?: string;
}

export interface UpdateSiteRequest {
  name?: string;
  address?: string;
  city?: string;
  postalCode?: string;
  phoneNumber?: string;
  managerId?: number;
  openingHours?: string;
  isActive?: boolean;
}

export interface SiteFilter {
  companyId?: number;
  isActive?: boolean;
  search?: string;
  page?: number;
  pageSize?: number;
}
```

**File da modificare:** `Frontend/src/types/index.ts`
- Aggiungere: `export * from './site.types';`

#### Step 2.2: Creare SiteService
**File:** `Frontend/src/services/site.service.ts`

```typescript
import { apiClient } from './api.client';
import { Site, CreateSiteRequest, UpdateSiteRequest, SiteFilter } from '../types';

export const siteService = {
  getSites: async (filter: SiteFilter = {}) => {
    const params = new URLSearchParams();
    if (filter.companyId) params.append('companyId', filter.companyId.toString());
    if (filter.isActive !== undefined) params.append('isActive', filter.isActive.toString());
    if (filter.search) params.append('search', filter.search);
    if (filter.page) params.append('page', filter.page.toString());
    if (filter.pageSize) params.append('pageSize', filter.pageSize.toString());

    const response = await apiClient.get(`/sites?${params.toString()}`);
    return response.data;
  },

  getSiteById: async (id: number) => {
    const response = await apiClient.get(`/sites/${id}`);
    return response.data;
  },

  createSite: async (data: CreateSiteRequest) => {
    const response = await apiClient.post('/sites', data);
    return response.data;
  },

  updateSite: async (id: number, data: UpdateSiteRequest) => {
    const response = await apiClient.put(`/sites/${id}`, data);
    return response.data;
  },

  deactivateSite: async (id: number) => {
    const response = await apiClient.delete(`/sites/${id}`);
    return response.data;
  },
};
```

**File da modificare:** `Frontend/src/services/index.ts`
- Aggiungere: `export * from './site.service';`

#### Step 2.3: Creare Pagina Sites
**File:** `Frontend/src/pages/Sites/Sites.tsx`

**Componenti:**
- Header con titolo "🏢 Gestione Sedi" + bottone "➕ Nuova Sede"
- Filtri: search box, dropdown stato (Tutte/Attive/Disattivate)
- Tabella sedi con colonne:
  - Nome Sede
  - Indirizzo (via, città, CAP)
  - Telefono
  - Manager
  - N. Dipendenti
  - Stato (badge Active/Inactive)
  - Azioni (Modifica, Disattiva)
- Modal form per Crea/Modifica sede
- Paginazione

**Visibilità:** Solo Owner e SuperAdmin

**File:** `Frontend/src/pages/Sites/Sites.module.css`
- Riutilizzare lo stesso design system dark theme delle altre pagine

#### Step 2.4: Dropdown selezione Sede nei Form

**File da modificare:** `Frontend/src/pages/Users/Users.tsx`

Nel modal form utente:
1. Caricare lista sedi: `const [sites, setSites] = useState<Site[]>([]);`
2. useEffect per caricare sedi quando si apre modal
3. Aggiungere campo select:
```tsx
<div className={styles.formGroup}>
  <label htmlFor="siteId">Sede *</label>
  <select
    id="siteId"
    value={formData.siteId || ''}
    onChange={(e) => setFormData({...formData, siteId: parseInt(e.target.value)})}
    className={styles.select}
    required={formData.role >= 2} // Obbligatorio per Manager/Employee
  >
    <option value="">-- Seleziona Sede --</option>
    {sites.map(site => (
      <option key={site.id} value={site.id}>
        {site.name} - {site.city}
      </option>
    ))}
  </select>
</div>
```

**File da creare:** `Frontend/src/pages/Shifts/ShiftForm.tsx` (se non esiste)
- Form per creare turno con dropdown sede
- Se Manager, pre-selezionare la sua sede (disabled)

#### Step 2.5: Filtri per Sede

**File da modificare:** `Frontend/src/pages/Users/Users.tsx`

Aggiungere nel div `.filters`:
```tsx
<div className={styles.filterGroup}>
  <label htmlFor="site">Sede:</label>
  <select
    id="site"
    value={siteFilter}
    onChange={(e) => handleSiteFilterChange(e.target.value)}
    className={styles.select}
  >
    <option value="">Tutte le sedi</option>
    {sites.map(site => (
      <option key={site.id} value={site.id}>{site.name}</option>
    ))}
  </select>
</div>
```

**File da modificare:** `Frontend/src/pages/Shifts/Shifts.tsx`
- Stesso filtro dropdown per sede

#### Step 2.6: Aggiungere Route e Menu

**File da modificare:** `Frontend/src/App.tsx`
```tsx
import { Sites } from './pages/Sites/Sites';

// Aggiungere route
<Route path="/sites" element={
  <PrivateRoute>
    <Layout><Sites /></Layout>
  </PrivateRoute>
} />
```

**File da modificare:** `Frontend/src/components/Layout/Layout.tsx`

Nel menu navbar, aggiungere link "Sedi" (solo per Owner/SuperAdmin):
```tsx
{user && user.role <= 1 && (
  <Link to="/sites" className={styles.navLink}>
    🏢 Sedi
  </Link>
)}
```

---

### **FASE 3: Dashboard Multi-Sede** (Priorità MEDIA - ~4-6 ore)

#### Step 3.1: Backend - Statistiche per Sede

**File:** `Backend/Services/DashboardService.cs`

**Metodi:**
- `GetCompanyDashboardAsync(int companyId)` - Panoramica tutte le sedi dell'Owner
- `GetSiteDashboardAsync(int siteId)` - Statistiche singola sede per Manager

**Statistiche da calcolare:**
- Turni oggi per sede
- Ore lavorate mese corrente per sede
- Dipendenti attivi per sede
- Richieste pendenti per sede

**File:** `Backend/Controllers/DashboardController.cs`

**Endpoints:**
- `GET /api/dashboard/company/{companyId}` - Solo Owner
- `GET /api/dashboard/site/{siteId}` - Manager/Owner

#### Step 3.2: Frontend - Dashboard Owner

**File da modificare:** `Frontend/src/pages/Dashboard/Dashboard.tsx`

**Per Owner:**
- Mostrare grid di card, una per ogni sede
- Ogni card mostra: nome sede, turni oggi, dipendenti, richieste pendenti
- Bottone "Gestisci Sedi" che porta a /sites
- Statistiche aggregate totali

**Per Manager:**
- Dashboard già funziona (mostra solo sua sede)

---

### **FASE 4: Testing & Validazioni** (Priorità BASSA - ~4-6 ore)

#### Step 4.1: Validazioni Avanzate

**Backend:**
- NON permettere cambio CompanyId di una Site se ha dipendenti assegnati
- NON permettere disattivazione Site con turni futuri attivi
- Logging audit per modifiche sedi (chi, quando, cosa)

**Frontend:**
- Validazione client-side form sedi
- Messaggi errore user-friendly
- Conferma "Sei sicuro?" prima di disattivare sede

#### Step 4.2: Migration Dati Esistenti

Se ci sono già dati nel database senza SiteId:

**Script SQL:** `Backend/Scripts/MigrateSiteData.sql`

```sql
-- 1. Creare sede "Sede Principale" per ogni Company senza sedi
INSERT INTO Sites (CompanyId, Name, Address, City, IsActive, CreatedAt, UpdatedAt)
SELECT
    c.Id,
    'Sede Principale',
    COALESCE(c.Address, 'Via da definire'),
    COALESCE(c.City, 'Città da definire'),
    1,
    GETDATE(),
    GETDATE()
FROM Companies c
WHERE c.Id NOT IN (SELECT DISTINCT CompanyId FROM Sites WHERE CompanyId IS NOT NULL);

-- 2. Assegnare utenti senza SiteId alla sede default della loro company
UPDATE Users
SET SiteId = (
    SELECT MIN(Id)
    FROM Sites
    WHERE CompanyId = Users.CompanyId
)
WHERE SiteId IS NULL
  AND CompanyId IS NOT NULL
  AND Role >= 2; -- Solo Manager/Employee

-- 3. Assegnare turni senza SiteId alla sede dell'employee
UPDATE Shifts
SET SiteId = (
    SELECT u.SiteId
    FROM Users u
    WHERE u.Id = Shifts.EmployeeId
)
WHERE SiteId IS NULL
  AND EmployeeId IS NOT NULL;

-- 4. Verificare che non ci siano più record senza SiteId (dove obbligatorio)
SELECT 'Users senza SiteId' as Issue, COUNT(*) as Count
FROM Users
WHERE SiteId IS NULL AND Role >= 2
UNION ALL
SELECT 'Shifts senza SiteId', COUNT(*)
FROM Shifts
WHERE SiteId IS NULL;
```

#### Step 4.3: Testing End-to-End

**Test da eseguire:**
1. Owner crea nuova sede
2. Owner assegna Manager alla sede
3. Manager vede solo utenti/turni della sua sede
4. Employee assegnato a sede vede solo i suoi turni di quella sede
5. Filtri per sede funzionano in Users/Shifts
6. Dashboard Owner mostra tutte le sedi
7. Non si può disattivare sede con turni attivi
8. Validazione SiteId obbligatorio per Manager/Employee

---

## 📁 FILE DA CREARE/MODIFICARE - RIEPILOGO

### Backend - NUOVI (5 file)
```
Backend/
├── DTOs/Sites/SiteDto.cs                    [NUOVO]
├── Services/SiteService.cs                  [NUOVO]
├── Controllers/SitesController.cs           [NUOVO]
├── Services/DashboardService.cs             [NUOVO - Fase 3]
└── Controllers/DashboardController.cs       [NUOVO - Fase 3]
```

### Backend - MODIFICARE (3 file)
```
Backend/
├── Services/UserService.cs                  [MODIFICARE - validazioni SiteId]
├── Services/ShiftService.cs                 [MODIFICARE - validazioni SiteId]
└── Program.cs                               [MODIFICARE - registrare SiteService]
```

### Frontend - NUOVI (4 file)
```
Frontend/src/
├── types/site.types.ts                      [NUOVO]
├── services/site.service.ts                 [NUOVO]
├── pages/Sites/Sites.tsx                    [NUOVO]
└── pages/Sites/Sites.module.css             [NUOVO]
```

### Frontend - MODIFICARE (7 file)
```
Frontend/src/
├── types/index.ts                           [MODIFICARE - export Site]
├── services/index.ts                        [MODIFICARE - export siteService]
├── pages/Dashboard/Dashboard.tsx            [MODIFICARE - dashboard Owner multi-sede]
├── pages/Users/Users.tsx                    [MODIFICARE - dropdown + filtro sede]
├── pages/Shifts/Shifts.tsx                  [MODIFICARE - form + filtro sede]
├── App.tsx                                  [MODIFICARE - route /sites]
└── components/Layout/Layout.tsx             [MODIFICARE - link menu Sedi]
```

---

## ⏱️ STIMA TEMPI

| Fase | Descrizione | Tempo Stimato |
|------|-------------|---------------|
| 1 | Backend CRUD Sedi | 4-6 ore |
| 2 | Frontend Gestione Sedi | 8-10 ore |
| 3 | Dashboard Multi-Sede | 4-6 ore |
| 4 | Testing & Validazioni | 4-6 ore |
| **TOTALE** | | **20-28 ore** |

---

## 🎯 PRIORITÀ IMPLEMENTAZIONE

### Must Have (per vendere a catene)
- ✅ CRUD sedi (Owner può creare/modificare sedi)
- ✅ Assegnazione dipendenti a sede
- ✅ Turni per sede
- ✅ Manager vede solo sua sede
- ✅ Owner vede tutte le sue sedi
- ✅ Filtri per sede

### Should Have
- Dashboard multi-sede con statistiche
- Gestione orari apertura sede
- Export/report per sede

### Nice to Have
- Switcher sede dinamico per Owner
- Analisi comparative tra sedi
- Geolocalizzazione sedi su mappa

---

## 📝 NOTE IMPORTANTI

1. **Il backend è GIÀ PRONTO al 70%!** Le tabelle e relazioni esistono già
2. **Non serve migration database** - le tabelle Sites esistono
3. **Backwards compatible** - utenti esistenti vanno assegnati a sede default
4. **Implementazione graduale** - si può fare un pezzo alla volta
5. **Testing importante** - verificare permessi Manager/Owner

---

## 🚀 PROSSIMI PASSI PER LA PROSSIMA SESSIONE

1. Iniziare da **FASE 1.1** - Creare DTOs Site
2. Procedere in ordine sequenziale
3. Testare ogni fase prima di passare alla successiva
4. Usare il design system dark theme già implementato per i nuovi componenti

---

**Data analisi:** 2025-01-26
**Stato:** ✅ Analisi completata - Pronto per implementazione
