using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Constants;
using TransportLogisticsManagement.Data;
using TransportLogisticsManagement.Data.Identity;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Identity;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.AuditActors;
using TransportLogisticsManagement.Repositories.Customers;
using TransportLogisticsManagement.Repositories.Drivers;
using TransportLogisticsManagement.Repositories.Dashboard;
using TransportLogisticsManagement.Repositories.Expenses;
using TransportLogisticsManagement.Repositories.Fuel;
using TransportLogisticsManagement.Repositories.Maintenance;
using TransportLogisticsManagement.Repositories.Payments;
using TransportLogisticsManagement.Repositories.Reports;
using TransportLogisticsManagement.Repositories.Routes;
using TransportLogisticsManagement.Repositories.TransportOrders;
using TransportLogisticsManagement.Repositories.Trips;
using TransportLogisticsManagement.Repositories.Users;
using TransportLogisticsManagement.Repositories.Vehicles;
using TransportLogisticsManagement.Repositories.Warehouses;
using TransportLogisticsManagement.Services.Dashboard;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.Services.Customers;
using TransportLogisticsManagement.Services.Drivers;
using TransportLogisticsManagement.Services.Expenses;
using TransportLogisticsManagement.Services.Fuel;
using TransportLogisticsManagement.Services.Maintenance;
using TransportLogisticsManagement.Services.Payments;
using TransportLogisticsManagement.Services.Reports;
using TransportLogisticsManagement.Services.Routes;
using TransportLogisticsManagement.Services.TransportOrders;
using TransportLogisticsManagement.Services.Trips;
using TransportLogisticsManagement.Services.Users;
using TransportLogisticsManagement.Services.Vehicles;
using TransportLogisticsManagement.Services.Warehouses;

var builder = WebApplication.CreateBuilder(args);

// Register application services.
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException(
        "Connection string 'DefaultConnection' was not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Password.RequiredUniqueChars = 4;

        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedAccount = false;
    })
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<VietnameseIdentityErrorDescriber>();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.SlidingExpiration = true;
});
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
    options.ValidationInterval = TimeSpan.Zero);
builder.Services.Configure<IdentitySeedOptions>(
    builder.Configuration.GetSection(IdentitySeedOptions.SectionName));

builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>,
    ApplicationUserClaimsPrincipalFactory>();
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy(AuthorizationPolicies.ManageCustomers,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Dispatcher));
    options.AddPolicy(AuthorizationPolicies.ManageDrivers,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Dispatcher));
    options.AddPolicy(AuthorizationPolicies.ManageExpenses,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Accountant));
    options.AddPolicy(AuthorizationPolicies.ManageFuel,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Accountant));
    options.AddPolicy(AuthorizationPolicies.ManageMaintenance,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Dispatcher));
    options.AddPolicy(AuthorizationPolicies.ManagePayments,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Accountant));
    options.AddPolicy(AuthorizationPolicies.ViewReports,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Accountant));
    options.AddPolicy(AuthorizationPolicies.ManageRoutes,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Dispatcher));
    options.AddPolicy(AuthorizationPolicies.ManageTransportOrders,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Dispatcher));
    options.AddPolicy(AuthorizationPolicies.ManageTrips,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Dispatcher));
    options.AddPolicy(AuthorizationPolicies.ManageUsers,
        policy => policy.RequireRole(ApplicationRoles.Admin));
    options.AddPolicy(AuthorizationPolicies.ManageWarehouses,
        policy => policy.RequireRole(
            ApplicationRoles.Admin,
            ApplicationRoles.Warehouse));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "Có quá nhiều yêu cầu đăng nhập. Vui lòng thử lại sau.",
            cancellationToken);
    };
    options.AddPolicy("Login", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();
builder.Services.AddScoped<IVehicleService, VehicleService>();
builder.Services.AddScoped<IDashboardRepository, DashboardRepository>();
builder.Services.AddScoped<IDashboardService, DatabaseDashboardService>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IDriverRepository, DriverRepository>();
builder.Services.AddScoped<IDriverService, DriverService>();
builder.Services.AddScoped<IExpenseRepository, ExpenseRepository>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IFuelTransactionRepository, FuelTransactionRepository>();
builder.Services.AddScoped<IFuelTransactionService, FuelTransactionService>();
builder.Services.AddScoped<IMaintenanceRepository, MaintenanceRepository>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IReportRepository, ReportRepository>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<ITransportRouteRepository, TransportRouteRepository>();
builder.Services.AddScoped<ITransportRouteService, TransportRouteService>();
builder.Services.AddScoped<ITransportOrderRepository, TransportOrderRepository>();
builder.Services.AddScoped<ITransportOrderService, TransportOrderService>();
builder.Services.AddScoped<ITripRepository, TripRepository>();
builder.Services.AddScoped<ITripService, TripService>();
builder.Services.AddScoped<IWarehouseRepository, WarehouseRepository>();
builder.Services.AddScoped<IWarehouseService, WarehouseService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuditActorRepository, AuditActorRepository>();
builder.Services.AddScoped<IAuditActorService, AuditActorService>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IdentityDataSeeder>();
builder.Services.AddHostedService<IdentitySeedHostedService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
