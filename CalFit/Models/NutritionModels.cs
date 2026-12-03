namespace CalFit.Models;

public sealed record NutrientAmount(int Id, string Name, string Unit, double? Per100Grams, double? Amount = null,
    int? KnownMeals = null, int? TotalMeals = null);
public sealed record FoodMatch(int FdcId, string Description, string DataType);
public sealed record NutritionSnapshot
{
    public string? AnalysisToken { get; init; }
    public string? EstimateId { get; init; }
    public int FdcId { get; init; }
    public string Description { get; init; } = "";
    public string DataType { get; init; } = "";
    public string Source { get; init; } = "USDA FoodData Central";
    public string SourceUrl => FdcId > 0 ? $"https://fdc.nal.usda.gov/food-details/{FdcId}/nutrients" : "https://groq.com/";
    public string MatchWarning { get; init; } = "Estimated food match. Verify food, preparation and edible portion; mixed dishes may differ substantially.";
    public bool IsEstimated { get; init; } = true;
    public double WeightGrams { get; init; }
    public List<NutrientAmount> Nutrients { get; init; } = new();
    public NutritionSnapshot Scale(double grams)
    {
        if (!double.IsFinite(grams) || grams <= 0 || grams > 10000) throw new ArgumentException("Weight must be between 0 and 10000 grams.");
        return this with { WeightGrams = grams, Nutrients = Nutrients.Select(n => n with
        { Amount = n.Per100Grams is double value ? value * grams / 100d : null }).ToList() };
    }
    public double? Value(int id, string unit) => Nutrients.FirstOrDefault(n => n.Id == id && n.Unit.Equals(unit, StringComparison.OrdinalIgnoreCase))?.Amount;
}
