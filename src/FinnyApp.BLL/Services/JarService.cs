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

        public async Task<bool> UpdateChildJarsAsync(int childId, int save, int spend, int give, int invest)
        {
            if (save < 0 || spend < 0 || give < 0 || invest < 0 ||
                save + spend + give + invest != 100)
            {
                return false;
            }

            var jars = await GetChildJarsAsync(childId);

            if (jars.Count != 4)
            {
                return false;
            }

            jars.First(j => j.Type == JarType.Save).Percentage = save;
            jars.First(j => j.Type == JarType.Spend).Percentage = spend;
            jars.First(j => j.Type == JarType.Give).Percentage = give;
            jars.First(j => j.Type == JarType.Invest).Percentage = invest;

            await jarRepo.SaveAsync();

            return true;
        }
    }
}