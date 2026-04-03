using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Loyalty;
using Turna.Backend.Exceptions;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface IPointsService
{
    Task<CustomerLookupDto> LookupCustomerAsync(string loyaltyCode, int companyId);
    Task<CustomerLookupDto> LookupCustomerByCustomerIdAsync(int customerId, int companyId);
    Task<PointsTransactionDto> AssignPointsAsync(AssignPointsRequest request, int companyId, int? siteId, int processedByUserId);
    Task<PointsTransactionDto> DeductPointsAsync(DeductPointsRequest request, int companyId, int? siteId, int processedByUserId);
    Task<PagedResponse<PointsTransactionDto>> GetTransactionsAsync(int customerLoyaltyId, int page, int pageSize);
    Task<PrizeRedemptionDto> RedeemPrizeAsync(int customerId, RedeemPrizeRequest request);
}

public class PointsService : IPointsService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PointsService> _logger;

    public PointsService(ApplicationDbContext context, ILogger<PointsService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<CustomerLookupDto> LookupCustomerAsync(string loyaltyCode, int companyId)
    {
        var loyalty = await _context.CustomerLoyalties
            .Include(cl => cl.Customer)
            .FirstOrDefaultAsync(cl => cl.LoyaltyCode == loyaltyCode && cl.CompanyId == companyId && cl.IsActive);

        if (loyalty == null)
            throw new NotFoundException("Cliente non trovato con questo codice");

        return new CustomerLookupDto
        {
            CustomerId = loyalty.CustomerId,
            FullName = loyalty.Customer.FullName,
            Email = loyalty.Customer.Email,
            LoyaltyCode = loyalty.LoyaltyCode,
            PointsBalance = loyalty.PointsBalance,
            CustomerLoyaltyId = loyalty.Id
        };
    }

    public async Task<CustomerLookupDto> LookupCustomerByCustomerIdAsync(int customerId, int companyId)
    {
        var loyalty = await _context.CustomerLoyalties
            .Include(cl => cl.Customer)
            .FirstOrDefaultAsync(cl => cl.CustomerId == customerId && cl.CompanyId == companyId && cl.IsActive);

        if (loyalty == null)
            throw new NotFoundException("Tessera fedelta' non trovata per questa azienda");

        return new CustomerLookupDto
        {
            CustomerId = loyalty.CustomerId,
            FullName = loyalty.Customer.FullName,
            Email = loyalty.Customer.Email,
            LoyaltyCode = loyalty.LoyaltyCode,
            PointsBalance = loyalty.PointsBalance,
            CustomerLoyaltyId = loyalty.Id
        };
    }

    public async Task<PointsTransactionDto> AssignPointsAsync(AssignPointsRequest request, int companyId, int? siteId, int processedByUserId)
    {
        var loyalty = await _context.CustomerLoyalties
            .FirstOrDefaultAsync(cl => cl.LoyaltyCode == request.LoyaltyCode && cl.CompanyId == companyId && cl.IsActive);

        if (loyalty == null)
            throw new NotFoundException("Tessera fedelta' non trovata");

        var transaction = new PointsTransaction
        {
            CustomerLoyaltyId = loyalty.Id,
            SiteId = siteId,
            Points = request.Points,
            Type = TransactionType.Earned,
            Description = request.Description ?? "Punti assegnati",
            ProcessedByUserId = processedByUserId,
            CreatedAt = DateTime.UtcNow
        };

        loyalty.PointsBalance += request.Points;

        _context.PointsTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Assegnati {Points} punti a loyalty {LoyaltyId} da user {UserId}", request.Points, loyalty.Id, processedByUserId);

        return MapTransaction(transaction);
    }

    public async Task<PointsTransactionDto> DeductPointsAsync(DeductPointsRequest request, int companyId, int? siteId, int processedByUserId)
    {
        var loyalty = await _context.CustomerLoyalties
            .FirstOrDefaultAsync(cl => cl.LoyaltyCode == request.LoyaltyCode && cl.CompanyId == companyId && cl.IsActive);

        if (loyalty == null)
            throw new NotFoundException("Tessera fedelta' non trovata");

        if (loyalty.PointsBalance < request.Points)
            throw new BadRequestException($"Punti insufficienti. Saldo: {loyalty.PointsBalance}");

        var transaction = new PointsTransaction
        {
            CustomerLoyaltyId = loyalty.Id,
            SiteId = siteId,
            Points = -request.Points,
            Type = TransactionType.ManualAdjust,
            Description = request.Description ?? "Punti scalati",
            ProcessedByUserId = processedByUserId,
            CreatedAt = DateTime.UtcNow
        };

        loyalty.PointsBalance -= request.Points;

        _context.PointsTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Scalati {Points} punti da loyalty {LoyaltyId} da user {UserId}", request.Points, loyalty.Id, processedByUserId);

        return MapTransaction(transaction);
    }

    public async Task<PagedResponse<PointsTransactionDto>> GetTransactionsAsync(int customerLoyaltyId, int page, int pageSize)
    {
        var query = _context.PointsTransactions
            .Where(pt => pt.CustomerLoyaltyId == customerLoyaltyId)
            .OrderByDescending(pt => pt.CreatedAt);

        var totalCount = await query.CountAsync();
        var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

        var transactions = await query
            .Include(pt => pt.ProcessedByUser)
            .Include(pt => pt.Site)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(pt => new PointsTransactionDto
            {
                Id = pt.Id,
                Points = pt.Points,
                Type = pt.Type.ToString(),
                Description = pt.Description,
                ProcessedByName = pt.ProcessedByUser != null ? pt.ProcessedByUser.FullName : null,
                SiteName = pt.Site != null ? pt.Site.Name : null,
                CreatedAt = pt.CreatedAt
            })
            .ToListAsync();

        return new PagedResponse<PointsTransactionDto>
        {
            Success = true,
            Data = transactions,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount,
            TotalPages = totalPages
        };
    }

    public async Task<PrizeRedemptionDto> RedeemPrizeAsync(int customerId, RedeemPrizeRequest request)
    {
        var loyalty = await _context.CustomerLoyalties
            .FirstOrDefaultAsync(cl => cl.CustomerId == customerId && cl.CompanyId == request.CompanyId && cl.IsActive);

        if (loyalty == null)
            throw new NotFoundException("Tessera fedelta' non trovata per questa azienda");

        var prize = await _context.Prizes.FirstOrDefaultAsync(p => p.Id == request.PrizeId && p.CompanyId == request.CompanyId && p.IsActive);
        if (prize == null)
            throw new NotFoundException("Premio non trovato o non disponibile");

        if (loyalty.PointsBalance < prize.PointsCost)
            throw new BadRequestException($"Punti insufficienti. Servono {prize.PointsCost}, hai {loyalty.PointsBalance}");

        var redemption = new PrizeRedemption
        {
            CustomerLoyaltyId = loyalty.Id,
            PrizeId = prize.Id,
            PointsSpent = prize.PointsCost,
            Status = RedemptionStatus.Completed,
            CreatedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow
        };

        _context.PrizeRedemptions.Add(redemption);
        await _context.SaveChangesAsync();

        var transaction = new PointsTransaction
        {
            CustomerLoyaltyId = loyalty.Id,
            Points = -prize.PointsCost,
            Type = TransactionType.Redeemed,
            Description = $"Premio: {prize.Name}",
            PrizeRedemptionId = redemption.Id,
            CreatedAt = DateTime.UtcNow
        };

        loyalty.PointsBalance -= prize.PointsCost;

        _context.PointsTransactions.Add(transaction);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Cliente {CustomerId} ha riscattato premio {PrizeId} per {Points} punti", customerId, prize.Id, prize.PointsCost);

        return new PrizeRedemptionDto
        {
            Id = redemption.Id,
            PrizeName = prize.Name,
            PointsSpent = redemption.PointsSpent,
            Status = redemption.Status.ToString(),
            CreatedAt = redemption.CreatedAt,
            CompletedAt = redemption.CompletedAt
        };
    }

    private static PointsTransactionDto MapTransaction(PointsTransaction pt)
    {
        return new PointsTransactionDto
        {
            Id = pt.Id,
            Points = pt.Points,
            Type = pt.Type.ToString(),
            Description = pt.Description,
            CreatedAt = pt.CreatedAt
        };
    }
}
