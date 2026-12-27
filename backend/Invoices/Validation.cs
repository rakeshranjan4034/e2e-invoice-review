using VatEvidence.Core.Validation;
using System.Text.RegularExpressions;

static class Validation
{
    public static bool CanApprove(string status, string? code) => status == "ready" && Catalog.Valid(code);

    public static readonly string[] Amounts = ["invoice_total", "subtotal", "total_tax", "amount_due"];
    public static decimal? Money(string? s) =>
        decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var value) && Math.Abs(value) < 1_000_000_000_000_000m
            ? value : null;

    static string Normalize(string? s) => Regex.Replace(s ?? "", @"\s+", "").ToUpperInvariant();
    static DateOnly? Date(string? s) => DateOnly.TryParseExact(s, "yyyy-MM-dd",
        CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : null;

    public static List<Issue> Check(Review data, IEnumerable<Document> previous)
    {
        List<Issue> issues = [];
        void Error(string key, string code, string message) => issues.Add(new(code, key, "error", message));
        void Require(string key, string label)
        {
            if (data[key] == null) Error(key, key + "_required", $"{label} is required.");
        }

        Require("vendor_name", data.Receipt ? "Merchant" : "Supplier");
        Require("invoice_date", data.Receipt ? "Transaction date" : "Invoice date");
        Require("currency", "Currency");
        Require("invoice_total", "Total");
        if (data["currency"] is string currency && !Regex.IsMatch(currency, "^[A-Za-z]{3}$"))
            Error("currency", "currency_invalid", "Use a three-letter currency code.");
        foreach (var key in Amounts)
            if (data[key] != null && Money(data[key]) == null)
                Error(key, key + "_invalid", $"Enter a valid decimal for {key.Replace('_', ' ')}.");
        foreach (var key in data.Receipt ? new[] { "invoice_date" } : new[] { "invoice_date", "due_date" })
            if (data[key] != null && Date(data[key]) == null)
                Error(key, key + "_invalid", "Use a valid date in YYYY-MM-DD format.");

        var total = Money(data["invoice_total"]);
        if (total <= 0) Error("invoice_total", "invoice_total_not_positive", "Total must be positive.");
        if (total.HasValue && Money(data["subtotal"]) is decimal subtotal && Money(data["total_tax"]) is decimal tax
            && Math.Abs(subtotal + tax - total.Value) > 0.01m)
            Error("invoice_total", "invoice_total_mismatch", "Subtotal plus VAT differs from the total by more than 0.01.");

        if (data.Receipt) Require("total_tax", "Receipt VAT total");
        else
        {
            Require("customer_name", "Customer");
            Require("invoice_number", "Invoice number");
            Require("vendor_vat_id", "Supplier VAT ID");
            Require("customer_vat_id", "Customer VAT ID");
            if (data["vendor_vat_id"] is string vat && !VatNumberValidator.Validate(Normalize(vat)).IsValid)
                Error("vendor_vat_id", "vendor_vat_id_invalid", "Supplier VAT ID failed the offline format or checksum check.");
            if (data["customer_vat_id"] is string customer && Normalize(customer) != "NL00449544B01")
                Error("customer_vat_id", "customer_vat_id_mismatch", "Customer VAT ID does not match Northstar.");
            if (Date(data["due_date"]) < Date(data["invoice_date"]))
                Error("due_date", "due_date_invalid_order", "Due date precedes the invoice date.");
            if (data["purchase_order"] == null)
                issues.Add(new("purchase_order_missing", "purchase_order", "warning", "Purchase order is missing."));
            if (data["vendor_name"] != null && data["invoice_number"] != null &&
                previous.Any(d => !d.Data.Receipt && d.Status != "rejected" &&
                    Normalize(d.Data["vendor_name"]) == Normalize(data["vendor_name"]) &&
                    Normalize(d.Data["invoice_number"]) == Normalize(data["invoice_number"])))
                Error("invoice_number", "duplicate_invoice", "This supplier and invoice number already appear in history.");
        }
        foreach (var (key, score) in data.Confidence)
            if (score < .8 && data.Sources.GetValueOrDefault(key) == "document_intelligence")
                issues.Add(new(key + "_low_confidence", key, "warning", $"Check {key.Replace('_', ' ')} ({score:P0} confidence)."));
        return issues;
    }
}
