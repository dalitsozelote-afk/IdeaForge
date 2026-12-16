using System.Net.Http.Json;
using System.Text.Json;
using IdeaForge.Services;
using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    // Render proxy addresses are dynamic; only consume the forwarded scheme.
    options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});
builder.Services.AddHttpClient();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.IdleTimeout = TimeSpan.FromHours(2);
});
builder.Services.AddSingleton<InventionProjectStore>();

var app = builder.Build();

app.UseForwardedHeaders();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseSession();
app.UseRouting();
app.UseAuthorization();

app.MapRazorPages();

var aiServiceHealthUrl = builder.Configuration["IdeaForge:AiServiceHealthUrl"];
if (string.IsNullOrWhiteSpace(aiServiceHealthUrl))
{
    aiServiceHealthUrl = "http://127.0.0.1:8000/health";
}

app.MapGet("/api/ai/status", async (IHttpClientFactory factory, CancellationToken cancellationToken) =>
{
    try
    {
        using var response = await factory.CreateClient().GetAsync(aiServiceHealthUrl, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return ServiceUnavailable($"Python AI service returned HTTP {(int)response.StatusCode}.");
        }

        try
        {
            var health = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken);
            if (health.ValueKind == JsonValueKind.Object
                && health.TryGetProperty("status", out var status)
                && status.ValueKind == JsonValueKind.String
                && status.GetString() == "healthy"
                && health.TryGetProperty("ai_ready", out var aiReady)
                && aiReady.ValueKind == JsonValueKind.True)
            {
                var mode = health.TryGetProperty("ai_mode", out var aiMode)
                    && aiMode.ValueKind == JsonValueKind.String
                    ? aiMode.GetString()
                    : "openai";
                return Results.Ok(new
                {
                    status = mode == "openai" ? "healthy" : "fallback",
                    mode,
                    message = mode == "openai"
                        ? "Python service and OpenAI invention generation are ready."
                        : "Python service is ready in explicitly selected rule-based fallback mode."
                });
            }
            if (health.ValueKind == JsonValueKind.Object
                && health.TryGetProperty("status", out status)
                && status.ValueKind == JsonValueKind.String
                && status.GetString() == "healthy")
            {
                return ServiceUnavailable("Python is running, but OpenAI is not configured for invention generation.");
            }
        }
        catch (JsonException)
        {
            return ServiceUnavailable("Python AI service returned invalid health data.");
        }

        return ServiceUnavailable("Python AI service reported an unhealthy status.");
    }
    catch (HttpRequestException)
    {
        return ServiceUnavailable("Python AI service is unavailable.");
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        return ServiceUnavailable("Python AI service health check timed out.");
    }
});

static IResult ServiceUnavailable(string message) =>
    Results.Json(
        new { status = "unhealthy", message },
        statusCode: StatusCodes.Status503ServiceUnavailable);

app.Run();
