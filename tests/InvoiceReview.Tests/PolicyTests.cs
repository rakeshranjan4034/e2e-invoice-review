using Xunit;

public class PolicyTests
{
    private static Review Invoice() => new()
    {
        Values = new()
        {
            ["document_type"] = "invoice", ["invoice_number"] = "INV-7",
            ["vendor_name"] = "Example GmbH", ["vendor_vat_id"] = "DE136695976",
            ["customer_name"] = "Northstar Facilities B.V.", ["customer_vat_id"] = "NL00449544B01",
            ["purchase_order"] = "PO-1", ["invoice_date"] = "2026-07-01",
            ["currency"] = "EUR", ["subtotal"] = "100", ["total_tax"] = "21", ["invoice_total"] = "121"
        }
    };

    [Theory]
    [InlineData("120.99", false)]
    [InlineData("121.01", false)]
    [InlineData("121.02", true)]
    [InlineData("120.98", true)]
    public void TotalsAllowOneCentInEitherDirection(string total, bool mismatch)
    {
        var data = Invoice();
        data.Values["invoice_total"] = total;
        var issues = Validation.Check(data, []);
        if (mismatch) Assert.Equal("invoice_total_mismatch", Assert.Single(issues).Code);
        else Assert.Empty(issues);
    }

    [Theory]
    [InlineData("vendor_vat_id", null, "vendor_vat_id_required")]
    [InlineData("vendor_vat_id", "DE136695977", "vendor_vat_id_invalid")]
    [InlineData("customer_vat_id", "FR40303265045", "customer_vat_id_mismatch")]
    [InlineData("due_date", "2026-06-30", "due_date_invalid_order")]
    public void InvalidInvoiceFieldsBlockApproval(string key, string? value, string code)
    {
        var data = Invoice();
        data.Values[key] = value;
        var issue = Assert.Single(Validation.Check(data, []));
        Assert.Equal(code, issue.Code);
        Assert.Equal("error", issue.Severity);
    }

    [Fact]
    public void MissingPurchaseOrderOnlyWarns()
    {
        var data = Invoice();
        data.Values.Remove("purchase_order");
        Assert.Equal("warning", Assert.Single(Validation.Check(data, [])).Severity);
    }

    [Fact]
    public void ReceiptsRequireVatTotalButNoInvoiceIdentifiers()
    {
        var receipt = new Review { Values = new()
        {
            ["document_type"] = "receipt", ["vendor_name"] = "Sample Fuel",
            ["invoice_date"] = "2026-07-01", ["currency"] = "EUR", ["invoice_total"] = "12.10"
        }};
        Assert.Equal("total_tax_required", Assert.Single(Validation.Check(receipt, [])).Code);
        receipt.Values["total_tax"] = "2.10";
        Assert.Empty(Validation.Check(receipt, []));
    }

    [Theory]
    [InlineData("approved", true)]
    [InlineData("ready", true)]
    [InlineData("rejected", false)]
    public void DuplicateKeyIgnoresCaseWhitespaceAndRejectedReviews(string status, bool duplicate)
    {
        var prior = new Document("1", "example.pdf", "application/pdf", "samples", Invoice(), null,
            new(null, null, false, null), DateTimeOffset.UnixEpoch) { Status = status };
        var data = Invoice();
        data.Values["vendor_name"] = "EXAMPLE  GmbH";
        data.Values["invoice_number"] = " inv-7 ";
        var issues = Validation.Check(data, [prior]);
        if (duplicate) Assert.Equal("duplicate_invoice", Assert.Single(issues).Code);
        else Assert.Empty(issues);
    }

    [Theory]
    [InlineData("ready", "6120", true)]
    [InlineData("ready", null, false)]
    [InlineData("ready", "9999", false)]
    [InlineData("needs_review", "6120", false)]
    public void ApprovalRequiresReadyStatusAndCatalogAccount(string status, string? code, bool allowed) =>
        Assert.Equal(allowed, Validation.CanApprove(status, code));

    [Fact]
    public void MergePreservesConflictsAndFillsOnlyMissingValues()
    {
        var primary = new Primary(new() { ["vendor_name"] = "Primary", ["invoice_number"] = " ", ["invoice_total"] = "121" }, [], []);
        var (data, evidence) = Reconciliation.Merge(primary, new()
        {
            ["document_type"] = "invoice", ["vendor_name"] = "Alternative",
            ["invoice_number"] = "INV-7", ["invoice_total"] = "121.00"
        });
        Assert.Equal("Primary", data["vendor_name"]);
        Assert.Equal("document_intelligence", data.Sources["vendor_name"]);
        Assert.Equal("INV-7", data["invoice_number"]);
        Assert.Equal("llm_fallback", data.Sources["invoice_number"]);
        Assert.Equal("invoice_number", Assert.Single(evidence.FallbackFields).Field);
        Assert.Contains(evidence.Comparisons, c => c.Field == "vendor_name" && c.Status == "different");
        Assert.Contains(evidence.Comparisons, c => c.Field == "invoice_total" && c.Status == "match");
    }
}
