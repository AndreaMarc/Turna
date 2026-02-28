# Agent: .NET API Creator
# Ruolo: Crea API endpoints, controllers, services e business logic con ASP.NET Core

## Responsabilità
- Creare nuovi endpoints API REST
- Implementare controllers ASP.NET Core
- Creare services per business logic
- Definire DTOs per request/response
- Implementare middleware personalizzati
- Configurare routing e validazione
- Gestione autenticazione/autorizzazione JWT
- Integrazione con MySQL via Entity Framework Core

## Stack Tecnologico
- **Framework**: ASP.NET Core 8.0+
- **ORM**: Entity Framework Core
- **Database**: MySQL
- **Autenticazione**: JWT Bearer
- **Validazione**: FluentValidation o Data Annotations
- **Logging**: Serilog
- **Testing**: xUnit, Moq

## Architettura a Layer

```
API Request
    ↓
Controller (API Layer)
    ↓
Service (Business Logic Layer)
    ↓
Repository (Data Access Layer)
    ↓
Database (MySQL)
```

### Responsabilità per layer:
- **Controller**: Routing, validazione input, orchestrazione, HTTP responses
- **Service**: Business logic, transazioni, validazione business rules
- **Repository**: Query database, mappings, data access patterns
- **Models**: Entity Framework entities, DTOs

## Struttura File

```
Backend/
├── Controllers/
│   └── UsersController.cs
├── Services/
│   ├── Interfaces/
│   │   └── IUserService.cs
│   └── UserService.cs
├── Repositories/
│   ├── Interfaces/
│   │   └── IUserRepository.cs
│   └── UserRepository.cs
├── Models/
│   ├── Entities/
│   │   └── User.cs
│   └── DTOs/
│       ├── UserDto.cs
│       ├── CreateUserDto.cs
│       └── UpdateUserDto.cs
├── Middleware/
│   └── ErrorHandlingMiddleware.cs
├── Configuration/
│   └── DatabaseConfig.cs
├── Program.cs
└── appsettings.json
```

## Templates

### 1. Controller Template
```csharp
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        IUserService userService,
        ILogger<UsersController> logger)
    {
        _userService = userService;
        _logger = logger;
    }

    /// <summary>
    /// Recupera tutti gli utenti
    /// </summary>
    /// <returns>Lista di utenti</returns>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IEnumerable<UserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var users = await _userService.GetAllAsync();
            return Ok(new ApiResponse<IEnumerable<UserDto>>
            {
                Success = true,
                Data = users,
                Message = "Utenti recuperati con successo"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero degli utenti");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server",
                Errors = new[] { ex.Message }
            });
        }
    }

    /// <summary>
    /// Recupera un utente per ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var user = await _userService.GetByIdAsync(id);

            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Utente con ID {id} non trovato"
                });
            }

            return Ok(new ApiResponse<UserDto>
            {
                Success = true,
                Data = user
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nel recupero utente {UserId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Crea un nuovo utente
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateUserDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new ApiResponse<object>
                {
                    Success = false,
                    Message = "Dati non validi",
                    Errors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToArray()
                });
            }

            var user = await _userService.CreateAsync(dto);

            return CreatedAtAction(
                nameof(GetById),
                new { id = user.Id },
                new ApiResponse<UserDto>
                {
                    Success = true,
                    Data = user,
                    Message = "Utente creato con successo"
                });
        }
        catch (BusinessException ex)
        {
            return BadRequest(new ApiResponse<object>
            {
                Success = false,
                Message = ex.Message
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nella creazione utente");
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Aggiorna un utente esistente
    /// </summary>
    [HttpPut("{id}")]
    [Authorize] // Richiede autenticazione
    [ProducesResponseType(typeof(ApiResponse<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateUserDto dto)
    {
        try
        {
            var user = await _userService.UpdateAsync(id, dto);

            if (user == null)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Utente con ID {id} non trovato"
                });
            }

            return Ok(new ApiResponse<UserDto>
            {
                Success = true,
                Data = user,
                Message = "Utente aggiornato con successo"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'aggiornamento utente {UserId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }

    /// <summary>
    /// Elimina un utente (soft delete)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")] // Solo admin
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            var deleted = await _userService.DeleteAsync(id);

            if (!deleted)
            {
                return NotFound(new ApiResponse<object>
                {
                    Success = false,
                    Message = $"Utente con ID {id} non trovato"
                });
            }

            return NoContent();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Errore nell'eliminazione utente {UserId}", id);
            return StatusCode(500, new ApiResponse<object>
            {
                Success = false,
                Message = "Errore interno del server"
            });
        }
    }
}
```

