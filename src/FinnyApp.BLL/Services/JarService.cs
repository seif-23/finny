using FinnyApp.BLL.Services.Interfaces;
using FinnyApp.DAL.Entities;
using FinnyApp.DAL.Repositories.Interfaces;

namespace FinnyApp.BLL.Services
{
    public class JarService : IJarService
    {
        private readonly IJarRepository jarRepo;

        public JarService(IJarRepository _jarRepo)
        {
            jarRepo = _jarRepo;
        }

        // The default split: 40 / 30 / 10 / 20
        public static List<Jar> CreateDefaultJars()
        {
            return new List<Jar>
            {
                new Jar { Type = JarType.Save, Percentage = 40 },
                new Jar { Type = JarType.Spend, Percentage = 30 },
                new Jar { Type = JarType.Give, Percentage = 10 },
                new Jar { Type = JarType.Invest, Percentage = 20 }
            };
        }

        // Also creates the jars for children who were added before this feature.
        public async Task<List<Jar>> GetChildJarsAsync(int childId)
        {
            if (!await jarRepo.ChildExistsAsync(childId))
            {
                return new List<Jar>();
            }

            var jars = await jarRepo.GetByChildIdAsync(childId);
            if (jars.Count == 4)
            {
                return jars;
            }

            foreach (var jar in CreateDefaultJars())
            {
                if (!jars.Any(j => j.Type == jar.Type))
                {
                    jar.ChildID = childId;
                    jarRepo.Add(jar);
                }
            }

            await jarRepo.SaveAsync();
            return await jarRepo.GetByChildIdAsync(childId);
        }
    }
}
