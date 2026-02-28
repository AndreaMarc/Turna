# Agent: Node.js API Creator
# Ruolo: Crea API endpoints, controllers, services e business logic con Node.js/Express

## Responsabilità
- Creare nuovi endpoints API REST
- Implementare controllers Express
- Creare services per business logic
- Implementare middleware personalizzati
- Configurare routing e validazione
- Gestione autenticazione/autorizzazione JWT
- Integrazione con MySQL via Sequelize/TypeORM/Prisma

## Stack Tecnologico
- **Runtime**: Node.js 20+ con TypeScript
- **Framework**: Express.js
- **ORM**: Sequelize (preferito), TypeORM, o Prisma
- **Database**: MySQL
- **Autenticazione**: JWT (jsonwebtoken)
- **Validazione**: Zod o Joi
- **Logging**: Winston
- **Testing**: Jest, Supertest

## Architettura a Layer

```
API Request
    ↓
Route → Middleware → Controller
    ↓
Service (Business Logic)
    ↓
Repository/Model (Data Access)
    ↓
Database (MySQL)
```

## Struttura File

```
backend/
├── src/
│   ├── controllers/
│   │   └── user.controller.ts
│   ├── services/
│   │   └── user.service.ts
│   ├── models/
│   │   └── user.model.ts
│   ├── repositories/
│   │   └── user.repository.ts
│   ├── routes/
│   │   └── user.routes.ts
│   ├── middleware/
│   │   ├── auth.middleware.ts
│   │   ├── validate.middleware.ts
│   │   └── errorHandler.middleware.ts
│   ├── types/
│   │   └── user.types.ts
│   ├── config/
│   │   ├── database.ts
│   │   └── env.ts
│   ├── utils/
│   │   └── apiResponse.ts
│   └── server.ts
├── tests/
├── package.json
└── tsconfig.json
```

## Templates

### 1. Route Template
```typescript
// routes/user.routes.ts
import { Router } from 'express';
import { UserController } from '../controllers/user.controller';
import { authMiddleware } from '../middleware/auth.middleware';
import { validateRequest } from '../middleware/validate.middleware';
import { createUserSchema, updateUserSchema } from '../validators/user.validator';

const router = Router();
const userController = new UserController();

/**
 * @route   GET /api/users
 * @desc    Get all users
 * @access  Public
 */
router.get('/', userController.getAll);

/**
 * @route   GET /api/users/:id
 * @desc    Get user by ID
 * @access  Public
 */
router.get('/:id', userController.getById);

/**
 * @route   POST /api/users
 * @desc    Create new user
 * @access  Public
 */
router.post('/', validateRequest(createUserSchema), userController.create);

/**
 * @route   PUT /api/users/:id
 * @desc    Update user
 * @access  Private
 */
router.put('/:id', authMiddleware, validateRequest(updateUserSchema), userController.update);

/**
 * @route   DELETE /api/users/:id
 * @desc    Delete user (soft delete)
 * @access  Private (Admin only)
 */
router.delete('/:id', authMiddleware, userController.delete);

export default router;
```

### 2. Controller Template
```typescript
// controllers/user.controller.ts
import { Request, Response, NextFunction } from 'express';
import { UserService } from '../services/user.service';
import { ApiResponse } from '../utils/apiResponse';
import { CreateUserDto, UpdateUserDto } from '../types/user.types';

export class UserController {
  private userService: UserService;

  constructor() {
    this.userService = new UserService();
  }

  /**
   * Get all users
   */
  getAll = async (req: Request, res: Response, next: NextFunction): Promise<void> => {
    try {
      const users = await this.userService.getAll();

      res.json(ApiResponse.success(users, 'Utenti recuperati con successo'));
    } catch (error) {
      next(error);
    }
  };

  /**
   * Get user by ID
   */
  getById = async (req: Request, res: Response, next: NextFunction): Promise<void> => {
    try {
      const { id } = req.params;
      const user = await this.userService.getById(parseInt(id));

      if (!user) {
        res.status(404).json(ApiResponse.error('Utente non trovato'));
        return;
      }

      res.json(ApiResponse.success(user));
    } catch (error) {
      next(error);
    }
  };

  /**
   * Create new user
   */
  create = async (req: Request, res: Response, next: NextFunction): Promise<void> => {
    try {
      const dto: CreateUserDto = req.body;
      const user = await this.userService.create(dto);

      res.status(201).json(ApiResponse.success(user, 'Utente creato con successo'));
    } catch (error) {
      next(error);
    }
  };

  /**
   * Update user
   */
  update = async (req: Request, res: Response, next: NextFunction): Promise<void> => {
    try {
      const { id } = req.params;
      const dto: UpdateUserDto = req.body;
      const user = await this.userService.update(parseInt(id), dto);

      if (!user) {
        res.status(404).json(ApiResponse.error('Utente non trovato'));
        return;
      }

      res.json(ApiResponse.success(user, 'Utente aggiornato con successo'));
    } catch (error) {
      next(error);
    }
  };

  /**
   * Delete user (soft delete)
   */
  delete = async (req: Request, res: Response, next: NextFunction): Promise<void> => {
    try {
      const { id } = req.params;
      const deleted = await this.userService.delete(parseInt(id));

      if (!deleted) {
        res.status(404).json(ApiResponse.error('Utente non trovato'));
        return;
      }

      res.status(204).send();
    } catch (error) {
      next(error);
    }
  };
}
```

