using System.Globalization;
using FinancialCalculator.Data;
using FinancialCalculator.Data.Repositories;
using FinancialCalculator.Interfaces.IRepository;
using FinancialCalculator.Services;
using FinancialCalculator.Services.Email;
using FinancialCalculator.Services.Repository.Credit;
using FinancialCalculator.Services.Repository.History;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

namespace FinancialCalculator
{
    public class Program
    {
        /// Входна точка на приложението.
        /// Създава web host-а, регистрира услугите (EF Core, Identity, приложни услуги), конфигурира middleware,
        /// мапва маршрутите и стартира HTTP сървъра чрез Run().
 
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
            builder.Services.AddDbContext<ApplicationDbContext>(options =>
                options.UseNpgsql(connectionString));
            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services.AddDefaultIdentity<IdentityUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = true;
                    options.SignIn.RequireConfirmedEmail = true;
                })
                .AddEntityFrameworkStores<ApplicationDbContext>();
            builder.Services.AddTransient<IEmailSender, DevFileEmailSender>();
            builder.Services.AddScoped<CreditService>();
            builder.Services.AddScoped<LeasingService>();
            builder.Services.AddScoped<ILeasingRepository>(sp => sp.GetRequiredService<LeasingService>());
            builder.Services.AddScoped<RefinanceService>();
            builder.Services.AddScoped<IRefinanceRepository>(sp => sp.GetRequiredService<RefinanceService>());
            builder.Services.AddScoped<IHistoryService, HistoryService>();
            builder.Services.AddControllersWithViews();
            builder.Services.AddRazorPages();

            var app = builder.Build();

            var en = new CultureInfo("en-US"); // '.' decimal separator
            var localizationOptions = new RequestLocalizationOptions
            {
                DefaultRequestCulture = new RequestCulture(en),
                SupportedCultures = new List<CultureInfo> { en },
                SupportedUICultures = new List<CultureInfo> { en }
            };
            app.UseRequestLocalization(localizationOptions);

            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(
                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
            app.MapRazorPages();

            app.Run();
        }
    }
}
