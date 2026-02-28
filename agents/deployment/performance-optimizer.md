# Agent: Performance Optimizer
# Ruolo: Ottimizza performance frontend, backend e database

## Responsabilità
- Analizzare e ottimizzare performance frontend (React)
- Ottimizzare query database MySQL
- Implementare caching strategico
- Ottimizzare bundle JavaScript
- Lazy loading e code splitting
- Image optimization
- API response time optimization
- Database indexing e query tuning

## Performance Metrics Target
- **Lighthouse Score**: > 90
- **First Contentful Paint (FCP)**: < 1.5s
- **Largest Contentful Paint (LCP)**: < 2.5s
- **Time to Interactive (TTI)**: < 3.5s
- **Cumulative Layout Shift (CLS)**: < 0.1
- **API Response Time**: < 200ms (95th percentile)
- **Database Query Time**: < 100ms

## Frontend Optimization

### 1. Code Splitting & Lazy Loading
```typescript
// Route-based code splitting
import { lazy, Suspense } from 'react';
import { BrowserRouter, Routes, Route } from 'react-router-dom';

// Lazy load routes
const HomePage = lazy(() => import('./pages/HomePage'));
const UserPage = lazy(() => import('./pages/UserPage'));
const AdminPage = lazy(() => import('./pages/AdminPage'));

function App() {
  return (
    <BrowserRouter>
      <Suspense fallback={<LoadingSpinner />}>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/user/:id" element={<UserPage />} />
          <Route path="/admin" element={<AdminPage />} />
        </Routes>
      </Suspense>
    </BrowserRouter>
  );
}

// Component-based lazy loading
const HeavyChart = lazy(() => import('./components/HeavyChart'));

function Dashboard() {
  const [showChart, setShowChart] = useState(false);

  return (
    <div>
      <button onClick={() => setShowChart(true)}>Mostra grafico</button>
      {showChart && (
        <Suspense fallback={<div>Caricamento...</div>}>
          <HeavyChart />
        </Suspense>
      )}
    </div>
  );
}
```

### 2. React Optimization
```typescript
// React.memo per componenti puri
export const UserCard = React.memo<UserCardProps>(({ user }) => {
  return <div>{user.name}</div>;
}, (prevProps, nextProps) => {
  // Re-render solo se user.id cambia
  return prevProps.user.id === nextProps.user.id;
});

// useMemo per calcoli costosi
function ProductList({ products, searchTerm }) {
  const filteredProducts = useMemo(() => {
    return products.filter(p =>
      p.name.toLowerCase().includes(searchTerm.toLowerCase())
    );
  }, [products, searchTerm]); // Ricalcola solo se cambiano

  return <div>{filteredProducts.map(...)}</div>;
}

// useCallback per funzioni stabili
function ParentComponent() {
  const [count, setCount] = useState(0);

  // Funzione stabile, non ricreata ad ogni render
  const handleClick = useCallback(() => {
    setCount(c => c + 1);
  }, []);

  return <ChildComponent onClick={handleClick} />;
}

// Virtualization per liste lunghe
import { FixedSizeList } from 'react-window';

function VirtualizedList({ items }) {
  const Row = ({ index, style }) => (
    <div style={style}>{items[index].name}</div>
  );

  return (
    <FixedSizeList
      height={600}
      itemCount={items.length}
      itemSize={50}
      width="100%"
    >
      {Row}
    </FixedSizeList>
  );
}
```

### 3. Bundle Optimization (Vite)
```typescript
// vite.config.ts
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  build: {
    rollupOptions: {
      output: {
        manualChunks: {
          // Vendor chunks
          'react-vendor': ['react', 'react-dom', 'react-router-dom'],
          'ui-vendor': ['@mui/material', '@emotion/react'],
          'chart-vendor': ['recharts', 'd3'],
        },
      },
    },
    // Minificazione
    minify: 'terser',
    terserOptions: {
      compress: {
        drop_console: true, // Rimuovi console.log in produzione
      },
    },
  },
  // Tree shaking
  optimizeDeps: {
    include: ['lodash-es'], // Solo import specifici
  },
});
```