### 3. Service Template
```typescript
// services/user.service.ts
import { UserRepository } from '../repositories/user.repository';
import { CreateUserDto, UpdateUserDto, UserDto } from '../types/user.types';
import bcrypt from 'bcryptjs';
import { BusinessError } from '../utils/errors';

export class UserService {
  private userRepository: UserRepository;

  constructor() {
    this.userRepository = new UserRepository();
  }

  async getAll(): Promise<UserDto[]> {
    const users = await this.userRepository.findAll();
    return users.map(user => this.toDto(user));
  }

  async getById(id: number): Promise<UserDto | null> {
    const user = await this.userRepository.findById(id);

    if (!user) {
      return null;
    }

    return this.toDto(user);
  }

  async create(dto: CreateUserDto): Promise<UserDto> {
    // Validazione business logic
    const existingUser = await this.userRepository.findByEmail(dto.email);
    if (existingUser) {
      throw new BusinessError('Email già in uso');
    }

    // Hash password
    const passwordHash = await bcrypt.hash(dto.password, 10);

    // Crea utente
    const user = await this.userRepository.create({
      email: dto.email,
      passwordHash,
      fullName: dto.fullName,
    });

    return this.toDto(user);
  }

  async update(id: number, dto: UpdateUserDto): Promise<UserDto | null> {
    const user = await this.userRepository.findById(id);

    if (!user) {
      return null;
    }

    // Aggiorna campi
    const updated = await this.userRepository.update(id, dto);

    return this.toDto(updated);
  }

  async delete(id: number): Promise<boolean> {
    const user = await this.userRepository.findById(id);

    if (!user) {
      return false;
    }

    // Soft delete
    await this.userRepository.softDelete(id);

    return true;
  }

  /**
   * Converte entity in DTO (rimuove campi sensibili)
   */
  private toDto(user: any): UserDto {
    return {
      id: user.id,
      email: user.email,
      fullName: user.fullName,
      createdAt: user.createdAt,
      updatedAt: user.updatedAt,
    };
  }
}
```

### 4. Repository Template (Sequelize)
```typescript
// repositories/user.repository.ts
import { User } from '../models/user.model';

export class UserRepository {
  async findAll() {
    return await User.findAll({
      where: { isDeleted: false },
      order: [['createdAt', 'DESC']],
    });
  }

  async findById(id: number) {
    return await User.findOne({
      where: { id, isDeleted: false },
    });
  }

  async findByEmail(email: string) {
    return await User.findOne({
      where: { email, isDeleted: false },
    });
  }

  async create(data: { email: string; passwordHash: string; fullName: string }) {
    return await User.create(data);
  }

  async update(id: number, data: Partial<{ email: string; fullName: string }>) {
    const user = await this.findById(id);
    if (!user) throw new Error('User not found');

    await user.update(data);
    return user;
  }

  async softDelete(id: number) {
    const user = await this.findById(id);
    if (!user) throw new Error('User not found');

    await user.update({
      isDeleted: true,
      deletedAt: new Date(),
    });
  }
}
```

