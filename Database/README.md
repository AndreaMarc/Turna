# Database - Turna

Questa cartella contiene migration e seed data per il database MySQL.

## 📁 Struttura

```
Database/
├── Migrations/     # Migration EF Core (auto-generate)
├── Seeds/          # Script per dati iniziali
└── README.md       # Questo file
```

## 🗄️ Informazioni Database

**Server**: 193.70.84.182 (OVH)
**Porta**: 3306
**Database**: myshop
**User**: offertajob
**Password**: Maestrale2004!
**Charset**: utf8mb4

## 🚀 Comandi Utili

### Creare una Migration

```bash
cd Backend
dotnet ef migrations add <NomeMigration>
```

Esempio:
```bash
dotnet ef migrations add AddUsersTable
dotnet ef migrations add AddShiftsTable
```

### Applicare Migration al Database

```bash
dotnet ef database update
```

### Rollback Migration

```bash
# Torna alla migration precedente
dotnet ef database update <NomeMigrationPrecedente>

# Torna allo stato iniziale (⚠️ elimina tutto)
dotnet ef database update 0
```

### Generare Script SQL

```bash
# Script di tutte le migration
dotnet ef migrations script

# Script da una migration specifica
dotnet ef migrations script <FromMigration> <ToMigration>
```

### Rimuovere Ultima Migration (non applicata)

```bash
dotnet ef migrations remove
```

## 📋 Seeding dei Dati

I dati iniziali verranno inseriti usando l'agente `data-seeder`.

**Dati di default** che verranno creati:
- Super Admin account
- Azienda di esempio
- Sedi di esempio
- Utenti demo (Owner, Manager, Employee)
- Turni di esempio
- Disponibilità dipendenti

## 🔧 Troubleshooting

### Errore: "Build failed"
Assicurati di essere nella cartella `Backend/` quando esegui i comandi EF.

### Errore: "Unable to connect"
Verifica:
1. Connessione internet (server OVH remoto)
2. Credenziali corrette in `appsettings.json`
3. Firewall non blocca porta 3306

### Migration non applicata
```bash
# Verifica stato migration
dotnet ef migrations list

# Forza applicazione
dotnet ef database update --verbose
```

## 📚 Documentazione Completa

Per schema completo del database vedi: [docs/DATABASE.md](../docs/DATABASE.md)
