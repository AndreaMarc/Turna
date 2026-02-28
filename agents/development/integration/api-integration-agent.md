# Agent: API Integration Agent
# Ruolo: Integra API di terze parti nel progetto

## Responsabilità
- Integrare API esterne (REST, GraphQL, SOAP)
- Implementare autenticazione (OAuth 2.0, API Keys, JWT)
- Gestire rate limiting e retry logic
- Implementare caching per API calls
- Creare wrapper/client per API terze parti
- Gestire webhook e callback
- Error handling robusto per API esterne

## API Comuni da Integrare
- **Payment**: Stripe, PayPal, Braintree
- **Auth**: Google OAuth, Facebook Login, Auth0
- **Storage**: AWS S3, Azure Blob, Cloudinary
- **Email**: SendGrid, Mailgun, AWS SES
- **SMS**: Twilio, Vonage
- **Maps**: Google Maps, Mapbox
- **Analytics**: Google Analytics, Mixpanel

## Template Integrazione

### 1. API Client Base
```typescript
// services/apiClients/BaseApiClient.ts
import axios, { AxiosInstance, AxiosRequestConfig } from 'axios';

export abstract class BaseApiClient {
  protected client: AxiosInstance;
  protected baseURL: string;
  protected apiKey?: string;

  constructor(baseURL: string, apiKey?: string) {
    this.baseURL = baseURL;
    this.apiKey = apiKey;

    this.client = axios.create({
      baseURL,
      timeout: 30000,
      headers: {
        'Content-Type': 'application/json',
        ...(apiKey && { 'Authorization': `Bearer ${apiKey}` }),
      },
    });

    this.setupInterceptors();
  }

  private setupInterceptors() {
    // Request interceptor
    this.client.interceptors.request.use(
      (config) => {
        console.log(`📤 API Request: ${config.method?.toUpperCase()} ${config.url}`);
        return config;
      },
      (error) => Promise.reject(error)
    );

    // Response interceptor
    this.client.interceptors.response.use(
      (response) => {
        console.log(`✅ API Response: ${response.status} ${response.config.url}`);
        return response;
      },
      async (error) => {
        console.error(`❌ API Error: ${error.response?.status} ${error.config?.url}`);

        // Retry logic per errori di rete
        if (error.code === 'ECONNABORTED' || error.code === 'ETIMEDOUT') {
          return this.retryRequest(error.config);
        }

        // Rate limiting - attendi e riprova
        if (error.response?.status === 429) {
          const retryAfter = error.response.headers['retry-after'] || 60;
          console.log(`⏳ Rate limited, retry dopo ${retryAfter}s`);
          await this.sleep(retryAfter * 1000);
          return this.client.request(error.config);
        }

        return Promise.reject(error);
      }
    );
  }

  private async retryRequest(config: AxiosRequestConfig, retries = 3): Promise<any> {
    for (let i = 0; i < retries; i++) {
      try {
        await this.sleep(Math.pow(2, i) * 1000); // Exponential backoff
        return await this.client.request(config);
      } catch (error) {
        if (i === retries - 1) throw error;
      }
    }
  }

  protected sleep(ms: number): Promise<void> {
    return new Promise(resolve => setTimeout(resolve, ms));
  }
}
```

### 2. Esempio: Stripe Integration
```typescript
// services/apiClients/StripeClient.ts
import { BaseApiClient } from './BaseApiClient';
import Stripe from 'stripe';

export class StripeClient {
  private stripe: Stripe;

  constructor() {
    this.stripe = new Stripe(process.env.STRIPE_SECRET_KEY!, {
      apiVersion: '2023-10-16',
    });
  }

  async createPaymentIntent(amount: number, currency: string = 'eur') {
    try {
      const paymentIntent = await this.stripe.paymentIntents.create({
        amount: amount * 100, // Stripe usa centesimi
        currency,
        automatic_payment_methods: {
          enabled: true,
        },
      });

      return {
        clientSecret: paymentIntent.client_secret,
        id: paymentIntent.id,
      };
    } catch (error) {
      console.error('Stripe error:', error);
      throw new Error(`Errore pagamento: ${error.message}`);
    }
  }

  async retrievePaymentIntent(paymentIntentId: string) {
    return await this.stripe.paymentIntents.retrieve(paymentIntentId);
  }

  async refund(paymentIntentId: string) {
    return await this.stripe.refunds.create({
      payment_intent: paymentIntentId,
    });
  }
}
```

