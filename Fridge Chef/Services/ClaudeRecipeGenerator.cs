using System.Text.Json;
using Anthropic;
using Anthropic.Exceptions;
using Anthropic.Models.Messages;

namespace Fridge_Chef.Services
{
    // Asks Claude for one recipe. The API key stays on the server ("Anthropic:ApiKey" in secrets.json).
    public class ClaudeRecipeGenerator(IConfiguration config, ILogger<ClaudeRecipeGenerator> logger) : IRecipeGenerator
    {
        // Haiku is the cheapest current model and is plenty for one structured recipe.
        public const string Model = "claude-haiku-5-5";

        private static readonly Dictionary<string, JsonElement> Schema =
            JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(RecipePrompt.SchemaJson)!;

        public async Task<List<GeneratedRecipeDto>> GenerateAsync(GenerateRecipeDto request, CancellationToken ct)
        {
            var apiKey = config["Anthropic:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new RecipeGenerationException("The kitchen is closed: the site has no AI key set up yet.");

            AnthropicClient client = new() { ApiKey = apiKey, Timeout = TimeSpan.FromSeconds(90), MaxRetries = 1 };

            Message response;
            try
            {
                response = await client.Messages.Create(new MessageCreateParams
                {
                    Model = Model,
                    MaxTokens = 16000,
                    OutputConfig = new OutputConfig
                    {
                        // Medium is Haiku's default; set here so a model switch doesn't change it silently.
                        Effort = Effort.Medium,
                        Format = new JsonOutputFormat { Schema = Schema },
                    },
                    System = RecipePrompt.System,
                    Messages = [new UserMessageParam { Content = RecipePrompt.UserMessage(request) }],
                }, ct);
            }
            catch (AnthropicRateLimitException ex)
            {
                throw new RecipeGenerationException("The chef is busy right now. Try again in a minute.", ex);
            }
            catch (AnthropicApiException ex)
            {
                logger.LogError(ex, "Claude API call failed");
                throw new RecipeGenerationException("The chef couldn't be reached. Try again later.", ex);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
            {
                logger.LogError(ex, "Claude API call failed");
                throw new RecipeGenerationException("The chef couldn't be reached. Try again later.", ex);
            }

            if (response.StopReason == "refusal")
                throw new RecipeGenerationException("The chef won't cook with that list. Try a different one.");
            if (response.StopReason == "max_tokens")
                throw new RecipeGenerationException("The recipe came out too long. Try fewer ingredients.");

            var json = string.Concat(response.Content.Select(b => b.TryPickText(out var t) ? t.Text : ""));
            return RecipeResponseParser.Parse(json, request.Count);
        }
    }
}
