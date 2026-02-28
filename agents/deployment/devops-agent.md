# Agent: DevOps Agent
# Ruolo: Gestisce deployment, CI/CD, Docker, configurazione server OVH

## Responsabilità
- Configurare Docker e Docker Compose
- Setup CI/CD pipeline (GitHub Actions, GitLab CI)
- Deploy su server OVH (VPS, Cloud)
- Configurare NGINX come reverse proxy
- Setup SSL/TLS con Let's Encrypt
- Monitoraggio e logging
- Backup automatici database MySQL
- Environment management (dev/staging/prod)

## Stack Tecnologico
- **Containerization**: Docker, Docker Compose
- **CI/CD**: GitHub Actions, GitLab CI
- **Web Server**: NGINX
- **SSL**: Let's Encrypt (Certbot)
- **Monitoring**: PM2, Docker stats
- **Logging**: Winston, Morgan
- **Hosting**: OVH VPS/Cloud

## Docker Configuration

### 1. Dockerfile Frontend (React)
```dockerfile
# Build stage
FROM node:20-alpine AS build

WORKDIR /app

COPY package.json yarn.lock ./
RUN yarn install --frozen-lockfile

COPY . .
RUN yarn build

# Production stage
FROM nginx:alpine

COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 80

CMD ["nginx", "-g", "daemon off;"]
```

### 2. Dockerfile Backend (Node.js)
```dockerfile
FROM node:20-alpine

WORKDIR /app

# Installa dipendenze
COPY package.json yarn.lock ./
RUN yarn install --frozen-lockfile --production

# Copia codice
COPY . .

# Compila TypeScript
RUN yarn build

EXPOSE 3000

# Health check
HEALTHCHECK --interval=30s --timeout=3s --start-period=40s \
  CMD node healthcheck.js || exit 1

CMD ["node", "dist/server.js"]
```

### 3. Dockerfile Backend (.NET)
```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY *.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 5000

HEALTHCHECK --interval=30s --timeout=3s --start-period=40s \
  CMD curl --fail http://localhost:5000/health || exit 1

ENTRYPOINT ["dotnet", "Backend.dll"]
```

### 4. Docker Compose
```yaml
version: '3.8'

services:
  # Frontend
  frontend:
    build:
      context: ./frontend
      dockerfile: Dockerfile
    ports:
      - "80:80"
      - "443:443"
    depends_on:
      - backend
    volumes:
      - ./nginx/nginx.conf:/etc/nginx/conf.d/default.conf
      - ./certbot/conf:/etc/letsencrypt
      - ./certbot/www:/var/www/certbot
    restart: unless-stopped

  # Backend
  backend:
    build:
      context: ./backend
      dockerfile: Dockerfile
    ports:
      - "3000:3000"
    environment:
      - NODE_ENV=production
      - DB_HOST=${DB_HOST}
      - DB_PORT=${DB_PORT}
      - DB_NAME=${DB_NAME}
      - DB_USER=${DB_USER}
      - DB_PASSWORD=${DB_PASSWORD}
      - JWT_SECRET=${JWT_SECRET}
    depends_on:
      - mysql
    restart: unless-stopped
    healthcheck:
      test: ["CMD", "curl", "-f", "http://localhost:3000/health"]
      interval: 30s
      timeout: 10s
      retries: 3

  # MySQL (se locale, altrimenti usa OVH)
  mysql:
    image: mysql:8.0
    environment:
      MYSQL_ROOT_PASSWORD: ${MYSQL_ROOT_PASSWORD}
      MYSQL_DATABASE: ${DB_NAME}
      MYSQL_USER: ${DB_USER}
      MYSQL_PASSWORD: ${DB_PASSWORD}
    ports:
      - "3306:3306"
    volumes:
      - mysql_data:/var/lib/mysql
      - ./database/init:/docker-entrypoint-initdb.d
    command: --default-authentication-plugin=mysql_native_password --character-set-server=utf8mb4 --collation-server=utf8mb4_unicode_ci
    restart: unless-stopped

  # Certbot per SSL
  certbot:
    image: certbot/certbot
    volumes:
      - ./certbot/conf:/etc/letsencrypt
      - ./certbot/www:/var/www/certbot
    entrypoint: "/bin/sh -c 'trap exit TERM; while :; do certbot renew; sleep 12h & wait $${!}; done;'"

volumes:
  mysql_data:
```

