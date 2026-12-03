using System.Text.Json.Serialization;
namespace CalFit.Models;
public sealed record LoginPayload(string Email, string Password);
public sealed record RegisterPayload(string Name, string Email, string Password);
public sealed record ProfilePayload(string Name, int CalorieGoal, double ProteinGoal, double CarbsGoal, double FatGoal, double? HeightCm, double? WeightKg);
public sealed record MealPayload(string? AnalysisToken, int? FdcId, string? ScanId, string FoodName, string MealType, double WeightGrams, int Calories, double ProteinGrams, double CarbsGrams, double FatGrams);
public sealed class LoginTokenResponse { public string Token { get; set; } = ""; }
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(LoginPayload))]
[JsonSerializable(typeof(RegisterPayload))]
[JsonSerializable(typeof(ProfilePayload))]
[JsonSerializable(typeof(MealPayload))]
[JsonSerializable(typeof(LoginTokenResponse))]
[JsonSerializable(typeof(DashboardSummary))]
[JsonSerializable(typeof(UserProfile))]
[JsonSerializable(typeof(List<Meal>))]
[JsonSerializable(typeof(Meal))]
[JsonSerializable(typeof(FoodAnalysisResult))]
[JsonSerializable(typeof(List<FoodMatch>))]
[JsonSerializable(typeof(NutritionSnapshot))]
public partial class ApiJsonContext : JsonSerializerContext { }
