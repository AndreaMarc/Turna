-- Script per verificare le tabelle create nel database Turna

-- Mostra tutte le tabelle
SHOW TABLES;

-- Descrizione Users
DESCRIBE Users;

-- Descrizione Companies
DESCRIBE Companies;

-- Descrizione Sites
DESCRIBE Sites;

-- Descrizione Shifts
DESCRIBE Shifts;

-- Descrizione ShiftRequests
DESCRIBE ShiftRequests;

-- Descrizione Notifications
DESCRIBE Notifications;

-- Descrizione Availabilities
DESCRIBE Availabilities;

-- Descrizione AuditLogs
DESCRIBE AuditLogs;

-- Conta tabelle
SELECT COUNT(*) as TotalTables
FROM information_schema.tables
WHERE table_schema = 'myshop'
AND table_type = 'BASE TABLE';

-- Verifica indici
SELECT
    TABLE_NAME,
    INDEX_NAME,
    COLUMN_NAME,
    NON_UNIQUE
FROM information_schema.statistics
WHERE table_schema = 'myshop'
ORDER BY TABLE_NAME, INDEX_NAME, SEQ_IN_INDEX;
