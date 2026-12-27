record AccountChoice(string? GlAccountCode);
record DecisionRequest(string? Decision);

static class Routes
{
    public static void MapReviews(this WebApplication app)
    {
        app.MapGet("/health", () => new { status = "ok" });
        app.MapGet("/api/mode", (Config config) => new { mode = config.Mode });
        app.MapGet("/api/accounting/gl-accounts", () => Catalog.Accounts);
        var docs = app.MapGroup("/api/documents");
        docs.MapGet("", (Service service) => service.List().Select(d => d.ForUi()));
        docs.MapPost("", Upload);
        docs.MapGet("/{id}", (string id, Service service) => service.Find(id).ForUi());
        docs.MapGet("/{id}/file", (string id, Repository repo, HttpResponse response) =>
        {
            var (bytes, type) = repo.File(id);
            response.Headers["X-Content-Type-Options"] = "nosniff";
            return Results.File(bytes, type, enableRangeProcessing: true);
        });
        docs.MapPut("/{id}", (string id, Dictionary<string, string?> changes, Service service) =>
            service.Correct(id, changes).ForUi());
        docs.MapPut("/{id}/accounting", (string id, AccountChoice choice, Service service) =>
            service.Select(id, choice.GlAccountCode).ForUi());
        docs.MapPost("/{id}/decision", (string id, DecisionRequest input, Service service) =>
            service.Decide(id, input.Decision).ForUi());
        docs.MapPost("/{id}/correction-email", (string id, Service service, CancellationToken ct) =>
            service.Draft(id, ct));
        docs.MapDelete("/{id}", (string id, Repository repo) =>
        {
            repo.Write(id, null, _ => null);
            return Results.NoContent();
        });
    }

    static async Task<IResult> Upload(HttpRequest request, Service service, CancellationToken ct)
    {
        if (!request.HasFormContentType) throw new ReviewError("Send a multipart upload.");
        var form = await request.ReadFormAsync(ct);
        if (form.Files.Count != 1 || form.Files["file"] is not IFormFile file || file.Length == 0)
            throw new ReviewError("Upload exactly one non-empty file.");
        if (file.Length > 4 * 1024 * 1024) throw new ReviewError("File exceeds 4 MB.", 413);
        using var buffer = new MemoryStream();
        await file.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var type = Path.GetExtension(file.FileName).ToLowerInvariant() switch
        {
            ".pdf" when bytes.AsSpan().StartsWith("%PDF-"u8) => "application/pdf",
            ".png" when bytes.AsSpan().StartsWith(new byte[] {137,80,78,71,13,10,26,10}) => "image/png",
            ".jpg" or ".jpeg" when bytes.AsSpan().StartsWith(new byte[] {255,216,255}) => "image/jpeg",
            _ => throw new ReviewError("Choose a PDF, PNG or JPEG with a matching extension.", 415)
        };
        var doc = await service.Upload(new(Path.GetFileName(file.FileName), type, bytes), ct);
        return Results.Created($"/api/documents/{doc.Id}", doc.ForUi());
    }
}