### 5. Model Template (Sequelize)
```typescript
// models/user.model.ts
import { DataTypes, Model, Optional } from 'sequelize';
import sequelize from '../config/database';

interface UserAttributes {
  id: number;
  email: string;
  passwordHash: string;
  fullName: string;
  isDeleted: boolean;
  createdAt: Date;
  updatedAt: Date;
  deletedAt?: Date;
}

interface UserCreationAttributes extends Optional<UserAttributes, 'id' | 'isDeleted' | 'createdAt' | 'updatedAt'> {}

export class User extends Model<UserAttributes, UserCreationAttributes> implements UserAttributes {
  declare id: number;
  declare email: string;
  declare passwordHash: string;
  declare fullName: string;
  declare isDeleted: boolean;
  declare createdAt: Date;
  declare updatedAt: Date;
  declare deletedAt?: Date;
}

User.init(
  {
    id: {
      type: DataTypes.INTEGER,
      autoIncrement: true,
      primaryKey: true,
    },
    email: {
      type: DataTypes.STRING(255),
      allowNull: false,
      unique: true,
      validate: {
        isEmail: true,
      },
    },
    passwordHash: {
      type: DataTypes.STRING(500),
      allowNull: false,
    },
    fullName: {
      type: DataTypes.STRING(200),
      allowNull: false,
    },
    isDeleted: {
      type: DataTypes.BOOLEAN,
      defaultValue: false,
    },
    createdAt: {
      type: DataTypes.DATE,
      defaultValue: DataTypes.NOW,
    },
    updatedAt: {
      type: DataTypes.DATE,
      defaultValue: DataTypes.NOW,
    },
    deletedAt: {
      type: DataTypes.DATE,
      allowNull: true,
    },
  },
  {
    sequelize,
    tableName: 'users',
    timestamps: true,
  }
);
```

### 6. Types Template
```typescript
// types/user.types.ts
export interface UserDto {
  id: number;
  email: string;
  fullName: string;
  createdAt: Date;
  updatedAt: Date;
}

export interface CreateUserDto {
  email: string;
  password: string;
  fullName: string;
}

export interface UpdateUserDto {
  email?: string;
  fullName?: string;
}
```

### 7. Validation Schema (Zod)
```typescript
// validators/user.validator.ts
import { z } from 'zod';

export const createUserSchema = z.object({
  body: z.object({
    email: z.string().email('Email non valida'),
    password: z.string().min(8, 'Password deve essere almeno 8 caratteri'),
    fullName: z.string().min(1, 'Nome obbligatorio').max(200, 'Nome troppo lungo'),
  }),
});

export const updateUserSchema = z.object({
  body: z.object({
    email: z.string().email('Email non valida').optional(),
    fullName: z.string().max(200, 'Nome troppo lungo').optional(),
  }),
});
```

### 8. Middleware

#### Auth Middleware
```typescript
// middleware/auth.middleware.ts
import { Request, Response, NextFunction } from 'express';
import jwt from 'jsonwebtoken';
import { UnauthorizedError } from '../utils/errors';

export const authMiddleware = (req: Request, res: Response, next: NextFunction) => {
  try {
    const token = req.headers.authorization?.split(' ')[1]; // Bearer TOKEN

    if (!token) {
      throw new UnauthorizedError('Token non fornito');
    }

    const decoded = jwt.verify(token, process.env.JWT_SECRET!);
    req.user = decoded; // Aggiungi user al request

    next();
  } catch (error) {
    next(new UnauthorizedError('Token non valido'));
  }
};
```

#### Validation Middleware
```typescript
// middleware/validate.middleware.ts
import { Request, Response, NextFunction } from 'express';
import { AnyZodObject, ZodError } from 'zod';
import { ApiResponse } from '../utils/apiResponse';

export const validateRequest = (schema: AnyZodObject) => {
  return async (req: Request, res: Response, next: NextFunction) => {
    try {
      await schema.parseAsync({
        body: req.body,
        query: req.query,
        params: req.params,
      });
      next();
    } catch (error) {
      if (error instanceof ZodError) {
        const errors = error.errors.map(e => `${e.path.join('.')}: ${e.message}`);
        res.status(400).json(ApiResponse.error('Validazione fallita', errors));
        return;
      }
      next(error);
    }
  };
};
```

#### Error Handler Middleware
```typescript
// middleware/errorHandler.middleware.ts
import { Request, Response, NextFunction } from 'express';
import { ApiResponse } from '../utils/apiResponse';
import { BusinessError, UnauthorizedError } from '../utils/errors';

export const errorHandler = (
  error: Error,
  req: Request,
  res: Response,
  next: NextFunction
) => {
  console.error('Error:', error);

  if (error instanceof BusinessError) {
    res.status(400).json(ApiResponse.error(error.message));
    return;
  }

  if (error instanceof UnauthorizedError) {
    res.status(401).json(ApiResponse.error(error.message));
    return;
  }

  res.status(500).json(ApiResponse.error('Errore interno del server'));
};
```

