#!/bin/bash

# Turna Mobile - Script di Setup Automatico
# Questo script automatizza la configurazione iniziale per Capacitor

set -e  # Exit on error

echo "============================================"
echo "   Turna Mobile - Setup Automatico"
echo "============================================"
echo ""

# Colori per output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Funzione per stampare messaggi colorati
print_success() {
    echo -e "${GREEN}✓ $1${NC}"
}

print_error() {
    echo -e "${RED}✗ $1${NC}"
}

print_warning() {
    echo -e "${YELLOW}⚠ $1${NC}"
}

print_info() {
    echo -e "ℹ $1"
}

# 1. Verifica prerequisiti
echo "📋 Verifico prerequisiti..."
echo ""

# Verifica Node.js
if ! command -v node &> /dev/null; then
    print_error "Node.js non trovato. Installa Node.js 18+ da https://nodejs.org"
    exit 1
fi

NODE_VERSION=$(node -v | cut -d'v' -f2 | cut -d'.' -f1)
if [ "$NODE_VERSION" -lt 18 ]; then
    print_warning "Node.js versione $NODE_VERSION trovata. Raccomandato: 18+"
else
    print_success "Node.js $(node -v) trovato"
fi

# Verifica npm
if ! command -v npm &> /dev/null; then
    print_error "npm non trovato"
    exit 1
fi
print_success "npm $(npm -v) trovato"

# Verifica sistema operativo
OS="$(uname -s)"
case "${OS}" in
    Linux*)     MACHINE=Linux;;
    Darwin*)    MACHINE=Mac;;
    CYGWIN*)    MACHINE=Cygwin;;
    MINGW*)     MACHINE=MinGw;;
    *)          MACHINE="UNKNOWN:${OS}"
esac

print_info "Sistema operativo: $MACHINE"

# Verifica Xcode (solo macOS)
if [ "$MACHINE" = "Mac" ]; then
    if command -v xcodebuild &> /dev/null; then
        print_success "Xcode trovato"
        XCODE_VERSION=$(xcodebuild -version | head -n1)
        print_info "$XCODE_VERSION"
    else
        print_warning "Xcode non trovato. Necessario per build iOS"
    fi

    # Verifica CocoaPods
    if command -v pod &> /dev/null; then
        print_success "CocoaPods trovato"
    else
        print_warning "CocoaPods non trovato. Installalo con: sudo gem install cocoapods"
    fi
fi

# Verifica Android Studio (cerca SDK)
if [ -d "$HOME/Library/Android/sdk" ] || [ -d "$HOME/Android/Sdk" ] || [ -d "$ANDROID_HOME" ]; then
    print_success "Android SDK trovato"
else
    print_warning "Android SDK non trovato. Installa Android Studio"
fi

echo ""

# 2. Installazione dipendenze
echo "📦 Installazione dipendenze..."
echo ""

if [ -f "package-lock.json" ]; then
    print_info "Trovato package-lock.json, uso npm install"
    npm install
elif [ -f "yarn.lock" ]; then
    print_info "Trovato yarn.lock, uso yarn install"
    yarn install
else
    npm install
fi

print_success "Dipendenze installate"
echo ""

# 3. Verifica Capacitor
echo "🔌 Verifico Capacitor..."
echo ""

if npx cap --version &> /dev/null; then
    CAP_VERSION=$(npx cap --version)
    print_success "Capacitor $CAP_VERSION installato"
else
    print_error "Capacitor non installato correttamente"
    exit 1
fi

echo ""

# 4. Configurazione ambiente
echo "⚙️  Configurazione ambiente..."
echo ""

if [ ! -f ".env.development" ]; then
    print_warning "File .env.development non trovato, lo creo..."
    cp .env.example .env.development 2>/dev/null || print_warning "Crea manualmente .env.development"
else
    print_success "File .env.development esistente"
fi

if [ ! -f ".env.production" ]; then
    print_warning "File .env.production non trovato"
    print_info "Ricorda di configurare VITE_API_URL per production"
else
    print_success "File .env.production esistente"
fi

echo ""

# 5. Build iniziale
echo "🔨 Build iniziale..."
echo ""

npm run build

if [ $? -eq 0 ]; then
    print_success "Build completata"
else
    print_error "Build fallita"
    exit 1
fi

echo ""

# 6. Richiedi all'utente quali piattaforme aggiungere
echo "📱 Quali piattaforme vuoi configurare?"
echo ""
echo "1) Solo iOS (richiede macOS)"
echo "2) Solo Android"
echo "3) Entrambe"
echo "4) Salta (configura dopo)"
echo ""
read -p "Scegli un'opzione (1-4): " PLATFORM_CHOICE

case $PLATFORM_CHOICE in
    1)
        if [ "$MACHINE" != "Mac" ]; then
            print_error "iOS richiede macOS"
            exit 1
        fi
        print_info "Aggiungo iOS..."
        npm run mobile:add:ios
        print_success "iOS configurato"
        ;;
    2)
        print_info "Aggiungo Android..."
        npm run mobile:add:android
        print_success "Android configurato"
        ;;
    3)
        if [ "$MACHINE" != "Mac" ]; then
            print_error "iOS richiede macOS. Aggiungo solo Android..."
            npm run mobile:add:android
            print_success "Android configurato"
        else
            print_info "Aggiungo iOS..."
            npm run mobile:add:ios
            print_info "Aggiungo Android..."
            npm run mobile:add:android
            print_success "iOS e Android configurati"
        fi
        ;;
    4)
        print_info "Piattaforme non configurate. Esegui manualmente:"
        print_info "  npm run mobile:add:ios"
        print_info "  npm run mobile:add:android"
        ;;
    *)
        print_error "Opzione non valida"
        exit 1
        ;;
esac

echo ""

# 7. Riepilogo
echo "============================================"
echo "   ✅ Setup Completato!"
echo "============================================"
echo ""
print_info "Prossimi passi:"
echo ""
echo "1. Configura l'URL del backend:"
echo "   - Modifica .env.development e .env.production"
echo "   - Usa un IP locale per testing su dispositivo fisico"
echo ""
echo "2. Build e test:"
echo "   npm run mobile:build:ios      # Build + apri Xcode"
echo "   npm run mobile:build:android  # Build + apri Android Studio"
echo ""
echo "3. Consulta la documentazione:"
echo "   README-MOBILE.md"
echo ""
print_success "Buon sviluppo con Turna Mobile!"
echo ""
