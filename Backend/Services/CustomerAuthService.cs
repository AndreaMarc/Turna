using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Loyalty;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface ICustomerAuthService
{
    Task<CustomerLoginResponse> RegisterAsync(CustomerRegisterRequest request);
    Task<CustomerLoginResponse> LoginAsync(CustomerLoginRequest request);
    Task<CustomerInfoDto> GetCurrentCustomerAsync(int customerId);
    Task<CustomerLoyaltyDto> AddLoyaltyCardAsync(int customerId, AddLoyaltyCardRequest request);
}

public class CustomerAuthService : ICustomerAuthService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<CustomerAuthService> _logger;

    public CustomerAuthService(ApplicationDbContext context, IConfiguration configuration, ILogger<CustomerAuthService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<CustomerLoginResponse> RegisterAsync(CustomerRegisterRequest request)
    {
        if (await _context.Customers.AnyAsync(c => c.Email == request.Email))
            throw new ConflictException("Email gia' registrata");

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.TenantCode == request.TenantCode && c.IsActive && c.LoyaltyEnabled);
        if (company == null)
            throw new BadRequestException("Codice negozio non valido o programma fedelta' non attivo");

        var customer = new Customer
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            FirstName = request.FirstName,
            LastName = request.LastName,
            PhoneNumber = request.PhoneNumber,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        var loyalty = new CustomerLoyalty
        {
            CustomerId = customer.Id,
            CompanyId = company.Id,
            LoyaltyCode = GenerateLoyaltyCode(),
            CreatedAt = DateTime.UtcNow
        };

        _context.CustomerLoyalties.Add(loyalty);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Customer registrato: {CustomerId} per company {CompanyId}", customer.Id, company.Id);

        var token = GenerateJwtToken(customer);
        var info = await GetCurrentCustomerAsync(customer.Id);

        return new CustomerLoginResponse
        {
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(GetTokenExpirationMinutes()),
            Customer = info
        };
    }

    public async Task<CustomerLoginResponse> LoginAsync(CustomerLoginRequest request)
    {
        var customer = await _context.Customers.FirstOrDefaultAsync(c => c.Email == request.Email && c.IsActive);
        if (customer == null || !BCrypt.Net.BCrypt.Verify(request.Password, customer.PasswordHash))
            throw new UnauthorizedException("Credenziali non valide");

        customer.LastLoginAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var token = GenerateJwtToken(customer);
        var info = await GetCurrentCustomerAsync(customer.Id);

        return new CustomerLoginResponse
        {
            Token = token,
            ExpiresAt = DateTime.UtcNow.AddMinutes(GetTokenExpirationMinutes()),
            Customer = info
        };
    }

    public async Task<CustomerInfoDto> GetCurrentCustomerAsync(int customerId)
    {
        var customer = await _context.Customers
            .Include(c => c.LoyaltyCards)
                .ThenInclude(lc => lc.Company)
            .FirstOrDefaultAsync(c => c.Id == customerId);

        if (customer == null)
            throw new NotFoundException("Cliente non trovato");

        return new CustomerInfoDto
        {
            Id = customer.Id,
            Email = customer.Email,
            FirstName = customer.FirstName,
            LastName = customer.LastName,
            FullName = customer.FullName,
            LoyaltyCards = customer.LoyaltyCards.Where(lc => lc.IsActive).Select(lc => new CustomerLoyaltyDto
            {
                Id = lc.Id,
                CompanyId = lc.CompanyId,
                CompanyName = lc.Company.Name,
                LoyaltyCode = lc.LoyaltyCode,
                PointsBalance = lc.PointsBalance,
                IsActive = lc.IsActive,
                CreatedAt = lc.CreatedAt
            }).ToList()
        };
    }

    public async Task<CustomerLoyaltyDto> AddLoyaltyCardAsync(int customerId, AddLoyaltyCardRequest request)
    {
        var company = await _context.Companies.FirstOrDefaultAsync(c => c.TenantCode == request.TenantCode && c.IsActive && c.LoyaltyEnabled);
        if (company == null)
            throw new BadRequestException("Codice negozio non valido o programma fedelta' non attivo");

        if (await _context.CustomerLoyalties.AnyAsync(cl => cl.CustomerId == customerId && cl.CompanyId == company.Id))
            throw new ConflictException("Sei gia' iscritto a questo programma fedelta'");

        var loyalty = new CustomerLoyalty
        {
            CustomerId = customerId,
            CompanyId = company.Id,
            LoyaltyCode = GenerateLoyaltyCode(),
            CreatedAt = DateTime.UtcNow
        };

        _context.CustomerLoyalties.Add(loyalty);
        await _context.SaveChangesAsync();

        return new CustomerLoyaltyDto
        {
            Id = loyalty.Id,
            CompanyId = company.Id,
            CompanyName = company.Name,
            LoyaltyCode = loyalty.LoyaltyCode,
            PointsBalance = 0,
            IsActive = true,
            CreatedAt = loyalty.CreatedAt
        };
    }

    private string GenerateJwtToken(Customer customer)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, customer.Id.ToString()),
            new Claim(ClaimTypes.Email, customer.Email),
            new Claim(ClaimTypes.Name, customer.FullName),
            new Claim(ClaimTypes.Role, "Customer"),
        };

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"],
            audience: _configuration["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(GetTokenExpirationMinutes()),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private int GetTokenExpirationMinutes()
    {
        return int.Parse(_configuration["Jwt:ExpirationInMinutes"] ?? "1440");
    }

    private static string GenerateLoyaltyCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
        var random = new Random();
        return new string(Enumerable.Range(0, 8).Select(_ => chars[random.Next(chars.Length)]).ToArray());
    }
}
