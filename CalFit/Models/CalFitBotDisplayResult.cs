using System.Text;
namespace CalFit.Models;

public sealed record CalFitBotDisplayResult(string ScanId, string FoodName, double WeightGrams,
    double? Calories, double? ProteinGrams, double? CarbsGrams, double? FatGrams)
{
    public static CalFitBotDisplayResult Create(string scanId, string foodName, NutritionSnapshot snapshot)
    {
        // The TFT's built-in font supports printable ASCII; the app/journal keep the full food name.
        string displayName = string.Concat(foodName.EnumerateRunes().Select(r => r.Value is >= 32 and <= 126 ? r.ToString() : "?"));
        if (displayName.Length > 64) displayName = displayName[..61] + "...";
        var result = new CalFitBotDisplayResult(scanId, displayName.Trim(), snapshot.WeightGrams, snapshot.Value(1008,"kcal"),
            snapshot.Value(1003,"g"), snapshot.Value(1005,"g"), snapshot.Value(1004,"g"));
        result.Validate(); return result;
    }
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ScanId) || ScanId.Length > 200 || ScanId.Any(char.IsControl)) throw new ArgumentException("Invalid scan ID.");
        if (string.IsNullOrWhiteSpace(FoodName) || FoodName.Length > 64 || FoodName.Any(c => c < 32 || c > 126)) throw new ArgumentException("Invalid TFT food label.");
        if (!double.IsFinite(WeightGrams) || WeightGrams <= 0 || WeightGrams > 10000) throw new ArgumentException("Invalid measured weight.");
        foreach (var value in new[] { Calories, ProteinGrams, CarbsGrams, FatGrams })
            if (value.HasValue && (!double.IsFinite(value.Value) || value < 0 || value > 1000000)) throw new ArgumentException("Invalid nutrient value.");
    }
}
