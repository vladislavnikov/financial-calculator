using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using FinancialCalculator.Data.Entities;

namespace FinancialCalculator.Data
{
    public class ApplicationDbContext : IdentityDbContext
    {
        /// Създава нов екземпляр на EF Core контекста за базата данни.
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<CalculationHistory> CalculationHistories => Set<CalculationHistory>();
        public DbSet<CalculationPreset> CalculationPresets => Set<CalculationPreset>();

        /// Конфигурира мапингите на ентититата и индексите/връзките в базата.
        /// Първо извиква базовата конфигурация на Identity, после добавя индекси и външни ключове за history/preset ентититата,
        /// за да осигури бързи потребителски заявки и коректно каскадно изтриване.
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<CalculationHistory>(b =>
            {
                b.HasIndex(x => new { x.UserId, x.CreatedUtc });
                b.HasOne<IdentityUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            builder.Entity<CalculationPreset>(b =>
            {
                b.HasIndex(x => new { x.UserId, x.Calculator, x.UpdatedUtc });
                b.HasOne<IdentityUser>()
                    .WithMany()
                    .HasForeignKey(x => x.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
