using Microsoft.EntityFrameworkCore;
using Payment.Application.PriceAlerts;
using Payment.Domain.PriceAlerts;

namespace Payment.Infrastructure.Persistence.PriceAlerts;

internal sealed class PriceAlertRepository : IPriceAlertRepository
{
    private readonly PaymentDbContext _dbContext;

    public PriceAlertRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<PriceAlert?> GetByIdAsync(Guid id)
    {
        return _dbContext.PriceAlerts.FirstOrDefaultAsync(alert => alert.Id == id);
    }

    public Task<int> CountActiveByUserAsync(Guid userId)
    {
        return _dbContext.PriceAlerts.CountAsync(alert => alert.UserId == userId && alert.TriggeredAt == null);
    }

    public Task<List<PriceAlert>> GetActiveAsync()
    {
        return _dbContext.PriceAlerts.Where(alert => alert.TriggeredAt == null).ToListAsync();
    }

    public void Add(PriceAlert alert)
    {
        _dbContext.PriceAlerts.Add(alert);
    }

    public void Remove(PriceAlert alert)
    {
        _dbContext.PriceAlerts.Remove(alert);
    }
}