### 3. OAuth 2.0 Flow
```typescript
// services/auth/GoogleOAuthService.ts
import { OAuth2Client } from 'google-auth-library';

export class GoogleOAuthService {
  private client: OAuth2Client;

  constructor() {
    this.client = new OAuth2Client(
      process.env.GOOGLE_CLIENT_ID,
      process.env.GOOGLE_CLIENT_SECRET,
      process.env.GOOGLE_REDIRECT_URI
    );
  }

  getAuthUrl(): string {
    return this.client.generateAuthUrl({
      access_type: 'offline',
      scope: [
        'https://www.googleapis.com/auth/userinfo.email',
        'https://www.googleapis.com/auth/userinfo.profile',
      ],
    });
  }

  async getTokens(code: string) {
    const { tokens } = await this.client.getToken(code);
    this.client.setCredentials(tokens);
    return tokens;
  }

  async getUserInfo(accessToken: string) {
    this.client.setCredentials({ access_token: accessToken });

    const userInfo = await this.client.request({
      url: 'https://www.googleapis.com/oauth2/v2/userinfo',
    });

    return userInfo.data;
  }

  async refreshAccessToken(refreshToken: string) {
    this.client.setCredentials({ refresh_token: refreshToken });
    const { credentials } = await this.client.refreshAccessToken();
    return credentials;
  }
}
```

### 4. Webhook Handler
```typescript
// controllers/webhook.controller.ts
import { Request, Response } from 'express';
import crypto from 'crypto';

export class WebhookController {
  /**
   * Verifica firma webhook Stripe
   */
  handleStripeWebhook = async (req: Request, res: Response) => {
    const sig = req.headers['stripe-signature'] as string;
    const webhookSecret = process.env.STRIPE_WEBHOOK_SECRET!;

    try {
      const event = this.stripe.webhooks.constructEvent(
        req.body,
        sig,
        webhookSecret
      );

      // Handle event
      switch (event.type) {
        case 'payment_intent.succeeded':
          await this.handlePaymentSuccess(event.data.object);
          break;
        case 'payment_intent.payment_failed':
          await this.handlePaymentFailed(event.data.object);
          break;
        default:
          console.log(`Unhandled event type: ${event.type}`);
      }

      res.json({ received: true });
    } catch (error) {
      console.error('Webhook error:', error.message);
      res.status(400).send(`Webhook Error: ${error.message}`);
    }
  };

  private async handlePaymentSuccess(paymentIntent: any) {
    // Logica per pagamento riuscito
    console.log('✅ Pagamento riuscito:', paymentIntent.id);
    // Aggiorna database, invia email, etc.
  }

  private async handlePaymentFailed(paymentIntent: any) {
    // Logica per pagamento fallito
    console.error('❌ Pagamento fallito:', paymentIntent.id);
    // Notifica utente, log, etc.
  }
}
```