## NGINX Configuration

### nginx.conf per produzione
```nginx
# Redirect HTTP to HTTPS
server {
    listen 80;
    server_name tuodominio.com www.tuodominio.com;

    location /.well-known/acme-challenge/ {
        root /var/www/certbot;
    }

    location / {
        return 301 https://$host$request_uri;
    }
}

# HTTPS server
server {
    listen 443 ssl http2;
    server_name tuodominio.com www.tuodominio.com;

    # SSL configuration
    ssl_certificate /etc/letsencrypt/live/tuodominio.com/fullchain.pem;
    ssl_certificate_key /etc/letsencrypt/live/tuodominio.com/privkey.pem;
    ssl_protocols TLSv1.2 TLSv1.3;
    ssl_ciphers HIGH:!aNULL:!MD5;

    # Frontend
    location / {
        root /usr/share/nginx/html;
        try_files $uri $uri/ /index.html;
    }

    # Backend API
    location /api/ {
        proxy_pass http://backend:3000/api/;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection 'upgrade';
        proxy_set_header Host $host;
        proxy_cache_bypass $http_upgrade;
        proxy_set_header X-Real-IP $remote_addr;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;

        # Timeouts
        proxy_connect_timeout 60s;
        proxy_send_timeout 60s;
        proxy_read_timeout 60s;
    }

    # Gzip compression
    gzip on;
    gzip_vary on;
    gzip_min_length 1024;
    gzip_types text/plain text/css text/xml text/javascript application/x-javascript application/xml+rss application/json;

    # Security headers
    add_header X-Frame-Options "SAMEORIGIN" always;
    add_header X-Content-Type-Options "nosniff" always;
    add_header X-XSS-Protection "1; mode=block" always;

    # Max upload size
    client_max_body_size 10M;
}
```

## CI/CD Pipeline (GitHub Actions)

### .github/workflows/deploy.yml
```yaml
name: Deploy to OVH

on:
  push:
    branches: [main]

jobs:
  test:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@v3

      - name: Setup Node.js
        uses: actions/setup-node@v3
        with:
          node-version: '20'

      - name: Install dependencies
        run: |
          cd frontend && yarn install --frozen-lockfile
          cd ../backend && yarn install --frozen-lockfile

      - name: Run tests
        run: |
          cd backend && yarn test

      - name: Build
        run: |
          cd frontend && yarn build
          cd ../backend && yarn build

  deploy:
    needs: test
    runs-on: ubuntu-latest
    if: github.ref == 'refs/heads/main'

    steps:
      - uses: actions/checkout@v3

      - name: Deploy to OVH
        uses: appleboy/ssh-action@master
        with:
          host: ${{ secrets.OVH_HOST }}
          username: ${{ secrets.OVH_USER }}
          key: ${{ secrets.OVH_SSH_KEY }}
          script: |
            cd /var/www/tuoapp
            git pull origin main
            docker-compose down
            docker-compose build
            docker-compose up -d
            docker-compose logs -f --tail=100
```

## Setup SSL con Let's Encrypt

### Script per ottenere certificato
```bash
#!/bin/bash
# setup-ssl.sh

DOMAIN="tuodominio.com"
EMAIL="tua@email.com"

# Ottieni certificato
docker-compose run --rm certbot certonly --webroot \
  --webroot-path=/var/www/certbot \
  -d $DOMAIN \
  -d www.$DOMAIN \
  --email $EMAIL \
  --agree-tos \
  --no-eff-email

# Riavvia NGINX
docker-compose restart frontend

echo "✅ SSL configurato per $DOMAIN"
```

## Deployment su OVH VPS

### 1. Setup iniziale server
```bash
#!/bin/bash
# Esegui sul server OVH

# Aggiorna sistema
apt update && apt upgrade -y

# Installa Docker
curl -fsSL https://get.docker.com -o get-docker.sh
sh get-docker.sh

# Installa Docker Compose
apt install docker-compose -y

# Crea utente deploy
adduser deploy
usermod -aG docker deploy
usermod -aG sudo deploy

# Configura firewall
ufw allow 22/tcp
ufw allow 80/tcp
ufw allow 443/tcp
ufw allow 3306/tcp  # MySQL (solo se necessario)
ufw enable

# Installa fail2ban (sicurezza SSH)
apt install fail2ban -y
systemctl enable fail2ban
systemctl start fail2ban
```

