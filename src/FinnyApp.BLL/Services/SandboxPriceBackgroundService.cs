using FinnyApp.DAL.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FinnyApp.BLL.Services
{
    public class SandboxPriceBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly Random _random = new();

        public SandboxPriceBackgroundService(IServiceScopeFactory scopeFactory)
        {
            _scopeFactory = scopeFactory;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);

                await using var scope = _scopeFactory.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<DataContext>();
                var assets = await context.AssetTable.ToListAsync(stoppingToken);

                foreach (var asset in assets)
                {
                    var volatility = (double)Math.Clamp(asset.RiskLevel, 1m, 5m) * 0.003;
                    var change = 1 + ((_random.NextDouble() * 2 - 1) * volatility);
                    var newPrice = decimal.Round(asset.Price * (decimal)change, 2);
                    asset.Price = Math.Max(0.01m, newPrice);
                    context.AssetPriceHistoryTable.Add(new FinnyApp.DAL.Database.Entities.AssetPriceHistory
                    {
                        AssetID = asset.ID,
                        Asset = asset,
                        Price = asset.Price,
                        RecordedAt = DateTime.UtcNow
                    });
                }

                await context.SaveChangesAsync(stoppingToken);
            }
        }
    }
}
