using Microsoft.EntityFrameworkCore;
using Payment.Application.PriceAlertManagement;
using Payment.Application.PriceAlerts;

namespace Payment.Infrastructure.Persistence.PriceAlerts;

internal sealed class PriceAlertReadRepository : IPriceAlertReadRepository
{
    private readonly PaymentDbContext _dbContext;

    public PriceAlertReadRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<PriceAlertDto>> GetByUserAsync(Guid userId)
    {
        return _dbContext.PriceAlerts
            .Where(alert => alert.UserId == userId)
            .Select(alert => new PriceAlertDto(alert.Id, alert.ProductEntityId, alert.ProductName, alert.TargetPrice, null, null, alert.TriggeredAt))
            .ToListAsync();
    }
}
