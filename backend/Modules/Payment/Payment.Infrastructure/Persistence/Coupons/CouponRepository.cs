using Microsoft.EntityFrameworkCore;
using Payment.Application.Coupons;
using Payment.Domain.Coupons;

namespace Payment.Infrastructure.Persistence.Coupons;

internal sealed class CouponRepository : ICouponRepository
{
    private readonly PaymentDbContext _dbContext;

    public CouponRepository(PaymentDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    // Codes are stored in capital letters, so a code typed in small letters still finds its coupon.
    public Task<Coupon?> GetByCodeAsync(string code)
    {
        var upperCaseCode = code.ToUpperInvariant();
        return _dbContext.Coupons.FirstOrDefaultAsync(coupon => coupon.Code == upperCaseCode);
    }

    public void Add(Coupon coupon)
    {
        _dbContext.Coupons.Add(coupon);
    }
}
