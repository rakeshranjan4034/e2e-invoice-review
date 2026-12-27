sealed class Service(Repository store, IProvider provider, Config config)
{
    static Document Get(List<Document> all, string id) =>
        all.FirstOrDefault(d => d.Id == id) ?? throw new ReviewError("Document not found.", 404);

    static Document Validate(Document doc, List<Document> all)
    {
        if (doc.Locked) return doc;
        var earlier = all.SkipWhile(d => d.Id != doc.Id).Skip(1);
        var approved = all.Where(d => d.Id != doc.Id && d.Status == "approved");
        doc.Issues = Validation.Check(doc.Data, earlier.Concat(approved));
        doc.Status = doc.Issues.Any(i => i.Severity == "error") ? "needs_review" : "ready";
        return doc;
    }

    public List<Document> List()
    {
        var all = store.List();
        foreach (var doc in all) Validate(doc, all);
        return all;
    }

    public Document Find(string id) => Get(List(), id);

    public async Task<Document> Upload(Upload file, CancellationToken ct)
    {
        var result = await provider.Process(file, ct);
        var doc = new Document(Guid.NewGuid().ToString("N"), file.Name, file.Type, config.Mode,
            result.Review, result.Check, result.Coding, DateTimeOffset.UtcNow);
        return store.Write(doc.Id, file.Bytes, all =>
        {
            all.Insert(0, doc);
            return Validate(doc, all);
        })!;
    }

    Document Change(string id, Func<Document, Document> edit) => store.Write(id, null, all =>
    {
        var doc = Get(all, id);
        if (doc.Locked) throw new ReviewError("This decision is final.", 409);
        var changed = edit(Validate(doc, all));
        changed.UpdatedAt = DateTimeOffset.UtcNow;
        return Validate(changed, all);
    })!;

    public Document Correct(string id, Dictionary<string, string?> changes) => Change(id, doc =>
    {
        foreach (var (key, raw) in changes)
        {
            if (!Review.Editable.Contains(key) || raw?.Length > 512)
                throw new ReviewError("Invalid field or value too long.");
            var value = Reconciliation.Clean(raw);
            if (doc.Data[key] == value) continue;
            doc.Data.Values[key] = value;
            doc.Data.Sources[key] = "human";
        }
        return doc;
    });

    public Document Select(string id, string? code) => Change(id, doc =>
    {
        if (!Catalog.Valid(code)) throw new ReviewError("Choose a Northstar account.");
        var suggestion = doc.AccountingCoding.Suggestion;
        return doc with { AccountingCoding = new(suggestion, code, suggestion != null && suggestion.GlAccountCode != code, null) };
    });

    public Document Decide(string id, string? decision) => Change(id, doc =>
    {
        if (decision is not ("approved" or "rejected")) throw new ReviewError("Invalid decision.");
        if (decision == "approved" && (doc.Status != "ready" || !Catalog.Valid(doc.AccountingCoding.SelectedGlAccountCode)))
            throw new ReviewError("Resolve blocking issues and select a GL account first.", 409);
        doc.Status = decision;
        return doc;
    });

    public Task<Draft> Draft(string id, CancellationToken ct)
    {
        var doc = Find(id);
        if (!doc.SupplierActionRequired || doc.Mode != config.Mode)
            throw new ReviewError("No eligible supplier correction in this mode.", 409);
        return provider.Draft(doc, ct);
    }
}