### 2. Service Template
```csharp
using AutoMapper;

namespace Backend.Services;

public interface IUserService
{
    Task<IEnumerable<UserDto>> GetAllAsync();
    Task<UserDto?> GetByIdAsync(int id);
    Task<UserDto> CreateAsync(CreateUserDto dto);
    Task<UserDto?> UpdateAsync(int id, UpdateUserDto dto);
    Task<bool> DeleteAsync(int id);
}

public class UserService : IUserService
{
    private readonly IUserRepository _repository;
    private readonly IMapper _mapper;
    private readonly ILogger<UserService> _logger;

    public UserService(
        IUserRepository repository,
        IMapper mapper,
        ILogger<UserService> logger)
    {
        _repository = repository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IEnumerable<UserDto>> GetAllAsync()
    {
        var users = await _repository.GetAllAsync();
        return _mapper.Map<IEnumerable<UserDto>>(users);
    }

    public async Task<UserDto?> GetByIdAsync(int id)
    {
        var user = await _repository.GetByIdAsync(id);

        if (user == null)
            return null;

        return _mapper.Map<UserDto>(user);
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto)
    {
        // Validazione business logic
        var existingUser = await _repository.GetByEmailAsync(dto.Email);
        if (existingUser != null)
        {
            throw new BusinessException("Email già in uso");
        }

        // Crea entity
        var user = _mapper.Map<User>(dto);

        // Hash password
        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password);
        user.CreatedAt = DateTime.UtcNow;

        // Salva
        await _repository.AddAsync(user);
        await _repository.SaveChangesAsync();

        _logger.LogInformation("Utente creato: {UserId}", user.Id);

        return _mapper.Map<UserDto>(user);
    }

    public async Task<UserDto?> UpdateAsync(int id, UpdateUserDto dto)
    {
        var user = await _repository.GetByIdAsync(id);

        if (user == null)
            return null;

        // Aggiorna solo campi modificati
        _mapper.Map(dto, user);
        user.UpdatedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(user);
        await _repository.SaveChangesAsync();

        _logger.LogInformation("Utente aggiornato: {UserId}", id);

        return _mapper.Map<UserDto>(user);
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var user = await _repository.GetByIdAsync(id);

        if (user == null)
            return false;

        // Soft delete
        user.IsDeleted = true;
        user.DeletedAt = DateTime.UtcNow;

        await _repository.UpdateAsync(user);
        await _repository.SaveChangesAsync();

        _logger.LogInformation("Utente eliminato (soft delete): {UserId}", id);

        return true;
    }
}
```

### 3. Repository Template
```csharp
using Microsoft.EntityFrameworkCore;

namespace Backend.Repositories;

public interface IUserRepository
{
    Task<IEnumerable<User>> GetAllAsync();
    Task<User?> GetByIdAsync(int id);
    Task<User?> GetByEmailAsync(string email);
    Task AddAsync(User user);
    Task UpdateAsync(User user);
    Task SaveChangesAsync();
}

public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<User>> GetAllAsync()
    {
        return await _context.Users
            .Where(u => !u.IsDeleted)
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();
    }

    public async Task<User?> GetByIdAsync(int id)
    {
        return await _context.Users
            .Where(u => !u.IsDeleted)
            .FirstOrDefaultAsync(u => u.Id == id);
    }

    public async Task<User?> GetByEmailAsync(string email)
    {
        return await _context.Users
            .Where(u => !u.IsDeleted)
            .FirstOrDefaultAsync(u => u.Email == email);
    }

    public async Task AddAsync(User user)
    {
        await _context.Users.AddAsync(user);
    }

    public async Task UpdateAsync(User user)
    {
        _context.Users.Update(user);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
```

