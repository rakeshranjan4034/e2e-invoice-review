var builder = WebApplication.CreateBuilder(args);
var config = Config.Load(builder.Configuration, builder.Environment.ContentRootPath);
builder.WebHost.ConfigureKestrel(options => options.Limits.MaxRequestBodySize = 5 * 1024 * 1024);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173").AllowAnyHeader().AllowAnyMethod()));
builder.Services.AddSingleton(config);
builder.Services.AddSingleton<Repository>();
builder.Services.AddScoped<Service>();
if (config.Mode == "samples") builder.Services.AddSingleton<IProvider, SampleProvider>();
else builder.Services.AddHttpClient<IProvider, AzureProvider>().ConfigurePrimaryHttpMessageHandler(
    () => new HttpClientHandler { AllowAutoRedirect = false });

var app = builder.Build();
app.UseCors();
if (Directory.Exists(app.Environment.WebRootPath))
{
    app.UseDefaultFiles();
    app.UseStaticFiles();
}
app.Use(async (context, next) =>
{
    context.Response.Headers.CacheControl = "no-store";
    try { await next(); }
    catch (Exception ex) when (!context.Response.HasStarted && !context.RequestAborted.IsCancellationRequested)
    {
        var (status, detail) = ex switch
        {
            ReviewError e => (e.Status, e.Message),
            BadHttpRequestException e => (e.StatusCode, "Invalid request or upload too large."),
            InvalidDataException => (400, "Invalid multipart upload."),
            TaskCanceledException => (504, "The provider timed out. Try again."),
            HttpRequestException => (502, "Azure request failed. Check connectivity and provider configuration."),
            _ => (500, "Unable to complete the review. Check the server configuration.")
        };
        app.Logger.LogWarning("Review request failed with {Status} ({Kind})", status, ex.GetType().Name);
        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new { detail });
    }
});
app.MapReviews();
app.Run();