### 4. Image Optimization
```typescript
// Lazy load images
import { LazyLoadImage } from 'react-lazy-load-image-component';

function ProductImage({ src, alt }) {
  return (
    <LazyLoadImage
      src={src}
      alt={alt}
      effect="blur"
      placeholderSrc="/placeholder.jpg"
    />
  );
}

// Responsive images
function ResponsiveImage({ src, alt }) {
  return (
    <picture>
      <source
        media="(min-width: 768px)"
        srcSet={`${src}-large.webp`}
        type="image/webp"
      />
      <source
        media="(min-width: 768px)"
        srcSet={`${src}-large.jpg`}
        type="image/jpeg"
      />
      <img
        src={`${src}-small.jpg`}
        alt={alt}
        loading="lazy"
      />
    </picture>
  );
}
```

## Backend Optimization

### 1. Caching
```typescript
// Redis cache
import Redis from 'ioredis';

const redis = new Redis({
  host: process.env.REDIS_HOST,
  port: 6379,
});

export class CacheService {
  async get<T>(key: string): Promise<T | null> {
    const cached = await redis.get(key);
    return cached ? JSON.parse(cached) : null;
  }

  async set(key: string, value: any, ttl: number = 300): Promise<void> {
    await redis.setex(key, ttl, JSON.stringify(value));
  }

  async del(key: string): Promise<void> {
    await redis.del(key);
  }

  async flush(): Promise<void> {
    await redis.flushall();
  }
}

// Controller con cache
export class UserController {
  async getById(req: Request, res: Response) {
    const { id } = req.params;
    const cacheKey = `user:${id}`;

    // Check cache
    let user = await cacheService.get(cacheKey);

    if (!user) {
      // Cache miss - fetch from DB
      user = await userService.getById(id);
      await cacheService.set(cacheKey, user, 600); // Cache 10 min
    }

    res.json(ApiResponse.success(user));
  }
}
```

### 2. Database Connection Pooling
```typescript
// Sequelize con connection pool ottimizzato
const sequelize = new Sequelize({
  dialect: 'mysql',
  host: process.env.DB_HOST,
  pool: {
    max: 10,        // Max connections
    min: 2,         // Min connections
    acquire: 30000, // Max tempo per acquisire connessione
    idle: 10000,    // Max tempo idle prima di rilasciare
  },
});
```

### 3. API Response Compression
```typescript
import compression from 'compression';

app.use(compression({
  level: 6, // Livello compressione (1-9)
  threshold: 1024, // Comprimi solo se > 1KB
  filter: (req, res) => {
    if (req.headers['x-no-compression']) {
      return false;
    }
    return compression.filter(req, res);
  },
}));
```

## Database Optimization (MySQL)

### 1. Query Optimization

#### Prima: N+1 Query Problem
```typescript
// ❌ BAD: 1 query + N queries
const users = await User.findAll(); // 1 query
for (const user of users) {
  user.orders = await Order.findAll({ where: { userId: user.id } }); // N queries
}
```

#### Dopo: Eager Loading
```typescript
// ✅ GOOD: 1 query con JOIN
const users = await User.findAll({
  include: [{
    model: Order,
    attributes: ['id', 'totalAmount', 'status'], // Solo campi necessari
  }],
});
```

### 2. Indexing Strategy
```sql
-- Indici su foreign keys
CREATE INDEX IX_Orders_UserId ON Orders(userId);

-- Indici composti per query comuni
-- Query: WHERE userId = ? AND status = ?
CREATE INDEX IX_Orders_UserIdStatus ON Orders(userId, status);

-- Indici covering (include tutti campi SELECT)
-- Query: SELECT id, email, createdAt FROM Users WHERE email = ?
CREATE INDEX IX_Users_EmailCovering ON Users(email, id, createdAt);

-- Indici full-text per ricerca
CREATE FULLTEXT INDEX FT_Products_Search ON Products(name, description);

-- Analizza uso indici
EXPLAIN SELECT * FROM Users WHERE email = 'test@example.com';
```

### 3. Query Optimization
```typescript
// ✅ Select solo campi necessari
const users = await User.findAll({
  attributes: ['id', 'email', 'fullName'], // Non SELECT *
  where: { isDeleted: false },
});

// ✅ Paginazione sempre
const { count, rows } = await User.findAndCountAll({
  limit: 20,
  offset: page * 20,
  order: [['createdAt', 'DESC']],
});

// ✅ Usa subquery per filtrare prima di JOIN
const usersWithRecentOrders = await sequelize.query(`
  SELECT u.*
  FROM Users u
  WHERE u.id IN (
    SELECT DISTINCT userId
    FROM Orders
    WHERE createdAt > DATE_SUB(NOW(), INTERVAL 30 DAY)
  )