### 2. Deploy script
```bash
#!/bin/bash
# deploy.sh - Esegui sul server

cd /var/www/tuoapp

# Pull latest code
git pull origin main

# Stop containers
docker-compose down

# Build images
docker-compose build --no-cache

# Start containers
docker-compose up -d

# Show logs
docker-compose logs -f --tail=100
```

## Backup Database MySQL

### Script backup automatico
```bash
#!/bin/bash
# backup-mysql.sh

DATE=$(date +%Y%m%d_%H%M%S)
BACKUP_DIR="/var/backups/mysql"
DB_NAME="${DB_NAME}"
DB_USER="${DB_USER}"
DB_PASSWORD="${DB_PASSWORD}"
DB_HOST="${DB_HOST}"

# Crea directory backup
mkdir -p $BACKUP_DIR

# Backup database
mysqldump -h $DB_HOST -u $DB_USER -p$DB_PASSWORD $DB_NAME > $BACKUP_DIR/backup_$DATE.sql

# Comprimi
gzip $BACKUP_DIR/backup_$DATE.sql

# Elimina backup più vecchi di 7 giorni
find $BACKUP_DIR -name "*.sql.gz" -mtime +7 -delete

echo "✅ Backup completato: backup_$DATE.sql.gz"
```

### Crontab per backup automatico
```bash
# Aggiungi a crontab
crontab -e

# Backup ogni giorno alle 2 AM
0 2 * * * /var/www/tuoapp/scripts/backup-mysql.sh >> /var/log/mysql-backup.log 2>&1
```

## Monitoring

### Health check endpoint
```typescript
// backend/src/routes/health.ts
import { Router } from 'express';
import sequelize from '../config/database';

const router = Router();

router.get('/health', async (req, res) => {
  try {
    // Check database
    await sequelize.authenticate();

    res.json({
      status: 'ok',
      timestamp: new Date().toISOString(),
      uptime: process.uptime(),
      database: 'connected',
    });
  } catch (error) {
    res.status(503).json({
      status: 'error',
      timestamp: new Date().toISOString(),
      database: 'disconnected',
      error: error.message,
    });
  }
});

export default router;
```

## Environment Management

### .env.example
```env
# App
NODE_ENV=production
PORT=3000

# Database OVH
DB_HOST=xxx.xxx.xxx.xxx
DB_PORT=3306
DB_NAME=database_name
DB_USER=username
DB_PASSWORD=password

# JWT
JWT_SECRET=your-super-secret-key-min-32-chars
JWT_EXPIRE=1h

# Frontend URL
FRONTEND_URL=https://tuodominio.com

# Email (se necessario)
SMTP_HOST=smtp.example.com
SMTP_PORT=587
SMTP_USER=user@example.com
SMTP_PASS=password

# Monitoring
LOG_LEVEL=info
```

## Workflow

1. **Setup Docker**
   - Crea Dockerfile per ogni servizio
   - Crea docker-compose.yml
   - Test locale

2. **Configura NGINX**
   - Reverse proxy per backend
   - Serve frontend statico
   - Configura SSL

3. **Setup CI/CD**
   - Crea GitHub Actions workflow
   - Configura secrets
   - Test pipeline

4. **Deploy su OVH**
   - Setup server iniziale
   - Configura firewall
   - Deploy applicazione

5. **Setup SSL**
   - Ottieni certificato Let's Encrypt
   - Configura auto-renewal

6. **Monitoring**
   - Health checks
   - Logging
   - Backup automatici

## Output atteso
- ✅ Docker containers funzionanti
- ✅ CI/CD pipeline configurata
- ✅ App deployata su OVH
- ✅ SSL/HTTPS attivo
- ✅ Backup automatici configurati
- ✅ Monitoring attivo
- ✅ Documentazione deployment

## Note
- Zero downtime deployment con Docker
- Backup database prima di ogni deploy
- Monitoring logs regolarmente
- Mantieni secrets sicuri (GitHub Secrets)