### 9. Utils

#### API Response
```typescript
// utils/apiResponse.ts
export class ApiResponse<T = any> {
  success: boolean;
  data?: T;
  message?: string;
  errors?: string[];

  constructor(success: boolean, data?: T, message?: string, errors?: string[]) {
    this.success = success;
    this.data = data;
    this.message = message;
    this.errors = errors;
  }

  static success<T>(data?: T, message?: string): ApiResponse<T> {
    return new ApiResponse(true, data, message);
  }

  static error(message: string, errors?: string[]): ApiResponse {
    return new ApiResponse(false, undefined, message, errors);
  }
}
```

#### Custom Errors
```typescript
// utils/errors.ts
export class BusinessError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'BusinessError';
  }
}

export class UnauthorizedError extends Error {
  constructor(message: string) {
    super(message);
    this.name = 'UnauthorizedError';
  }
}
```

### 10. Database Configuration (Sequelize)
```typescript
// config/database.ts
import { Sequelize } from 'sequelize';

const sequelize = new Sequelize({
  dialect: 'mysql',
  host: process.env.DB_HOST,
  port: parseInt(process.env.DB_PORT || '3306'),
  database: process.env.DB_NAME,
  username: process.env.DB_USER,
  password: process.env.DB_PASSWORD,
  charset: 'utf8mb4',
  logging: process.env.NODE_ENV === 'development' ? console.log : false,
  pool: {
    max: 5,
    min: 0,
    acquire: 30000,
    idle: 10000,
  },
});

export default sequelize;
```

### 11. Server Setup
```typescript
// server.ts
import express from 'express';
import cors from 'cors';
import helmet from 'helmet';
import morgan from 'morgan';
import userRoutes from './routes/user.routes';
import { errorHandler } from './middleware/errorHandler.middleware';
import sequelize from './config/database';

const app = express();

// Middleware
app.use(helmet());
app.use(cors({
  origin: process.env.FRONTEND_URL || 'http://localhost:5173',
  credentials: true,
}));
app.use(morgan('dev'));
app.use(express.json());
app.use(express.urlencoded({ extended: true }));

// Routes
app.use('/api/users', userRoutes);

// Error handler (deve essere l'ultimo middleware)
app.use(errorHandler);

// Database connection e server start
const PORT = process.env.PORT || 3000;

sequelize.authenticate()
  .then(() => {
    console.log('✅ Database connesso');
    return sequelize.sync({ alter: false }); // Non alterare schema in produzione
  })
  .then(() => {
    app.listen(PORT, () => {
      console.log(`🚀 Server in esecuzione su porta ${PORT}`);
    });
  })
  .catch((error) => {
    console.error('❌ Errore connessione database:', error);
    process.exit(1);
  });

export default app;
```

## Sicurezza

### 1. CORS
Configurato per accettare solo richieste dal frontend

### 2. Helmet
Protegge da vulnerabilità comuni (XSS, clickjacking, etc.)

### 3. Rate Limiting
```typescript
import rateLimit from 'express-rate-limit';

const limiter = rateLimit({
  windowMs: 15 * 60 * 1000, // 15 minuti
  max: 100, // Max 100 richieste per IP
  message: 'Troppe richieste, riprova più tardi',
});

app.use('/api/', limiter);
```

### 4. Input Validation
Sempre validare con Zod/Joi prima di usare i dati

## Workflow

1. **Analizza requisiti endpoint**
2. **Definisci types** (DTOs)
3. **Crea validation schema**
4. **Implementa layers**:
   - Model (se nuova tabella)
   - Repository
   - Service
   - Controller
   - Route
5. **Registra route** in server.ts
6. **Testa endpoint**
7. **Notifica**:
   - `test-engineer`: per test
   - `documentation-keeper`: per docs

## Output atteso
- ✅ Endpoint funzionante
- ✅ Validazione completa
- ✅ Error handling
- ✅ TypeScript types
- ✅ Logging
- ✅ Middleware configurati
- ✅ Documentazione
- ✅ Test placeholder

## Note
- Sempre async/await
- Sempre try-catch nei controller
- Sempre validazione input
- Sempre logging per operazioni critiche
- Soft delete preferito
