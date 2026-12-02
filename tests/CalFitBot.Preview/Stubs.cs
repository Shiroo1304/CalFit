// Browser-only test doubles. These files are NOT referenced by the Android project.
namespace Microsoft.Maui.Storage
{
    public static class Preferences { public static Store Default { get; } = new(); }
    public sealed class Store { public string Get(string key, string fallback) => fallback; public void Set(string key, string value) { } }
}
namespace CalFit.Services
{
    public sealed class AuthSession
    {
        public bool IsSignedIn => true;
        public string? Token => "browser-test-token";
        public CalFit.Models.UserProfile? Profile { get; } = new() { Id = 1, Name = "Preview" };
        public Task RefreshProfileAsync() => Task.CompletedTask;
    }
    public sealed class CalFitApi
    {
        public Task<CalFit.Models.DashboardSummary> GetDashboardAsync(string token, DateTime date) => Task.FromResult(new CalFit.Models.DashboardSummary { MealCount = 1, NutrientTotals = Reference.Scale(200).Nutrients });
        public Task<List<CalFit.Models.Meal>> GetMealsAsync(string token, DateTime date) => Task.FromResult(new List<CalFit.Models.Meal>());
        public static int AnalysisCalls, SaveCalls, DisplayCalls;
        public static double? LastDisplayWeight;
        public static double? LastSavedWeight;
        public static CalFit.Models.NutritionSnapshot Reference => new()
        {
            Source="Groq Vision", EstimateId="test-estimate", AnalysisToken="test-token", FdcId = 0, Description = "Rice and chicken (test reference)", DataType = "AI estimate",
            Nutrients = new() { new(1008,"Energy","kcal",100), new(1003,"Protein","g",10), new(1005,"Carbohydrate","g",15),
                new(1004,"Total fat","g",2), new(1093,"Sodium","mg",0), new(1089,"Iron","mg",null) }
        };
        public Task<CalFit.Models.NutritionSnapshot> GetNutritionAsync(string token, int id, double grams) => Task.FromResult(Reference.Scale(grams));
        public Task<List<CalFit.Models.FoodMatch>> SearchFoodsAsync(string token, string query) => Task.FromResult(new List<CalFit.Models.FoodMatch> { new(123,"Rice and chicken (test reference)","Foundation") });
        public Task<CalFit.Models.FoodAnalysisResult> AnalyzeAsync(string token, string file, double? grams)
        {
            AnalysisCalls++;
            return Task.FromResult(new CalFit.Models.FoodAnalysisResult
            { IsFood = true, FoodName = "Simulated rice and chicken", Nutrition = Reference.Scale(grams!.Value), Matches = new() { new(123,"Rice and chicken (test reference)","Foundation") }, Calories = 520, ProteinGrams = 32, CarbsGrams = 58, FatGrams = 14 });
        }
        public Task<CalFit.Models.Meal> SaveMealAsync(string token, CalFit.Models.Meal meal)
        { SaveCalls++; LastSavedWeight = meal.WeightGrams; meal.Id = SaveCalls; meal.UserId = 1; return Task.FromResult(meal); }
    }
    public sealed class MealNotesService { public void Save(int user, int id, CalFit.Models.MealNotes notes) { } }
    public sealed class PreviewAddressStore : ICalFitBotAddressStore { public string? LastAddress { get; set; } }
}
