using Bogus;
using Microsoft.EntityFrameworkCore;
using Turna.Backend.Models;
using BCrypt.Net;

namespace Turna.Backend.Configuration;

/// <summary>
/// Classe per popolare il database con dati di test realistici
/// </summary>
public class DatabaseSeeder
{
    private readonly ApplicationDbContext _context;
    private readonly List<User> _users = new();
    private readonly List<Company> _companies = new();
    private readonly List<Site> _sites = new();

    public DatabaseSeeder(ApplicationDbContext context)
    {
        _context = context;
        Randomizer.Seed = new Random(12345); // Seed fisso per risultati riproducibili
    }

    /// <summary>
    /// Esegue il seeding completo del database
    /// </summary>
    public async Task SeedAsync()
    {
        Console.WriteLine("🌱 Inizio seeding database Turna...\n");

        // Verifica se il database è già popolato
        if (await _context.Users.AnyAsync())
        {
            Console.WriteLine("⚠️  Il database contiene già dati. Vuoi procedere comunque? (potrebbe causare errori)");
            Console.WriteLine("   Usa 'dotnet ef database drop' per resettare il database.\n");
            return;
        }

        try
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            // Ordine di seeding (rispetta FK)
            await SeedUsersAsync();           // 1. Utenti (SuperAdmin, Owner standalone)
            await SeedCompaniesAsync();       // 2. Aziende (richiede Owner)
            await SeedSitesAsync();           // 3. Sedi (richiede Company e Manager)
            await UpdateUsersWithSites();     // 4. Aggiorna Users con SiteId
            await SeedShiftsAsync();          // 5. Turni (richiede Sites e Users)
            await SeedAvailabilitiesAsync();  // 6. Disponibilità (richiede Users)
            await SeedShiftRequestsAsync();   // 7. Richieste (richiede Shifts)
            await SeedNotificationsAsync();   // 8. Notifiche (richiede Users)

            await transaction.CommitAsync();

            Console.WriteLine("\n✅ Seeding completato con successo!");
            await PrintSummaryAsync();
            PrintCredentials();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"\n❌ Errore durante il seeding: {ex.Message}");
            Console.WriteLine($"   Stack trace: {ex.StackTrace}");
            throw;
        }
    }

    /// <summary>
    /// Step 1: Crea utenti demo per tutti i ruoli
    /// </summary>
    private async Task SeedUsersAsync()
    {
        Console.WriteLine("👥 Seeding utenti...");

        var passwordHash = BCrypt.Net.BCrypt.HashPassword("Demo123!");

        // 1. Super Admin
        var superAdmin = new User
        {
            Email = "admin@turna.com",
            PasswordHash = passwordHash,
            FirstName = "Super",
            LastName = "Admin",
            PhoneNumber = "+39 340 1234567",
            Role = UserRole.SuperAdmin,
            CompanyId = null,
            SiteId = null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddYears(-2),
            UpdatedAt = DateTime.UtcNow.AddYears(-2)
        };
        _users.Add(superAdmin);

        // 2-3. Owners (serviranno per le Companies)
        var ownerFaker = new Faker<User>("it")
            .RuleFor(u => u.Email, f => f.Internet.Email())
            .RuleFor(u => u.PasswordHash, _ => passwordHash)
            .RuleFor(u => u.FirstName, f => f.Name.FirstName())
            .RuleFor(u => u.LastName, f => f.Name.LastName())
            .RuleFor(u => u.PhoneNumber, f => f.Phone.PhoneNumber("+39 3## #######"))
            .RuleFor(u => u.Role, _ => UserRole.Owner)
            .RuleFor(u => u.CompanyId, _ => null) // Sarà assegnato dopo
            .RuleFor(u => u.SiteId, _ => null)
            .RuleFor(u => u.IsActive, _ => true)
            .RuleFor(u => u.CreatedAt, f => f.Date.Past(1))
            .RuleFor(u => u.UpdatedAt, (f, u) => u.CreatedAt);

        var owners = ownerFaker.Generate(3);
        _users.AddRange(owners);

        // 4-8. Managers (serviranno per le Sites)
        var managerFaker = new Faker<User>("it")
            .RuleFor(u => u.Email, f => f.Internet.Email())
            .RuleFor(u => u.PasswordHash, _ => passwordHash)
            .RuleFor(u => u.FirstName, f => f.Name.FirstName())
            .RuleFor(u => u.LastName, f => f.Name.LastName())
            .RuleFor(u => u.PhoneNumber, f => f.Phone.PhoneNumber("+39 3## #######"))
            .RuleFor(u => u.Role, _ => UserRole.Manager)
            .RuleFor(u => u.CompanyId, _ => null) // Sarà assegnato dopo
            .RuleFor(u => u.SiteId, _ => null)
            .RuleFor(u => u.IsActive, _ => true)
            .RuleFor(u => u.CreatedAt, f => f.Date.Past(1))
            .RuleFor(u => u.UpdatedAt, (f, u) => u.CreatedAt);

        var managers = managerFaker.Generate(5);
        _users.AddRange(managers);

        // 9-38. Employees (30 dipendenti)
        var employeeFaker = new Faker<User>("it")
            .RuleFor(u => u.Email, f => f.Internet.Email())
            .RuleFor(u => u.PasswordHash, _ => passwordHash)
            .RuleFor(u => u.FirstName, f => f.Name.FirstName())
            .RuleFor(u => u.LastName, f => f.Name.LastName())
            .RuleFor(u => u.PhoneNumber, f => f.Phone.PhoneNumber("+39 3## #######"))
            .RuleFor(u => u.Role, _ => UserRole.Employee)
            .RuleFor(u => u.CompanyId, _ => null) // Sarà assegnato dopo
            .RuleFor(u => u.SiteId, _ => null) // Sarà assegnato dopo
            .RuleFor(u => u.IsActive, f => f.Random.Bool(0.95f)) // 95% attivi
            .RuleFor(u => u.CreatedAt, f => f.Date.Past(1))
            .RuleFor(u => u.UpdatedAt, (f, u) => u.CreatedAt);

        var employees = employeeFaker.Generate(30);
        _users.AddRange(employees);

        await _context.Users.AddRangeAsync(_users);
        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Creati {_users.Count} utenti");
        Console.WriteLine($"     - 1 SuperAdmin");
        Console.WriteLine($"     - {owners.Count} Owners");
        Console.WriteLine($"     - {managers.Count} Managers");
        Console.WriteLine($"     - {employees.Count} Employees");
    }

    /// <summary>
    /// Step 2: Crea aziende
    /// </summary>
    private async Task SeedCompaniesAsync()
    {
        Console.WriteLine("🏢 Seeding aziende...");

        var owners = _users.Where(u => u.Role == UserRole.Owner).ToList();

        var companyFaker = new Faker<Company>("it")
            .RuleFor(c => c.Name, f => f.Company.CompanyName())
            .RuleFor(c => c.Type, f => f.PickRandom<CompanyType>())
            .RuleFor(c => c.OwnerId, (f, c) => owners[_companies.Count % owners.Count].Id)
            .RuleFor(c => c.VatNumber, f => $"IT{f.Random.Long(10000000000, 99999999999)}")
            .RuleFor(c => c.Address, f => f.Address.StreetAddress())
            .RuleFor(c => c.City, f => f.Address.City())
            .RuleFor(c => c.Country, _ => "Italy")
            .RuleFor(c => c.SubscriptionPlan, f => f.PickRandom<SubscriptionPlan>())
            .RuleFor(c => c.SubscriptionExpiresAt, f => f.Date.Future(2))
            .RuleFor(c => c.IsActive, _ => true)
            .RuleFor(c => c.CreatedAt, f => f.Date.Past(1))
            .RuleFor(c => c.UpdatedAt, (f, c) => c.CreatedAt);

        _companies.AddRange(companyFaker.Generate(3));

        await _context.Companies.AddRangeAsync(_companies);
        await _context.SaveChangesAsync();

        // Aggiorna CompanyId degli owners
        for (int i = 0; i < _companies.Count && i < owners.Count; i++)
        {
            owners[i].CompanyId = _companies[i].Id;
        }
        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Create {_companies.Count} aziende");
    }

    /// <summary>
    /// Step 3: Crea sedi
    /// </summary>
    private async Task SeedSitesAsync()
    {
        Console.WriteLine("📍 Seeding sedi...");

        var managers = _users.Where(u => u.Role == UserRole.Manager).ToList();
        var managerIndex = 0;

        foreach (var company in _companies)
        {
            var siteFaker = new Faker<Site>("it")
                .RuleFor(s => s.CompanyId, _ => company.Id)
                .RuleFor(s => s.Name, f => $"{company.Name} - {f.Address.City()}")
                .RuleFor(s => s.Address, f => f.Address.StreetAddress())
                .RuleFor(s => s.City, f => f.Address.City())
                .RuleFor(s => s.PostalCode, f => f.Address.ZipCode())
                .RuleFor(s => s.PhoneNumber, f => f.Phone.PhoneNumber("+39 0## #######"))
                .RuleFor(s => s.ManagerId, _ =>
                {
                    var manager = managers[managerIndex % managers.Count];
                    manager.CompanyId = company.Id; // Assegna manager alla company
                    managerIndex++;
                    return manager.Id;
                })
                .RuleFor(s => s.OpeningHours, _ => System.Text.Json.JsonSerializer.Serialize(new
                {
                    monday = new { open = "08:00", close = "22:00" },
                    tuesday = new { open = "08:00", close = "22:00" },
                    wednesday = new { open = "08:00", close = "22:00" },
                    thursday = new { open = "08:00", close = "22:00" },
                    friday = new { open = "08:00", close = "23:00" },
                    saturday = new { open = "10:00", close = "23:00" },
                    sunday = new { open = "10:00", close = "22:00" }
                }))
                .RuleFor(s => s.IsActive, _ => true)
                .RuleFor(s => s.CreatedAt, f => f.Date.Past(1))
                .RuleFor(s => s.UpdatedAt, (f, s) => s.CreatedAt);

            var sites = siteFaker.Generate(2); // 2 sedi per azienda
            _sites.AddRange(sites);
        }

        await _context.Sites.AddRangeAsync(_sites);
        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Create {_sites.Count} sedi ({_sites.Count / _companies.Count} per azienda)");
    }

    /// <summary>
    /// Step 4: Aggiorna dipendenti con CompanyId e SiteId
    /// </summary>
    private async Task UpdateUsersWithSites()
    {
        Console.WriteLine("🔗 Assegnazione dipendenti alle sedi...");

        var employees = _users.Where(u => u.Role == UserRole.Employee).ToList();
        var faker = new Faker();

        foreach (var employee in employees)
        {
            var randomSite = faker.PickRandom(_sites);
            employee.CompanyId = randomSite.CompanyId;
            employee.SiteId = randomSite.Id;
        }

        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Assegnati {employees.Count} dipendenti alle sedi");
    }

    /// <summary>
    /// Step 5: Crea turni
    /// </summary>
    private async Task SeedShiftsAsync()
    {
        Console.WriteLine("📅 Seeding turni...");

        var roles = new[] { "Cameriere", "Cuoco", "Barista", "Cassiere", "Aiuto cucina", "Lavapiatti" };
        var faker = new Faker();
        var shifts = new List<Shift>();

        foreach (var site in _sites)
        {
            var siteEmployees = _users
                .Where(u => u.SiteId == site.Id && u.Role == UserRole.Employee)
                .ToList();

            var manager = _users.FirstOrDefault(u => u.Id == site.ManagerId);

            if (!siteEmployees.Any() || manager == null) continue;

            // Crea turni per i prossimi 30 giorni
            for (int day = -7; day < 30; day++)
            {
                var date = DateTime.Today.AddDays(day);

                // Turno mattina (8-16)
                var morningShifts = faker.Random.Int(2, 4);
                for (int i = 0; i < morningShifts && i < siteEmployees.Count; i++)
                {
                    shifts.Add(new Shift
                    {
                        SiteId = site.Id,
                        EmployeeId = siteEmployees[i].Id,
                        Role = faker.PickRandom(roles),
                        StartTime = date.AddHours(8),
                        EndTime = date.AddHours(16),
                        Status = day < 0 ? ShiftStatus.Completed : ShiftStatus.Scheduled,
                        ActualStartTime = day < 0 ? date.AddHours(8).AddMinutes(faker.Random.Int(-10, 10)) : null,
                        ActualEndTime = day < 0 ? date.AddHours(16).AddMinutes(faker.Random.Int(-15, 15)) : null,
                        Notes = faker.Random.Bool(0.2f) ? faker.Lorem.Sentence() : null,
                        CreatedBy = manager.Id,
                        CreatedAt = date.AddDays(-3),
                        UpdatedAt = date.AddDays(-3)
                    });
                }

                // Turno sera (16-23)
                var eveningShifts = faker.Random.Int(3, 5);
                for (int i = 0; i < eveningShifts && i < siteEmployees.Count; i++)
                {
                    var employeeIndex = (i + morningShifts) % siteEmployees.Count;
                    shifts.Add(new Shift
                    {
                        SiteId = site.Id,
                        EmployeeId = siteEmployees[employeeIndex].Id,
                        Role = faker.PickRandom(roles),
                        StartTime = date.AddHours(16),
                        EndTime = date.AddHours(23),
                        Status = day < 0 ? ShiftStatus.Completed : ShiftStatus.Scheduled,
                        ActualStartTime = day < 0 ? date.AddHours(16).AddMinutes(faker.Random.Int(-10, 10)) : null,
                        ActualEndTime = day < 0 ? date.AddHours(23).AddMinutes(faker.Random.Int(-15, 15)) : null,
                        Notes = faker.Random.Bool(0.15f) ? faker.Lorem.Sentence() : null,
                        CreatedBy = manager.Id,
                        CreatedAt = date.AddDays(-3),
                        UpdatedAt = date.AddDays(-3)
                    });
                }
            }
        }

        await _context.Shifts.AddRangeAsync(shifts);
        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Creati {shifts.Count} turni");
    }

    /// <summary>
    /// Step 6: Crea disponibilità dipendenti
    /// </summary>
    private async Task SeedAvailabilitiesAsync()
    {
        Console.WriteLine("⏰ Seeding disponibilità...");

        var employees = _users.Where(u => u.Role == UserRole.Employee && u.IsActive).ToList();
        var availabilities = new List<Availability>();
        var faker = new Faker();

        foreach (var employee in employees.Take(15)) // Solo per alcuni dipendenti
        {
            // Disponibilità per ogni giorno della settimana
            for (int day = 0; day < 7; day++)
            {
                // 80% disponibili, 20% indisponibili
                var isAvailable = faker.Random.Bool(0.8f);

                availabilities.Add(new Availability
                {
                    EmployeeId = employee.Id,
                    DayOfWeek = day,
                    StartTime = new TimeSpan(8, 0, 0),
                    EndTime = new TimeSpan(23, 0, 0),
                    IsAvailable = isAvailable,
                    Notes = !isAvailable ? "Non disponibile" : null,
                    CreatedAt = DateTime.UtcNow.AddDays(-30),
                    UpdatedAt = DateTime.UtcNow.AddDays(-30)
                });
            }
        }

        await _context.Availabilities.AddRangeAsync(availabilities);
        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Create {availabilities.Count} disponibilità");
    }

    /// <summary>
    /// Step 7: Crea richieste (ferie, scambi, ecc.)
    /// </summary>
    private async Task SeedShiftRequestsAsync()
    {
        Console.WriteLine("📝 Seeding richieste...");

        var employees = _users.Where(u => u.Role == UserRole.Employee).ToList();
        var managers = _users.Where(u => u.Role == UserRole.Manager).ToList();
        var shifts = await _context.Shifts.Where(s => s.Status == ShiftStatus.Scheduled).Take(20).ToListAsync();

        var faker = new Faker();
        var requests = new List<ShiftRequest>();

        // Richieste di ferie (Leave)
        for (int i = 0; i < 10; i++)
        {
            var employee = faker.PickRandom(employees);
            var isPending = faker.Random.Bool(0.4f);

            requests.Add(new ShiftRequest
            {
                EmployeeId = employee.Id,
                Type = RequestType.Leave,
                Status = isPending ? RequestStatus.Pending : faker.PickRandom(RequestStatus.Approved, RequestStatus.Rejected),
                RequestedDateStart = faker.Date.Future(1),
                RequestedDateEnd = faker.Date.Future(1).AddDays(faker.Random.Int(1, 7)),
                Reason = "Ferie",
                ApprovedBy = !isPending ? faker.PickRandom(managers).Id : null,
                ApprovedAt = !isPending ? DateTime.UtcNow.AddDays(-faker.Random.Int(1, 5)) : null,
                RejectionReason = !isPending && faker.Random.Bool(0.3f) ? "Periodo troppo occupato" : null,
                CreatedAt = DateTime.UtcNow.AddDays(-faker.Random.Int(1, 10)),
                UpdatedAt = DateTime.UtcNow.AddDays(-faker.Random.Int(0, 5))
            });
        }

        // Richieste di scambio turno (SwapShift)
        for (int i = 0; i < 5 && i < shifts.Count; i++)
        {
            var shift = shifts[i];
            var swapWith = faker.PickRandom(employees.Where(e => e.Id != shift.EmployeeId).ToList());

            requests.Add(new ShiftRequest
            {
                EmployeeId = shift.EmployeeId ?? employees.First().Id,
                ShiftId = shift.Id,
                Type = RequestType.SwapShift,
                Status = RequestStatus.Pending,
                RequestedDateStart = shift.StartTime.Date,
                SwapWithEmployeeId = swapWith.Id,
                Reason = "Impegno personale",
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                UpdatedAt = DateTime.UtcNow.AddDays(-2)
            });
        }

        await _context.ShiftRequests.AddRangeAsync(requests);
        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Create {requests.Count} richieste");
    }

    /// <summary>
    /// Step 8: Crea notifiche
    /// </summary>
    private async Task SeedNotificationsAsync()
    {
        Console.WriteLine("🔔 Seeding notifiche...");

        var employees = _users.Where(u => u.Role == UserRole.Employee).Take(10).ToList();
        var faker = new Faker();
        var notifications = new List<Notification>();

        foreach (var employee in employees)
        {
            // 3-5 notifiche per dipendente
            var notifCount = faker.Random.Int(3, 5);

            for (int i = 0; i < notifCount; i++)
            {
                var type = faker.PickRandom<NotificationType>();
                var isRead = faker.Random.Bool(0.6f); // 60% lette

                notifications.Add(new Notification
                {
                    UserId = employee.Id,
                    Type = type,
                    Title = GetNotificationTitle(type),
                    Message = GetNotificationMessage(type, employee.FirstName),
                    RelatedEntityType = type == NotificationType.ShiftAssigned ? "Shift" : null,
                    RelatedEntityId = type == NotificationType.ShiftAssigned ? faker.Random.Int(1, 100) : null,
                    IsRead = isRead,
                    ReadAt = isRead ? DateTime.UtcNow.AddDays(-faker.Random.Int(0, 3)) : null,
                    SentAt = DateTime.UtcNow.AddDays(-faker.Random.Int(1, 10))
                });
            }
        }

        await _context.Notifications.AddRangeAsync(notifications);
        await _context.SaveChangesAsync();

        Console.WriteLine($"   ✓ Create {notifications.Count} notifiche");
    }

    private string GetNotificationTitle(NotificationType type) => type switch
    {
        NotificationType.ShiftAssigned => "Nuovo turno assegnato",
        NotificationType.ShiftChanged => "Turno modificato",
        NotificationType.ShiftCancelled => "Turno cancellato",
        NotificationType.RequestApproved => "Richiesta approvata",
        NotificationType.RequestRejected => "Richiesta rifiutata",
        NotificationType.SwapRequest => "Richiesta scambio turno",
        NotificationType.Reminder => "Promemoria turno",
        NotificationType.Announcement => "Comunicazione importante",
        _ => "Notifica"
    };

    private string GetNotificationMessage(NotificationType type, string firstName) => type switch
    {
        NotificationType.ShiftAssigned => $"Ciao {firstName}, ti è stato assegnato un nuovo turno.",
        NotificationType.ShiftChanged => "Il tuo turno è stato modificato. Controlla i dettagli.",
        NotificationType.ShiftCancelled => "Il turno programmato è stato cancellato.",
        NotificationType.RequestApproved => "La tua richiesta è stata approvata!",
        NotificationType.RequestRejected => "La tua richiesta è stata rifiutata.",
        NotificationType.SwapRequest => "Un collega vuole scambiare turno con te.",
        NotificationType.Reminder => "Ricorda che hai un turno tra 2 ore.",
        NotificationType.Announcement => "Nuova comunicazione dalla direzione.",
        _ => "Hai una nuova notifica."
    };

    private async Task PrintSummaryAsync()
    {
        var usersCount = await _context.Users.CountAsync();
        var companiesCount = await _context.Companies.CountAsync();
        var sitesCount = await _context.Sites.CountAsync();
        var shiftsCount = await _context.Shifts.CountAsync();
        var requestsCount = await _context.ShiftRequests.CountAsync();
        var notificationsCount = await _context.Notifications.CountAsync();
        var availabilitiesCount = await _context.Availabilities.CountAsync();

        Console.WriteLine("\n📊 Riepilogo Database:");
        Console.WriteLine($"   • Utenti: {usersCount}");
        Console.WriteLine($"   • Aziende: {companiesCount}");
        Console.WriteLine($"   • Sedi: {sitesCount}");
        Console.WriteLine($"   • Turni: {shiftsCount}");
        Console.WriteLine($"   • Richieste: {requestsCount}");
        Console.WriteLine($"   • Notifiche: {notificationsCount}");
        Console.WriteLine($"   • Disponibilità: {availabilitiesCount}");
    }

    private void PrintCredentials()
    {
        Console.WriteLine("\n🔑 Credenziali Demo:");
        Console.WriteLine("   ┌─────────────────────────────────────────────────────┐");
        Console.WriteLine("   │ Tutti gli utenti hanno password: Demo123!          │");
        Console.WriteLine("   ├─────────────────────────────────────────────────────┤");
        Console.WriteLine($"   │ SuperAdmin: admin@turna.com                         │");

        var owners = _users.Where(u => u.Role == UserRole.Owner).Take(2).ToList();
        if (owners.Any())
        {
            Console.WriteLine($"   │ Owner:      {owners[0].Email.PadRight(40)}│");
        }

        var managers = _users.Where(u => u.Role == UserRole.Manager).Take(2).ToList();
        if (managers.Any())
        {
            Console.WriteLine($"   │ Manager:    {managers[0].Email.PadRight(40)}│");
        }

        var employees = _users.Where(u => u.Role == UserRole.Employee).Take(2).ToList();
        if (employees.Any())
        {
            Console.WriteLine($"   │ Employee:   {employees[0].Email.PadRight(40)}│");
        }

        Console.WriteLine("   └─────────────────────────────────────────────────────┘");
    }
}