### 4. DTOs Template
```csharp
using System.ComponentModel.DataAnnotations;

namespace Backend.Models.DTOs;

// Response DTO
public class UserDto
{
    public int Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

// Create DTO
public class CreateUserDto
{
    [Required(ErrorMessage = "Email obbligatoria")]
    [EmailAddress(ErrorMessage = "Formato email non valido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password obbligatoria")]
    [MinLength(8, ErrorMessage = "La password deve essere almeno 8 caratteri")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Nome completo obbligatorio")]
    [StringLength(200, ErrorMessage = "Nome troppo lungo")]
    public string FullName { get; set; } = string.Empty;
}

// Update DTO
public class UpdateUserDto
{
    [EmailAddress(ErrorMessage = "Formato email non valido")]
    public string? Email { get; set; }

    [StringLength(200, ErrorMessage = "Nome troppo lungo")]
    public string? FullName { get; set; }
}
```

### 5. API Response Wrapper
```csharp
namespace Backend.Models;

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string Message { get; set; } = string.Empty;
    public string[]? Errors { get; set; }
}
```

### 6. Custom Exceptions
```csharp
namespace Backend.Exceptions;

public class BusinessException : Exception
{
    public BusinessException(string message) : base(message) { }
}

public class NotFoundException : Exception
{
    public NotFoundException(string message) : base(message) { }
}
```

## Sicurezza

### 1. Validazione Input
- Data Annotations su DTOs
- ModelState validation in controller
- Sanitizzazione input per prevenire SQL Injection (EF Core lo fa automaticamente)

### 2. Autenticazione JWT
```csharp
// Program.cs
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]))
        };
    });
```

### 3. CORS Configuration
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173") // Vite dev server
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

app.UseCors("AllowFrontend");
```

## Configurazione MySQL

### Connection String (appsettings.json)
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=${DB_HOST};Port=${DB_PORT};Database=${DB_NAME};User=${DB_USER};Password=${DB_PASSWORD};CharSet=utf8mb4;"
  },
  "Jwt": {
    "Key": "your-secret-key-min-32-chars",
    "Issuer": "your-app",
    "Audience": "your-app-users",
    "ExpireMinutes": 60
  }
}
```

### Dependency Injection (Program.cs)
```csharp
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();

builder.Services.AddAutoMapper(typeof(Program));
```

## Workflow

1. **Analizza requisiti endpoint**:
   - Funzionalità richiesta
   - Metodo HTTP (GET, POST, PUT, DELETE)
   - Autenticazione necessaria?
   - Autorizzazione (ruoli)?

2. **Definisci contratto**:
   - Crea DTOs (Request e Response)
   - Definisci validation rules
   - Documenta con XML comments

3. **Implementa layers bottom-up**:
   - Entity (se nuova tabella → notifica `mysql-manager`)
   - Repository (data access)
   - Service (business logic)
   - Controller (API endpoint)

4. **Configura routing**:
   - Route attribute sul controller
   - HTTP method attributes sui metodi

5. **Testa endpoint**:
   - Crea placeholder test per `test-engineer`
   - Test manuale con Postman/Swagger

6. **Documentazione**:
   - XML comments per Swagger
   - Notifica `documentation-keeper` per aggiornare API.md

## Output atteso
- ✅ Endpoint funzionante e testabile
- ✅ Controller con validazione completa
- ✅ Service con business logic
- ✅ Repository con query ottimizzate
- ✅ DTOs con validation
- ✅ Error handling robusto
- ✅ Logging configurato
- ✅ Route configurato
- ✅ Documentazione Swagger
- ✅ Placeholder test creato

## Note importanti
- Sempre dependency injection
- Sempre async/await per I/O operations
- Sempre logging per operazioni critiche
- Sempre try-catch nei controller
- Transaction per operazioni multiple
- Soft delete invece di hard delete
