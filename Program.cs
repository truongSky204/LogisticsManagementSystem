using TransportLogisticsManagement.Services.Dashboard;

var builder = WebApplication.CreateBuilder(args);

// Register application services.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<IDashboardService, MockDashboardService>();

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

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();
