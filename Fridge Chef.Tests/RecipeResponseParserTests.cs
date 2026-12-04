namespace Fridge_Chef.Tests
{
    public class RecipeResponseParserTests
    {
        private const string Good = """
            {"recipes":[{"title":"  Egg fried rice ","summary":"Quick.","minutes":15,
             "ingredients":["2 eggs","1 cup rice",""],"missingIngredients":[],"steps":["Fry.","Serve."]}]}
            """;

        private static string Recipe(string title, int steps = 1) =>
            $$"""{"title":"{{title}}","summary":"","minutes":10,"ingredients":[],"missingIngredients":[],"steps":[{{string.Join(",", Enumerable.Repeat("\"Cook.\"", steps))}}]}""";

        [Fact]
        public void Parses_and_trims_a_good_answer()
        {
            var r = Assert.Single(RecipeResponseParser.Parse(Good, 1));

            Assert.Equal("Egg fried rice", r.Title);
            Assert.Equal(15, r.Minutes);
            Assert.Equal(["2 eggs", "1 cup rice"], r.Ingredients);
            Assert.Equal(2, r.Steps.Count);
        }

        [Fact]
        public void Keeps_several_recipes_in_order()
        {
            var json = $$"""{"recipes":[{{Recipe("Crepes")}},{{Recipe("Cookies")}}]}""";

            var list = RecipeResponseParser.Parse(json, 3);

            Assert.Equal(["Crepes", "Cookies"], list.Select(r => r.Title));
        }

        [Fact]
        public void Never_keeps_more_than_asked()
        {
            var json = $$"""{"recipes":[{{Recipe("A")}},{{Recipe("B")}},{{Recipe("C")}},{{Recipe("D")}}]}""";

            Assert.Equal(2, RecipeResponseParser.Parse(json, 2).Count);
        }

        [Fact]
        public void Drops_broken_recipes_but_keeps_good_ones()
        {
            var json = $$"""{"recipes":[{{Recipe("", 1)}},{{Recipe("No steps", 0)}},{{Recipe("Pancakes")}}]}""";

            var r = Assert.Single(RecipeResponseParser.Parse(json, 3));
            Assert.Equal("Pancakes", r.Title);
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("null")]
        [InlineData("""{"recipes":[]}""")]
        [InlineData("""{"recipes":[{"title":"","steps":["x"]}]}""")]
        [InlineData("""{"recipes":[{"title":"Nothing edible","steps":[]}]}""")]
        public void Rejects_unusable_answers(string json)
        {
            Assert.Throws<RecipeGenerationException>(() => RecipeResponseParser.Parse(json, 3));
        }

        [Fact]
        public void Cuts_fields_to_database_limits()
        {
            var longText = new string('a', 1000);
            var steps = string.Join(",", Enumerable.Repeat($"\"{longText}\"", 50));
            var json = $$"""{"recipes":[{"title":"{{longText}}","summary":"{{longText}}","minutes":99999,"ingredients":[],"missingIngredients":[],"steps":[{{steps}}]}]}""";

            var r = Assert.Single(RecipeResponseParser.Parse(json, 1));

            Assert.Equal(120, r.Title.Length);
            Assert.Equal(500, r.Summary.Length);
            Assert.Equal(600, r.Minutes);
            Assert.Equal(RecipeResponseParser.MaxListItems, r.Steps.Count);
            Assert.All(r.Steps, s => Assert.Equal(RecipeResponseParser.MaxItemLength, s.Length));
        }

        [Theory]
        [InlineData("50%", "50\\%")]
        [InlineData("a_b", "a\\_b")]
        [InlineData("c\\d", "c\\\\d")]
        [InlineData("feta", "feta")]
        public void Search_text_is_escaped_for_like(string input, string expected)
        {
            Assert.Equal(expected, RecipesController.LikeEscape(input));
        }
    }
}
