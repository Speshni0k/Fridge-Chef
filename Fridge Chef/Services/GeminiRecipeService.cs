using System.Text.Json.Nodes;
using Google.GenAI;
using Google.GenAI.Types;

namespace Fridge_Chef.Services
{
    // Asks Google Gemini for one recipe. The API key stays on the server ("Gemini:ApiKey" in secrets.json).
    public class GeminiRecipeService(IConfiguration config, ILogger<GeminiRecipeService> logger) : IRecipeService
    {
        // Both have a free tier on the Gemini API (free-tier prompts may be used by Google to improve its products).
        // The free tier is often overloaded, so the lighter model takes over when the main one is busy.
        public static readonly string[] Models = ["gemini-3.8-flash", "gemini-3.1-flash-lite"];

        // When the main model answers at all it can take a minute; after this the lighter model gets a turn.
        public static readonly TimeSpan MainModelTimeout = TimeSpan.FromSeconds(30);

        private static readonly JsonNode Schema = JsonNode.Parse(RecipePrompt.SchemaJson)!;

        private static readonly GenerateContentConfig Config = new()
        {
            SystemInstruction = new Content { Parts = [new Part { Text = RecipePrompt.System }] },
            ResponseMimeType = "application/json",
            ResponseJsonSchema = Schema,
            // A recipe doesn't need deep reasoning, and the user waits on the page.
            ThinkingConfig = new ThinkingConfig { ThinkingLevel = ThinkingLevel.Low },
        };

        public async Task<List<GeneratedRecipeDto>> GenerateAsync(GenerateRecipeDto request, IReadOnlyList<string> avoid, CancellationToken ct)
        {
            var apiKey = config["Gemini:ApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new RecipeGenerationException("The kitchen is closed: the site has no AI key set up yet.");

            using var client = new Client(apiKey: apiKey);

            for (var i = 0; i < Models.Length; i++)
            {
                var last = i == Models.Length - 1;
                using var turn = CancellationTokenSource.CreateLinkedTokenSource(ct);
                if (!last) turn.CancelAfter(MainModelTimeout);

                GenerateContentResponse response;
                try
                {
                    response = await client.Models.GenerateContentAsync(
                        model: Models[i], contents: RecipePrompt.UserMessage(request, avoid), config: Config, cancellationToken: turn.Token);
                }
                catch (Exception ex) when (IsBusy(ex) || ex is OperationCanceledException && turn.IsCancellationRequested && !ct.IsCancellationRequested)
                {
                    logger.LogWarning("Gemini model {Model} is busy: {Message}", Models[i], ex.Message);
                    if (!last) continue;
                    throw new RecipeGenerationException("The chef is busy right now. Try again in a minute.", ex);
                }
                catch (Exception ex) when (ex is ApiException or HttpRequestException or TaskCanceledException && !ct.IsCancellationRequested)
                {
                    logger.LogError(ex, "Gemini API call failed");
                    throw new RecipeGenerationException("The chef couldn't be reached. Try again later.", ex);
                }

                var json = response.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;
                if (string.IsNullOrWhiteSpace(json))
                    throw new RecipeGenerationException("The chef won't cook with that list. Try a different one.");

                return RecipeResponseParser.Parse(json, request.Count);
            }

            throw new InvalidOperationException("Unreachable: the loop returns or throws.");
        }

        // Out of quota (429) or overloaded (5xx): another model may still answer.
        private static bool IsBusy(Exception ex) => ex is ServerError || ex is ClientError { StatusCode: 429 };
    }
}
