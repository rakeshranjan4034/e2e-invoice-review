record Config(string Mode, string Data, string Samples, string? Intelligence, string? Key,
    string? OpenAI, string? Deployment)
{
    public static Config Load(IConfiguration settings, string root)
    {
        string? Read(string key) => settings[key]?.Trim();
        var config = new Config(Read("REVIEW_MODE") ?? "samples",
            Read("DATA_DIRECTORY") ?? Path.Combine(root, "data", Read("REVIEW_MODE") ?? "samples"),
            Path.GetFullPath(Path.Combine(root, "../samples")),
            Read("AZURE_DOCUMENT_INTELLIGENCE_ENDPOINT"), Read("AZURE_DOCUMENT_INTELLIGENCE_KEY"),
            Read("AZURE_OPENAI_ENDPOINT"), Read("AZURE_OPENAI_DEPLOYMENT"));
        if (config.Mode is not ("samples" or "azure"))
            throw new InvalidOperationException("REVIEW_MODE must be samples or azure.");
        if (config.Mode == "azure" && (!Valid(config.Intelligence) || !Valid(config.OpenAI)
            || !config.OpenAI!.TrimEnd('/').EndsWith("/openai/v1", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(config.Key) || config.Key.StartsWith("replace-with-")
            || string.IsNullOrWhiteSpace(config.Deployment) || config.Deployment == "your-deployment"))
            throw new InvalidOperationException("Configure both HTTPS Azure endpoints, the Document Intelligence key and OpenAI deployment.");
        return config;
    }

    static bool Valid(string? url) => Uri.TryCreate(url, UriKind.Absolute, out var uri)
        && uri.Scheme == "https" && uri.Query == "" && uri.Fragment == "" && uri.UserInfo == ""
        && !uri.Host.Contains("your-resource");
}
