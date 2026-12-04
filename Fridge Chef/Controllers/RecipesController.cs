using System.Security.Claims;
using Fridge_Chef.Data;
using Fridge_Chef.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Fridge_Chef.Controllers
{
    // Every query is filtered by the current user, so nobody can open someone else's recipe by changing the id.
    public class RecipesController(ApplicationDbContext db, IRecipeService generator) : Controller
    {
        // Caps per account, so one user can't fill the database: history drops its oldest unsaved recipes,
        // and My recipes stops taking more until the user removes some.
        public const int HistoryLimit = 100;
        public const int FavoritesLimit = 50;

        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        private IQueryable<Recipe> MyRecipes => db.Recipes.Where(r => r.OwnerId == UserId);

        // "My recipes": only the ones the user saved or rated.
        public Task<IActionResult> Index(string? q, int? minStars) => List(q, minStars, favoritesOnly: true);

        // Every recipe the chef ever made for this user.
        public Task<IActionResult> History(string? q, int? minStars) => List(q, minStars, favoritesOnly: false);

        private async Task<IActionResult> List(string? q, int? minStars, bool favoritesOnly)
        {
            var query = favoritesOnly ? MyRecipes.Where(r => r.IsFavorite) : MyRecipes;
            q = q?.Trim();
            if (!string.IsNullOrEmpty(q))
            {
                var pattern = "%" + LikeEscape(q) + "%";
                query = query.Where(r => EF.Functions.ILike(r.Title, pattern, "\\")
                                         || r.Ingredients.Any(i => EF.Functions.ILike(i, pattern, "\\")));
            }

            if (minStars is < 1 or > 5) minStars = null;
            if (minStars != null) query = query.Where(r => r.Stars >= minStars);

            var recipes = await query.OrderByDescending(r => r.CreatedAt).Take(200).ToListAsync();
            return View("Index", new RecipeListViewModel { Query = q, MinStars = minStars, IsHistory = !favoritesOnly, Recipes = recipes });
        }

        // How many recent titles the chef is told not to repeat.
        private const int AvoidCount = 15;

        // "Try this" examples on the Cook page fill the form through the query string, since there is no JavaScript.
        public async Task<IActionResult> New(string? ingredients)
        {
            ViewData["Recent"] = await RecentAsync(default);
            return View(new GenerateRecipeDto { Ingredients = ingredients?.Trim() is { Length: <= 1000 } i ? i : "" });
        }

        [HttpPost]
        [EnableRateLimiting(RateLimits.Ai)]
        public async Task<IActionResult> New(GenerateRecipeDto form, CancellationToken ct)
        {
            ViewData["Recent"] = await RecentAsync(ct);
            if (!ModelState.IsValid) return View(form);

            var avoid = await MyRecipes.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Select(r => r.Title).Take(AvoidCount).ToListAsync(ct);

            List<GeneratedRecipeDto> made;
            try
            {
                made = await generator.GenerateAsync(form, avoid.Distinct().ToList(), ct);
            }
            catch (RecipeGenerationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(form);
            }

            var now = DateTime.UtcNow;
            var recipes = made.Select(m => new Recipe
            {
                OwnerId = UserId,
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
            await MyRecipes.Where(r => !r.IsFavorite).OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id)
                .Skip(HistoryLimit).ExecuteDeleteAsync(ct);

            if (recipes.Count == 1) return RedirectToAction(nameof(Details), new { id = recipes[0].Id });
            return RedirectToAction(nameof(Made), new { ids = string.Join(",", recipes.Select(r => r.Id)) });
        }

        // The recipes from one "Cook something" press, side by side. Ids come from the URL, so only the user's own are shown.
        public async Task<IActionResult> Made(string? ids)
        {
            var wanted = (ids ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var id) ? id : 0).Where(id => id > 0)
                .Take(GenerateRecipeDto.MaxCount).ToList();
            var recipes = await MyRecipes.Where(r => wanted.Contains(r.Id)).OrderBy(r => r.Id).ToListAsync();
            if (recipes.Count == 0) return NotFound();
            if (recipes.Count == 1) return RedirectToAction(nameof(Details), new { id = recipes[0].Id });
            return View(recipes);
        }

        public async Task<IActionResult> Details(int id)
        {
            var recipe = await MyRecipes.FirstOrDefaultAsync(r => r.Id == id);
            return recipe == null ? NotFound() : View(recipe);
        }

        // Rating a recipe also keeps it in "My recipes".
        [HttpPost]
        public async Task<IActionResult> Rate(int id, int stars)
        {
            if (stars is < 1 or > 5) return BadRequest();
            var room = await FavoritesHaveRoomAsync();
            var updated = await MyRecipes.Where(r => r.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Stars, stars).SetProperty(r => r.IsFavorite, r => r.IsFavorite || room));
            if (!room && !await MyRecipes.AnyAsync(r => r.Id == id && r.IsFavorite)) TempData["Message"] = FullMessage;
            return updated == 0 ? NotFound() : RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Favorite(int id, bool on)
        {
            if (on && !await FavoritesHaveRoomAsync())
            {
                TempData["Message"] = FullMessage;
                return RedirectToAction(nameof(Details), new { id });
            }
            var updated = await MyRecipes.Where(r => r.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.IsFavorite, on));
            return updated == 0 ? NotFound() : RedirectToAction(nameof(Details), new { id });
        }

        private static readonly string FullMessage = $"My recipes is full ({FavoritesLimit}). Remove one you don't need, then try again.";

        // The last few recipes, shown beside the Cook form.
        private Task<List<Recipe>> RecentAsync(CancellationToken ct) =>
            MyRecipes.OrderByDescending(r => r.CreatedAt).ThenByDescending(r => r.Id).Take(5).ToListAsync(ct);

        private async Task<bool> FavoritesHaveRoomAsync() => await MyRecipes.CountAsync(r => r.IsFavorite) < FavoritesLimit;

        // A search for "50%" should find "50%", not everything.
        public static string LikeEscape(string text) =>
            text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
    }
}
