namespace Fridge_Chef.Tests
{
    public class RecipePromptTests
    {
        private static readonly GenerateRecipeDto Form = new() { Ingredients = "eggs, rice", Servings = 2, MaxMinutes = 20, Count = 1 };

        [Fact]
        public void No_avoid_block_when_nothing_to_avoid() =>
            Assert.DoesNotContain("<avoid>", RecipePrompt.UserMessage(Form, []));

        [Fact]
        public void Recent_titles_go_into_the_avoid_block()
        {
            var message = RecipePrompt.UserMessage(Form, ["Egg fried rice", "Omelette"]);
            Assert.Contains("<avoid>\nEgg fried rice\nOmelette\n</avoid>", message);
            Assert.EndsWith("</avoid>", message);
        }
    }
}
