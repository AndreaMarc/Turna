# Turna Mobile - Script di Setup Automatico per Windows
# Questo script automatizza la configurazione iniziale per Capacitor

$ErrorActionPreference = "Stop"

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "   Turna Mobile - Setup Automatico" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

function Print-Success {
    param($Message)
    Write-Host "✓ $Message" -ForegroundColor Green
}

function Print-Error {
    param($Message)
    Write-Host "✗ $Message" -ForegroundColor Red
}

function Print-Warning {
    param($Message)
    Write-Host "⚠ $Message" -ForegroundColor Yellow
}

function Print-Info {
    param($Message)
    Write-Host "ℹ $Message" -ForegroundColor White
}

# 1. Verifica prerequisiti
Write-Host "📋 Verifico prerequisiti..." -ForegroundColor Cyan
Write-Host ""

# Verifica Node.js
try {
    $nodeVersion = node --version
    Print-Success "Node.js $nodeVersion trovato"

    # Verifica versione (rimuovi 'v' e converti in numero)
    $version = [int]($nodeVersion -replace 'v(\d+)\..*', '$1')
    if ($version -lt 18) {
        Print-Warning "Node.js versione $nodeVersion trovata. Raccomandato: 18+"
    }
} catch {
    Print-Error "Node.js non trovato. Installa Node.js 18+ da https://nodejs.org"
    exit 1
}

# Verifica npm
try {
    $npmVersion = npm --version
    Print-Success "npm $npmVersion trovato"
} catch {
    Print-Error "npm non trovato"
    exit 1
}

Write-Host ""

# Verifica Android SDK
$androidHome = $env:ANDROID_HOME
if ($androidHome -and (Test-Path $androidHome)) {
    Print-Success "Android SDK trovato: $androidHome"
} else {
    Print-Warning "Android SDK non trovato. Installa Android Studio e configura ANDROID_HOME"
}

Write-Host ""

# 2. Installazione dipendenze
Write-Host "📦 Installazione dipendenze..." -ForegroundColor Cyan
Write-Host ""

if (Test-Path "package-lock.json") {
    Print-Info "Trovato package-lock.json, uso npm install"
    npm install
} elseif (Test-Path "yarn.lock") {
    Print-Info "Trovato yarn.lock, uso yarn install"
    yarn install
} else {
    npm install
}

if ($LASTEXITCODE -ne 0) {
    Print-Error "Errore durante l'installazione delle dipendenze"
    Print-Info "Se vedi errori 'Class extends value undefined', prova con Node.js 20 LTS"
    exit 1
}

Print-Success "Dipendenze installate"
Write-Host ""

# 3. Verifica Capacitor
Write-Host "🔌 Verifico Capacitor..." -ForegroundColor Cyan
Write-Host ""

try {
    $capVersion = npx cap --version
    Print-Success "Capacitor $capVersion installato"
} catch {
    Print-Error "Capacitor non installato correttamente"
    exit 1
}

Write-Host ""

# 4. Configurazione ambiente
Write-Host "⚙️  Configurazione ambiente..." -ForegroundColor Cyan
Write-Host ""

if (-not (Test-Path ".env.development")) {
    Print-Warning "File .env.development non trovato, lo creo..."
    if (Test-Path ".env.example") {
        Copy-Item ".env.example" ".env.development"
        Print-Success "File .env.development creato"
    } else {
        Print-Warning "Crea manualmente .env.development"
    }
} else {
    Print-Success "File .env.development esistente"
}

if (-not (Test-Path ".env.production")) {
    Print-Warning "File .env.production non trovato"
    Print-Info "Ricorda di configurare VITE_API_URL per production"
} else {
    Print-Success "File .env.production esistente"
}

Write-Host ""

# 5. Build iniziale
Write-Host "🔨 Build iniziale..." -ForegroundColor Cyan
Write-Host ""

npm run build

if ($LASTEXITCODE -ne 0) {
    Print-Error "Build fallita"
    exit 1
}

Print-Success "Build completata"
Write-Host ""

# 6. Richiedi all'utente quali piattaforme aggiungere
Write-Host "📱 Quali piattaforme vuoi configurare?" -ForegroundColor Cyan
Write-Host ""
Write-Host "1) Solo Android"
Write-Host "2) Salta (configura dopo)"
Write-Host ""
$platformChoice = Read-Host "Scegli un'opzione (1-2)"

switch ($platformChoice) {
    "1" {
        Print-Info "Aggiungo Android..."
        npm run mobile:add:android
        if ($LASTEXITCODE -eq 0) {
            Print-Success "Android configurato"
        } else {
            Print-Error "Errore nella configurazione Android"
        }
    }
    "2" {
        Print-Info "Piattaforme non configurate. Esegui manualmente:"
        Print-Info "  npm run mobile:add:android"
    }
    default {
        Print-Error "Opzione non valida"
        exit 1
    }
}

Write-Host ""

# 7. Trova IP locale per testing
Write-Host "🌐 Trova il tuo IP locale per testing su dispositivo fisico:" -ForegroundColor Cyan
Write-Host ""
$ipAddresses = Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notmatch "127.0.0.1" -and $_.PrefixOrigin -ne "WellKnown" }
foreach ($ip in $ipAddresses) {
    Print-Info "IP locale: $($ip.IPAddress)"
}
Write-Host ""
Print-Info "Usa questo IP nel file .env per VITE_API_URL quando testi su dispositivo fisico"
Write-Host ""

# 8. Riepilogo
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "   ✅ Setup Completato!" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""
Print-Info "Prossimi passi:"
Write-Host ""
Write-Host "1. Configura l'URL del backend:"
Write-Host "   - Modifica .env.development e .env.production"
Write-Host "   - Usa un IP locale per testing su dispositivo fisico"
Write-Host ""
Write-Host "2. Build e test:"
Write-Host "   npm run mobile:build:android  # Build + apri Android Studio"
Write-Host ""
Write-Host "3. Per iOS (richiede macOS):"
Write-Host "   npm run mobile:add:ios"
Write-Host "   npm run mobile:build:ios"
Write-Host ""
Write-Host "4. Consulta la documentazione:"
Write-Host "   README-MOBILE.md"
Write-Host ""
Print-Success "Buon sviluppo con Turna Mobile!"
Write-Host ""
