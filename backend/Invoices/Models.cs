global using System.Text.Json;
global using System.Text.Json.Nodes;
global using System.Text.Json.Serialization;
global using System.Globalization;
using Fields = System.Collections.Generic.Dictionary<string, string?>;

record Item(string? Description, string? Quantity, string? UnitPrice, string? Amount);
record Primary(Fields Values, Dictionary<string, double> Confidence, List<Item> Items);
record Comparison(string Field, string Label, string Status, string? DocumentIntelligenceValue, string? LlmValue);
record CrossCheck(Fields Extraction, List<Comparison> Comparisons, List<Comparison> FallbackFields, string? ErrorMessage = null);
record Issue(string Code, string Field, string Severity, string Message);
record Suggestion(string GlAccountCode, string Category, string Rationale, double Confidence);
record Coding(Suggestion? Suggestion, string? SelectedGlAccountCode, bool Overridden, string? ErrorMessage);
record Draft(string RecipientName, string Subject, string Body);
record Review
{
    public static readonly string[] Editable = ["vendor_name", "vendor_vat_id", "customer_name", "customer_vat_id",
        "invoice_number", "purchase_order", "invoice_date", "due_date", "currency", "subtotal", "total_tax",
        "invoice_total", "amount_due"];
    public static readonly string[] Keys = [.. Editable, "document_type", "expense_category"];
    public required Fields Values { get; init; }
    public Dictionary<string, string> Sources { get; init; } = [];
    public Dictionary<string, double> Confidence { get; init; } = [];
    public List<Item> Items { get; init; } = [];
    public string? this[string field] => Values.GetValueOrDefault(field);
    public bool Receipt => this["document_type"] == "receipt";
    public object ForUi() => new Dictionary<string, object?>(Keys.ToDictionary(k => k, k => (object?)this[k]))
    {
        ["line_items"] = Items, ["field_confidence"] = Confidence, ["field_sources"] = Sources
    };
}

record Document(string Id, string OriginalFilename, string ContentType, string Mode, Review Data,
    CrossCheck? DocumentReview, Coding AccountingCoding, DateTimeOffset CreatedAt)
{
    public string Status { get; set; } = "ready";
    public DateTimeOffset UpdatedAt { get; set; } = CreatedAt;
    public List<Issue> Issues { get; set; } = [];
    [JsonIgnore]
    public bool Locked => Status is "approved" or "rejected";
    [JsonIgnore]
    public bool SupplierActionRequired => Status != "approved" && !Data.Receipt &&
        Issues.Any(i => i.Severity == "error" && i.Code != "duplicate_invoice");
    public object ForUi() => new
    {
        Id, OriginalFilename, ContentType, Mode, Status, CreatedAt, UpdatedAt, Issues,
        SupplierActionRequired, ReviewData = Data.ForUi(), DocumentReview, AccountingCoding,
        Classification = new { DocumentType = Data["document_type"] },
        Extraction = DocumentReview?.Comparisons.ToDictionary(c => c.Field, c => c.DocumentIntelligenceValue),
        Validation = new { Issues }, GlSuggestion = AccountingCoding.Suggestion, ErrorMessage = (string?)null
    };
}
class ReviewError(string message, int status = 400) : Exception(message)
{
    public int Status { get; } = status;
}
