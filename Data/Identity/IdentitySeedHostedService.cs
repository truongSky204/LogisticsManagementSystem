namespace TransportLogisticsManagement.Data.Identity;

public sealed class IdentitySeedHostedService(
    IServiceScopeFactory scopeFactory,
    ILogger<IdentitySeedHostedService> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<IdentityDataSeeder>();

        await seeder.SeedAsync(cancellationToken);
        logger.LogInformation("Identity roles and configured administrator were seeded.");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
