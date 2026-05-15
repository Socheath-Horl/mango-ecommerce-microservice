using Mango.Services.CouponAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace Mango.Services.CouponAPI.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Coupon> Coupons { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Seed data for Coupons
            modelBuilder.Entity<Coupon>().HasData(
                new Coupon { CouponId = 1, CouponCode = "SAVE10", DiscountAmount = 10.0, MinAmount = 50 },
                new Coupon { CouponId = 2, CouponCode = "SAVE20", DiscountAmount = 20.0, MinAmount = 100 },
                new Coupon { CouponId = 3, CouponCode = "SAVE30", DiscountAmount = 30.0, MinAmount = 150 }
            );
        }
    }
}
