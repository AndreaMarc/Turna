using Microsoft.EntityFrameworkCore;
using Turna.Backend.Configuration;
using Turna.Backend.DTOs.Loyalty;
using Turna.Backend.Models;

namespace Turna.Backend.Services;

public interface IPrizeService
{
    Task<List<PrizeDto>> GetPrizesAsync(int companyId, bool activeOnly = true);
    Task<PrizeDto?> GetPrizeByIdAsync(int id);
    Task<PrizeDto> CreatePrizeAsync(CreatePrizeRequest request, int companyId);
    Task<PrizeDto?> UpdatePrizeAsync(int id, UpdatePrizeRequest request, int companyId);
    Task<bool> DeletePrizeAsync(int id, int companyId);
}

public class PrizeService : IPrizeService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PrizeService> _logger;

    public PrizeService(ApplicationDbContext context, ILogger<PrizeService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<PrizeDto>> GetPrizesAsync(int companyId, bool activeOnly = true)
    {
        var query = _context.Prizes.Where(p => p.CompanyId == companyId);

        if (activeOnly)
            query = query.Where(p => p.IsActive);

        return await query
            .OrderBy(p => p.SortOrder)
            .ThenBy(p => p.PointsCost)
            .Select(p => MapPrize(p))
            .ToListAsync();
    }

    public async Task<PrizeDto?> GetPrizeByIdAsync(int id)
    {
        var prize = await _context.Prizes.FindAsync(id);
        return prize == null ? null : MapPrize(prize);
    }

    public async Task<PrizeDto> CreatePrizeAsync(CreatePrizeRequest request, int companyId)
    {
        var prize = new Prize
        {
            CompanyId = companyId,
            Name = request.Name,
            Description = request.Description,
            PointsCost = request.PointsCost,
            ImageUrl = request.ImageUrl,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Prizes.Add(prize);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Premio creato: {PrizeId} per company {CompanyId}", prize.Id, companyId);

        return MapPrize(prize);
    }

    public async Task<PrizeDto?> UpdatePrizeAsync(int id, UpdatePrizeRequest request, int companyId)
    {
        var prize = await _context.Prizes.FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == companyId);
        if (prize == null)
            return null;

        if (request.Name != null) prize.Name = request.Name;
        if (request.Description != null) prize.Description = request.Description;
        if (request.PointsCost.HasValue) prize.PointsCost = request.PointsCost.Value;
        if (request.ImageUrl != null) prize.ImageUrl = request.ImageUrl;
        if (request.SortOrder.HasValue) prize.SortOrder = request.SortOrder.Value;
        if (request.IsActive.HasValue) prize.IsActive = request.IsActive.Value;

        prize.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return MapPrize(prize);
    }

    public async Task<bool> DeletePrizeAsync(int id, int companyId)
    {
        var prize = await _context.Prizes.FirstOrDefaultAsync(p => p.Id == id && p.CompanyId == companyId);
        if (prize == null)
            return false;

        prize.IsActive = false;
        prize.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        return true;
    }

    private static PrizeDto MapPrize(Prize p) => new()
    {
        Id = p.Id,
        CompanyId = p.CompanyId,
        Name = p.Name,
        Description = p.Description,
        PointsCost = p.PointsCost,
        ImageUrl = p.ImageUrl,
        SortOrder = p.SortOrder,
        IsActive = p.IsActive,
        CreatedAt = p.CreatedAt
    };
}
