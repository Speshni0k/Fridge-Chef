using System.Collections.Concurrent;
using Fridge_Chef.Controllers;
using Fridge_Chef.Data;
using Microsoft.EntityFrameworkCore;

namespace Fridge_Chef.Services
{
    // Gemini can take a minute, and without JavaScript a waiting form shows nothing. So the recipe is made here in the
    // background while the user sees a "Cooking…" page that reloads itself until the job is done.
    // shortcut: jobs live in memory, so a restart loses the ones in flight; fine for one Render instance, move them to
    // the database if the site ever runs on several.
    public class CookingService(IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, ILogger<CookingService> logger) : ICookingService
    {
        // How many recent titles the chef is told not to repeat.
        private const int AvoidCount = 15;

        // A finished job is kept this long, so its page can still redirect to the recipes.
        private static readonly TimeSpan KeepFor = TimeSpan.FromMinutes(15);

        private readonly ConcurrentDictionary<Guid, CookingJob> jobs = new();

        public Guid Start(string ownerId, GenerateRecipeDto form)
        {
            foreach (var old in jobs.Where(j => DateTime.UtcNow - j.Value.StartedAt > KeepFor)) jobs.TryRemove(old.Key, out _);

            var id = Guid.NewGuid();
            var job = new CookingJob { OwnerId = ownerId, Form = form };
            jobs[id] = job;
            _ = Task.Run(() => CookAsync(job, lifetime.ApplicationStopping));
            return id;
        }

        public CookingJob? Find(Guid id, string ownerId) =>
            jobs.TryGetValue(id, out var job) && job.OwnerId == ownerId ? job : null;

        private async Task CookAsync(CookingJob job, CancellationToken ct)
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var generator = scope.ServiceProvider.GetRequiredService<IRecipeService>();
                var mine = db.Recipes.Where(r => r.OwnerId == job.OwnerId);
                var form = job.Form;

                var avoid = await mine.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                    .Select(r => r.Title).Take(AvoidCount).ToListAsync(ct);
                var made = await generator.GenerateAsync(form, avoid.Distinct().ToList(), ct);

                var now = DateTime.UtcNow;
                var recipes = made.Select(m => new Recipe
                {
                    OwnerId = job.OwnerId,
                    Title = m.Title,
                    Summary = m.Summary,
                    FridgeInput = form.Ingredients.Trim(),
                    Servings = form.Servings,
                    MaxMinutes = form.MaxMinutes,
                    Minutes = m.Minutes,
                    Ingredients = m.Ingredients,
                    MissingIngredients = m.MissingIngredients,
                    Steps = m.Steps,
                    CreatedAt = now,
                }).ToList();
                db.Recipes.AddRange(recipes);
                await db.SaveChangesAsync(ct);
                await mine.Where(r => !r.IsFavorite).OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                    .Skip(RecipesController.HistoryLimit).ExecuteDeleteAsync(ct);

                job.RecipeIds = recipes.Select(r => r.Id).ToList();
            }
            catch (RecipeGenerationException ex)
            {
                job.Error = ex.Message;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Cooking failed");
                job.Error = "Something went wrong in the kitchen. Please try again.";
            }
        }
    }
}
