# Seed Data - Turna Database

Questo documento descrive i dati di test inseriti nel database Turna.

## 🔑 Credenziali Demo

**Password universale**: `Demo123!`

### Utenti per Ruolo

#### Super Admin
- **Email**: admin@turna.com
- **Password**: Demo123!
- **Permessi**: Accesso completo a tutte le funzionalità della piattaforma

#### Owner (Proprietari Aziende)
- Apuleio_Poletti@gmail.com
- (Altri 2 owner generati casualmente)
- **Permessi**: Gestione completa della propria azienda

#### Manager (Responsabili Sedi)
- Orio53@email.it
- (Altri 4 manager generati casualmente)
- **Permessi**: Gestione turni e dipendenti della propria sede

#### Employee (Dipendenti)
- Antigone.Serafini7@hotmail.com
- (Altri 29 dipendenti generati casualmente)
- **Permessi**: Visualizzazione turni personali, richieste ferie/scambi

## 📊 Riepilogo Dati Inseriti

| Entità | Quantità | Note |
|--------|----------|------|
| **Utenti** | 39 | 1 SuperAdmin, 3 Owners, 5 Managers, 30 Employees |
| **Aziende** | 3 | Diverse tipologie (Restaurant, Bar, Hotel, Cafe) |
| **Sedi** | 6 | 2 sedi per ogni azienda |
| **Turni** | 1412 | Turni per i prossimi 30 giorni + 7 giorni passati |
| **Richieste** | 15 | Ferie, scambi turno, turni extra |
| **Notifiche** | 44 | Vari tipi di notifiche per dipendenti |
| **Disponibilità** | 105 | Disponibilità settimanali per 15 dipendenti |

## 🏢 Aziende Generate

Le aziende sono generate con:
- Nome realistico (italiano)
- Tipologia casuale (Restaurant, Bar, Hotel, Cafe, Other)
- Indirizzo e città italiani
- Partita IVA simulata (formato IT + 11 cifre)
- Piano di abbonamento casuale (Free, Basic, Premium, Enterprise)
- Scadenza abbonamento nei prossimi 2 anni

## 📍 Sedi

Ogni azienda ha 2 sedi con:
- Nome formato da: NomeAzienda - Città
- Indirizzo completo (via, città, CAP)
- Numero di telefono italiano
- Orari di apertura (JSON):
  ```json
  {
    "monday": {"open": "08:00", "close": "22:00"},
    "tuesday": {"open": "08:00", "close": "22:00"},
    ...
    "friday": {"open": "08:00", "close": "23:00"},
    "saturday": {"open": "10:00", "close": "23:00"},
    "sunday": {"open": "10:00", "close": "22:00"}
  }
  ```
- Manager assegnato

## 📅 Turni

I turni sono generati per un periodo di 37 giorni:
- **7 giorni passati** (status: Completed, con orari effettivi)
- **30 giorni futuri** (status: Scheduled)

Per ogni giorno e sede:
- **Turno mattina**: 08:00 - 16:00 (2-4 dipendenti)
- **Turno sera**: 16:00 - 23:00 (3-5 dipendenti)

Ruoli assegnati casualmente:
- Cameriere
- Cuoco
- Barista
- Cassiere
- Aiuto cucina
- Lavapiatti

### Turni Completati
I turni passati hanno:
- `ActualStartTime`: orario reale di inizio (±10 minuti dall'orario pianificato)
- `ActualEndTime`: orario reale di fine (±15 minuti dall'orario pianificato)
- `Status`: Completed

## 📝 Richieste

### Tipi di Richieste Generate

1. **Ferie (Leave)**: 10 richieste
   - 40% Pending (in attesa di approvazione)
   - 60% Approved/Rejected
   - Date future casuali (1-7 giorni)
   - Motivo: "Ferie"

2. **Scambio Turno (SwapShift)**: 5 richieste
   - Status: Pending
   - Associati a turni schedulati
   - Con collega specificato per lo scambio
   - Motivo: "Impegno personale"

## 🔔 Notifiche

Generate per 10 dipendenti, con 3-5 notifiche ciascuno:

### Tipi di Notifiche
- ShiftAssigned: "Nuovo turno assegnato"
- ShiftChanged: "Turno modificato"
- ShiftCancelled: "Turno cancellato"
- RequestApproved: "Richiesta approvata"
- RequestRejected: "Richiesta rifiutata"
- SwapRequest: "Richiesta scambio turno"
- Reminder: "Promemoria turno"
- Announcement: "Comunicazione importante"

### Stato Notifiche
- 60% lette (IsRead = true, con ReadAt)
- 40% non lette (IsRead = false)

## ⏰ Disponibilità

15 dipendenti hanno disponibilità settimanali configurate:
- 7 record per dipendente (uno per ogni giorno della settimana)
- 80% disponibili nelle fasce 08:00 - 23:00
- 20% indisponibili (con note)
- DayOfWeek: 0 (Domenica) - 6 (Sabato)

## 🔄 Come Ripopolare il Database

Per resettare e ripopolare il database:

```bash
# 1. Elimina il database
cd Backend
dotnet ef database drop --force

# 2. Ricrea le tabelle
dotnet ef database update

# 3. Esegui il seeding
dotnet run -- --seed
```

## 📌 Note Importanti

### Sicurezza
- ⚠️ Le password sono hashate con BCrypt anche per i dati demo
- ⚠️ Non usare questi dati in produzione
- ⚠️ Tutti i dati sono chiaramente identificabili come demo

### Consistenza Dati
- ✅ Tutte le foreign key sono rispettate
- ✅ I dipendenti sono assegnati a sedi esistenti
- ✅ I turni sono creati solo per sedi con dipendenti
- ✅ I manager sono assegnati alle sedi della loro azienda
- ✅ Le richieste fanno riferimento a turni e utenti esistenti

### Idempotenza
- Il seeder controlla se ci sono già dati nel database
- Se trova utenti esistenti, si ferma per evitare duplicati
- Per forzare il re-seeding, prima elimina il database

### Localizzazione
- Tutti i dati sono generati con locale italiano (it)
- Nomi, cognomi, email, indirizzi e telefoni italiani
- Città e CAP italiani

## 🧪 Testing

Usa questi account per testare le diverse funzionalità:

### Test SuperAdmin
```
Email: admin@turna.com
Password: Demo123!
```
- Accedi alla dashboard SuperAdmin
- Visualizza tutte le aziende
- Gestisci abbonamenti
- Accedi ai log di audit

### Test Owner
```
Email: Apuleio_Poletti@gmail.com
Password: Demo123!
```
- Gestisci la tua azienda
- Visualizza report multi-sede
- Approva richieste da tutti i manager
- Gestisci dipendenti di tutte le sedi

### Test Manager
```
Email: Orio53@email.it
Password: Demo123!
```
- Crea e modifica turni per la tua sede
- Approva/rifiuta richieste dipendenti
- Visualizza presenze (clock in/out)
- Invia comunicazioni al team

### Test Employee
```
Email: Antigone.Serafini7@hotmail.com
Password: Demo123!
```
- Visualizza i tuoi turni
- Richiedi ferie
- Proponi scambio turno con colleghi
- Configura disponibilità settimanali
- Clock in/out

---

**Versione**: 1.0.0
**Data seeding**: 2025-11-24
**Generato con**: Bogus 35.6.1
