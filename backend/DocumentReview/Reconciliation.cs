static class Reconciliation
{
    public static (Review, CrossCheck) Merge(Primary primary, Dictionary<string, string?> independent)
    {
        var review = new Review { Values = [], Confidence = primary.Confidence, Items = primary.Items };
        List<Comparison> comparisons = [];
        foreach (var key in Review.Keys)
        {
            if (key == "document_type")
            {
                review.Values[key] = independent[key];
                review.Sources[key] = "classification";
                continue;
            }
            var a = Clean(primary.Values.GetValueOrDefault(key));
            var b = Clean(independent.GetValueOrDefault(key));
            review.Values[key] = a ?? b;
            if (a != null || b != null)
                review.Sources[key] = a != null ? "document_intelligence" : "llm_fallback";
            var status = (a, b) switch
            {
                (null, null) => "missing_in_both",
                (null, _) => "missing_in_document_intelligence",
                (_, null) => "missing_in_llm",
                _ when a.Equals(b, StringComparison.OrdinalIgnoreCase) => "match",
                _ when Validation.Amounts.Contains(key) && Validation.Money(a) is decimal value
                    && value == Validation.Money(b) => "match",
                _ => "different"
            };
            comparisons.Add(new(key, CultureInfo.InvariantCulture.TextInfo.ToTitleCase(key.Replace('_', ' ')), status, a, b));
        }
        return (review, new(independent, comparisons,
            comparisons.Where(c => c.Status == "missing_in_document_intelligence").ToList()));
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