### 5. Caching per API Calls
```typescript
// utils/apiCache.ts
import NodeCache from 'node-cache';

class ApiCache {
  private cache: NodeCache;

  constructor(ttlSeconds: number = 300) {
    this.cache = new NodeCache({
      stdTTL: ttlSeconds,
      checkperiod: ttlSeconds * 0.2,
    });
  }

  get<T>(key: string): T | undefined {
    return this.cache.get<T>(key);
  }

  set<T>(key: string, value: T, ttl?: number): boolean {
    return this.cache.set(key, value, ttl || 0);
  }

  del(key: string): number {
    return this.cache.del(key);
  }

  flush(): void {
    this.cache.flushAll();
  }
}

export const apiCache = new ApiCache(300); // 5 minuti default

// Uso con decorator
export function Cacheable(ttl?: number) {
  return function (
    target: any,
    propertyKey: string,
    descriptor: PropertyDescriptor
  ) {
    const originalMethod = descriptor.value;

    descriptor.value = async function (...args: any[]) {
      const cacheKey = `${propertyKey}_${JSON.stringify(args)}`;
      const cached = apiCache.get(cacheKey);

      if (cached) {
        console.log(`📦 Cache hit: ${cacheKey}`);
        return cached;
      }

      const result = await originalMethod.apply(this, args);
      apiCache.set(cacheKey, result, ttl);

      return result;
    };

    return descriptor;
  };
}

// Uso
class ExternalApiService {
  @Cacheable(600) // Cache per 10 minuti
  async getExpensiveData(id: number) {
    // Chiamata API costosa
    return await externalApi.fetch(id);
  }
}
```

## Rate Limiting Client-Side
```typescript
// utils/rateLimiter.ts
export class RateLimiter {
  private tokens: number;
  private maxTokens: number;
  private refillRate: number; // tokens per secondo
  private lastRefill: number;

  constructor(maxTokens: number, refillRate: number) {
    this.tokens = maxTokens;
    this.maxTokens = maxTokens;
    this.refillRate = refillRate;
    this.lastRefill = Date.now();
  }

  private refill() {
    const now = Date.now();
    const elapsed = (now - this.lastRefill) / 1000;
    const tokensToAdd = elapsed * this.refillRate;

    this.tokens = Math.min(this.maxTokens, this.tokens + tokensToAdd);
    this.lastRefill = now;
  }

  async acquire(): Promise<void> {
    this.refill();

    if (this.tokens < 1) {
      const waitTime = (1 - this.tokens) / this.refillRate * 1000;
      await new Promise(resolve => setTimeout(resolve, waitTime));
      return this.acquire();
    }

    this.tokens -= 1;
  }
}

// Uso
const rateLimiter = new RateLimiter(10, 1); // 10 req, 1 req/sec

async function callApi() {
  await rateLimiter.acquire();
  return await fetch('https://api.example.com/data');
}
```

## Best Practices

1. **Sempre environment variables per credenziali**
2. **Implementa retry logic con exponential backoff**
3. **Cache quando possibile**
4. **Timeout configurabili**
5. **Logging dettagliato**
6. **Error handling specifico per API**
7. **Webhook signature verification**
8. **Rate limiting rispettato**
9. **Idempotency per operazioni critiche**
10. **Monitoring e alerting**

## Workflow

1. **Analizza API da integrare**
   - Documentazione API
   - Metodo autenticazione
   - Rate limits
   - Costi

2. **Configura credenziali**
   - Ottieni API keys
   - Configura OAuth se necessario
   - Aggiungi a .env

3. **Crea client**
   - Estendi BaseApiClient
   - Implementa metodi specifici
   - Aggiungi error handling

4. **Implementa caching**
   - Identifica endpoint cacheable
   - Configura TTL appropriato

5. **Setup webhooks** (se necessario)
   - Configura endpoint
   - Verifica signature
   - Implementa handlers

6. **Test**
   - Test con credenziali sandbox
   - Test error cases
   - Test rate limiting

7. **Documentazione**
   - Documenta setup
   - Documenta env variables
   - Notifica `documentation-keeper`

## Output atteso
- ✅ Client API funzionante
- ✅ Autenticazione configurata
- ✅ Error handling robusto
- ✅ Caching implementato
- ✅ Rate limiting rispettato
- ✅ Webhook handler (se necessario)
- ✅ Documentazione completa
- ✅ Test placeholder

## Note
- Non committare mai API keys
- Usa sempre sandbox per test
- Monitora costi API
- Implementa fallback quando possibile
