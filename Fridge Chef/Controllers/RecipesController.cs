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
        private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        private IQueryable<Recipe> MyRecipes => db.Recipes.Where(r => r.OwnerId == UserId);

        public async Task<IActionResult> Index(string? q, int? minStars)
        {
            var query = MyRecipes;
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
            return View(new RecipeListViewModel { Query = q, MinStars = minStars, Recipes = recipes });
        }

        public IActionResult New() => View(new GenerateRecipeDto());

        [HttpPost]
        [EnableRateLimiting(RateLimits.Ai)]
        public async Task<IActionResult> New(GenerateRecipeDto form, CancellationToken ct)
        {
            if (!ModelState.IsValid) return View(form);

            List<GeneratedRecipeDto> made;
            try
            {
                made = await generator.GenerateAsync(form, ct);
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
                Minutes = m.Minutes,
                Ingredients = m.Ingredients,
                MissingIngredients = m.MissingIngredients,
                Steps = m.Steps,
                CreatedAt = now,
            }).ToList();
            db.Recipes.AddRange(recipes);
            await db.SaveChangesAsync(ct);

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

        [HttpPost]
        public async Task<IActionResult> Rate(int id, int stars)
        {
            if (stars is < 1 or > 5) return BadRequest();
            var updated = await MyRecipes.Where(r => r.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Stars, stars));
            return updated == 0 ? NotFound() : RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await MyRecipes.Where(r => r.Id == id).ExecuteDeleteAsync();
            return deleted == 0 ? NotFound() : RedirectToAction(nameof(Index));
        }

        // A search for "50%" should find "50%", not everything.
        public static string LikeEscape(string text) =>
            text.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
    }
}
