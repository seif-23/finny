using System.Text.Json;
using FinnyApp.Web.Models;

namespace FinnyApp.Web.Services
{
    public class JarTransferWebService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private const string SessionKeyPrefix = "ChildJars_";

        public JarTransferWebService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public List<JarItemViewModel> GetChildJars(int childId)
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            var key = $"{SessionKeyPrefix}{childId}";
            var json = session?.GetString(key);

            if (!string.IsNullOrEmpty(json))
            {
                var saved = JsonSerializer.Deserialize<List<JarItemViewModel>>(json);
                if (saved != null && saved.Count == 4)
                    return saved;
            }

            var defaultJars = new List<JarItemViewModel>
            {
                new() { Type = "Save",   DisplayName = "Save (الادخار)",    Icon = "🏦", ColorClass = "primary", Balance = 120, Percentage = 40 },
                new() { Type = "Spend",  DisplayName = "Spend (الإنفاق)",   Icon = "🛍️", ColorClass = "warning", Balance = 90,  Percentage = 30 },
                new() { Type = "Give",   DisplayName = "Give (العطاء)",     Icon = "🎁", ColorClass = "success", Balance = 30,  Percentage = 10 },
                new() { Type = "Invest", DisplayName = "Invest (الاستثمار)", Icon = "📈", ColorClass = "info",    Balance = 60,  Percentage = 20 }
            };

            SaveChildJars(childId, defaultJars);
            return defaultJars;
        }

        public (bool Succeeded, string Message) Transfer(int childId, string sourceType, string destType, decimal amount)
        {
            if (string.IsNullOrWhiteSpace(sourceType) || string.IsNullOrWhiteSpace(destType))
                return (false, "Please select both source and destination jars.");

            if (sourceType.Equals(destType, StringComparison.OrdinalIgnoreCase))
                return (false, "Source and destination jars must be different.");

            if (amount <= 0)
                return (false, "Transfer amount must be greater than zero.");

            var jars = GetChildJars(childId);
            var source = jars.FirstOrDefault(j => j.Type.Equals(sourceType, StringComparison.OrdinalIgnoreCase));
            var dest = jars.FirstOrDefault(j => j.Type.Equals(destType, StringComparison.OrdinalIgnoreCase));

            if (source == null || dest == null)
                return (false, "Selected jar was not found.");

            if (source.Balance < amount)
                return (false, $"Insufficient balance in {source.Type} jar (Available: {source.Balance} Finnies).");

            var oldSource = source.Balance;
            var oldDest = dest.Balance;

            source.Balance -= amount;
            dest.Balance += amount;

            SaveChildJars(childId, jars);

            return (true, $"Transferred {amount} Finnies from {source.Type} ({oldSource} → {source.Balance}) to {dest.Type} ({oldDest} → {dest.Balance}).");
        }

        private void SaveChildJars(int childId, List<JarItemViewModel> jars)
        {
            var session = _httpContextAccessor.HttpContext?.Session;
            if (session != null)
            {
                session.SetString($"{SessionKeyPrefix}{childId}", JsonSerializer.Serialize(jars));
            }
        }
    }
}