using System.Security.Cryptography;

record Upload(string Name, string Type, byte[] Bytes);
record Prepared(Review Review, CrossCheck? Check, Coding Coding);
interface IProvider
{
    Task<Prepared> Process(Upload file, CancellationToken ct);
    Task<Draft> Draft(Document doc, CancellationToken ct);
}

sealed class SampleProvider(Config config) : IProvider
{
    readonly Dictionary<string, JsonElement> samples = JsonDocument.Parse(
        File.ReadAllBytes(Path.Combine(config.Samples, "manifest.json"))).RootElement.EnumerateArray()
        .ToDictionary(entry => Digest(File.ReadAllBytes(Path.Combine(config.Samples, "generated",
            entry.GetProperty("filename").GetString()!))));

    static string Digest(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes));

    public Task<Prepared> Process(Upload file, CancellationToken ct)
    {
        if (!samples.TryGetValue(Digest(file.Bytes), out var sample))
            throw new ReviewError("Sample mode only accepts the original files in samples/generated. Configure Azure for other documents.", 422);
        var values = sample.GetProperty("expected").Deserialize<Dictionary<string, string?>>()!;
        var review = new Review { Values = values };
        if (review.Receipt) values["expense_category"] = "fuel";
        foreach (var (key, value) in values)
            if (value != null) review.Sources[key] = "sample";
        return Task.FromResult(new Prepared(review, null, new(null, null, false, null)));
    }

    public Task<Draft> Draft(Document doc, CancellationToken ct)
    {
        var name = doc.Data["vendor_name"] ?? "Supplier";
        var findings = string.Join("\n", doc.Issues.Where(i => i.Severity == "error" && i.Code != "duplicate_invoice")
            .Select(i => "- " + i.Message));
        return Task.FromResult(new Draft(name, $"Correction request for invoice {doc.Data["invoice_number"]}",
            $"Dear {name},\n\nPlease address the following and send us a revised invoice.\n\n{findings}\n\nThank you,\nNorthstar Facilities B.V."));
    }
}
