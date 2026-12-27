sealed class AzureDocumentIntelligence(HttpClient http, Config config)
{
    public async Task<Primary> Analyze(Upload file, string kind, CancellationToken ct)
    {
        var endpoint = new Uri(config.Intelligence!.TrimEnd('/') +
            $"/documentintelligence/documentModels/prebuilt-{kind}:analyze?api-version=2024-11-30");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.Add("Ocp-Apim-Subscription-Key", config.Key);
        request.Content = new ByteArrayContent(file.Bytes);
        request.Content.Headers.ContentType = new(file.Type);
        using var start = await http.SendAsync(request, ct);
        if (!start.IsSuccessStatusCode || !start.Headers.TryGetValues("Operation-Location", out var locations)
            || !Uri.TryCreate(locations.First(), UriKind.Absolute, out var url)
            || url.GetLeftPart(UriPartial.Authority) != endpoint.GetLeftPart(UriPartial.Authority))
            throw new ReviewError($"Document Intelligence could not start analysis ({(int)start.StatusCode}).", 502);

        for (var i = 0; i < 60; i++)
        {
            await Task.Delay(1500, ct);
            using var poll = new HttpRequestMessage(HttpMethod.Get, url);
            poll.Headers.Add("Ocp-Apim-Subscription-Key", config.Key);
            using var response = await http.SendAsync(poll, ct);
            response.EnsureSuccessStatusCode();
            var result = await response.Content.ReadFromJsonAsync<JsonObject>(ct);
            if (result?["status"]?.ToString() is "running" or "notStarted") continue;
            if (result?["status"]?.ToString() != "succeeded" ||
                result["analyzeResult"]?["documents"] is not JsonArray { Count: 1 } docs ||
                docs[0]?["fields"] is not JsonObject fields)
                throw new ReviewError("Expected one readable invoice or receipt.", 422);
            return Map(fields, kind);
        }
        throw new ReviewError("Document Intelligence timed out.", 504);
    }

    static string? Value(JsonNode? field) => (field?["valueCurrency"]?["amount"] ?? field?["valueDate"]
        ?? field?["valueString"] ?? field?["valueNumber"] ?? field?["valueInteger"] ?? field?["content"])?.ToString();

    static Primary Map(JsonObject fields, string kind)
    {
        var primary = new Primary([], [], []);
        var receipt = kind == "receipt";
        void Add(string key, string field)
        {
            var node = fields[field];
            primary.Values[key] = Value(node);
            if (node?["confidence"] is JsonNode score) primary.Confidence[key] = score.GetValue<double>();
            if (node?["valueCurrency"]?["currencyCode"] is JsonNode code)
                primary.Values.TryAdd("currency", code.ToString());
        }
        Add("vendor_name", receipt ? "MerchantName" : "VendorName");
        Add("invoice_date", receipt ? "TransactionDate" : "InvoiceDate");
        Add("invoice_total", receipt ? "Total" : "InvoiceTotal");
        Add("subtotal", "SubTotal");
        Add("total_tax", receipt && fields["TotalTax"] == null ? "Tax" : "TotalTax");
        if (!receipt)
        {
            Add("invoice_number", "InvoiceId");
            Add("vendor_vat_id", "VendorTaxId");
            Add("customer_name", "CustomerName");
            Add("customer_vat_id", "CustomerTaxId");
            Add("purchase_order", "PurchaseOrder");
            Add("due_date", "DueDate");
            Add("amount_due", "AmountDue");
        }
        if (fields["Items"]?["valueArray"] is JsonArray items)
            foreach (var item in items)
            {
                var obj = item?["valueObject"];
                primary.Items.Add(new(Value(obj?["Description"]), Value(obj?["Quantity"]),
                    Value(obj?["UnitPrice"] ?? obj?["Price"]), Value(obj?["Amount"] ?? obj?["TotalPrice"])));
            }
        return primary;
    }
}