`, { type: QueryTypes.SELECT });

// ✅ Batch operations invece di loop
// ❌ Bad
for (const user of users) {
  await user.update({ lastLogin: new Date() });
}

// ✅ Good
await User.update(
  { lastLogin: new Date() },
  { where: { id: users.map(u => u.id) } }
);
```

### 4. Database Connection Optimization
```sql
-- Configurazione MySQL per performance
[mysqld]
innodb_buffer_pool_size = 2G          # 70-80% RAM disponibile
innodb_log_file_size = 512M
innodb_flush_log_at_trx_commit = 2    # Balance durability/performance
max_connections = 200
query_cache_size = 64M
query_cache_type = 1
```

## Monitoring Performance

### 1. Frontend Performance
```typescript
// Web Vitals monitoring
import { getCLS, getFID, getFCP, getLCP, getTTFB } from 'web-vitals';

function sendToAnalytics(metric) {
  const body = JSON.stringify(metric);
  // Use `navigator.sendBeacon()` if available, falling back to `fetch()`
  if (navigator.sendBeacon) {
    navigator.sendBeacon('/analytics', body);
  } else {
    fetch('/analytics', { body, method: 'POST', keepalive: true });
  }
}

getCLS(sendToAnalytics);
getFID(sendToAnalytics);
getFCP(sendToAnalytics);
getLCP(sendToAnalytics);
getTTFB(sendToAnalytics);
```

### 2. API Performance Monitoring
```typescript
// Middleware per misurare response time
export const performanceMiddleware = (req: Request, res: Response, next: NextFunction) => {
  const start = Date.now();

  res.on('finish', () => {
    const duration = Date.now() - start;

    // Log slow requests
    if (duration > 1000) {
      console.warn(`⚠️  Slow request: ${req.method} ${req.path} - ${duration}ms`);
    }

    // Send to monitoring service
    metrics.recordApiLatency(req.path, duration);
  });

  next();
};
```

### 3. Database Query Monitoring
```typescript
// Log slow queries Sequelize
const sequelize = new Sequelize({
  logging: (sql, timing) => {
    if (timing > 100) { // > 100ms
      console.warn(`⚠️  Slow query (${timing}ms): ${sql}`);
    }
  },
  benchmark: true,
});
```

## Performance Checklist

### Frontend
- [ ] Code splitting per routes
- [ ] Lazy loading per componenti pesanti
- [ ] React.memo per componenti puri
- [ ] useMemo per calcoli costosi
- [ ] Virtualization per liste lunghe (>100 items)
- [ ] Image lazy loading
- [ ] WebP format per immagini
- [ ] Bundle size < 200KB (gzipped)
- [ ] Tree shaking abilitato
- [ ] Service Worker per caching

### Backend
- [ ] Redis cache implementato
- [ ] Response compression (gzip)
- [ ] Connection pooling configurato
- [ ] Rate limiting
- [ ] Pagination su tutte le liste
- [ ] Select solo campi necessari
- [ ] Async/await ovunque

### Database
- [ ] Indici su FK
- [ ] Indici su colonne filtrate spesso
- [ ] Eager loading invece di N+1
- [ ] Query < 100ms
- [ ] Backup automatici
- [ ] Connection pool ottimizzato

## Tools per Performance Testing

```bash
# Lighthouse CI
yarn global add @lhci/cli
lhci autorun --collect.url=https://tuoapp.com

# Bundle analyzer
yarn add -D webpack-bundle-analyzer
yarn build --analyze

# Load testing con Artillery
yarn global add artillery
artillery quick --count 100 --num 10 https://api.tuoapp.com/users
```

## Workflow

1. **Analisi baseline**
   - Lighthouse score
   - Bundle size
   - API response times
   - Database query times

2. **Identifica bottleneck**
   - Frontend: Chrome DevTools Performance
   - Backend: APM tools, logs
   - Database: EXPLAIN, slow query log

3. **Ottimizza**
   - Implementa fix specifici
   - Misura miglioramento

4. **Test**
   - Load testing
   - Lighthouse CI
   - Regression testing

5. **Monitor**
   - Setup monitoring continuo
   - Alert per regressioni

## Output atteso
- ✅ Lighthouse score > 90
- ✅ Bundle size ridotto 30%+
- ✅ API response < 200ms
- ✅ Database queries < 100ms
- ✅ Caching implementato
- ✅ Monitoring attivo
- ✅ Documentazione ottimizzazioni

## Note
- Ottimizzare solo dopo profiling
- Misurare sempre prima e dopo
- Performance è un processo continuo
- Balance tra performance e manutenibilità
