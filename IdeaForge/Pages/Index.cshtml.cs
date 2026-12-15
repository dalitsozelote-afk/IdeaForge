using System.Net.Http.Json;
using System.Text.Json;
using IdeaForge.Models;
using IdeaForge.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace IdeaForge.Pages;

public sealed class IndexModel : PageModel
{
    private const string WorkflowSessionKey = "IdeaForge.CurrentInvention";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly InventionProjectStore _projectStore;
    private readonly string _aiServiceBaseUrl;

    public IndexModel(
        IHttpClientFactory httpClientFactory,
        InventionProjectStore projectStore,
        IConfiguration configuration)
    {
        _httpClientFactory = httpClientFactory;
        _projectStore = projectStore;
        var configuredBaseUrl = configuration["IdeaForge:AiServiceBaseUrl"];
        _aiServiceBaseUrl = string.IsNullOrWhiteSpace(configuredBaseUrl)
            ? "http://127.0.0.1:8000"
            : configuredBaseUrl.TrimEnd('/');
    }

    [BindProperty]
    public string Idea { get; set; } = "";

    [BindProperty]
    public string ProjectName { get; set; } = "";

    [BindProperty]
    public string SaveReturnSection { get; set; } = "analysis";

    public string Section { get; private set; } = "analysis";
    public string Message { get; private set; } = "";
    public bool MessageIsError { get; private set; }
    public InventionProject? CurrentProject { get; private set; }
    public IReadOnlyList<InventionProject> SavedProjects { get; private set; } = Array.Empty<InventionProject>();

    public async Task OnGetAsync(string? section, Guid? projectId)
    {
        Section = NormalizeSection(section);
        SaveReturnSection = NormalizeWorkflowSection(Section);
        if (Section == "my-projects")
        {
            SavedProjects = await _projectStore.GetAllAsync(HttpContext.RequestAborted);
            return;
        }

        if (projectId is Guid id)
        {
            var savedProject = await _projectStore.GetAsync(id, HttpContext.RequestAborted);
            if (savedProject is null)
            {
                Message = "That saved invention project could not be found.";
                MessageIsError = true;
                return;
            }

            SetCurrentProject(savedProject);
            return;
        }

        CurrentProject = ReadWorkflowFromSession();
        if (CurrentProject is not null)
        {
            Idea = CurrentProject.Idea;
            ProjectName = CurrentProject.Name;
        }
        else if (Section != "analysis")
        {
            Section = "analysis";
        }
    }

    public async Task<IActionResult> OnPostSubmitIdeaAsync()
    {
        Section = "analysis";
        if (string.IsNullOrWhiteSpace(Idea))
        {
            Message = "Please describe your invention idea first.";
            MessageIsError = true;
            return Page();
        }

        var client = _httpClientFactory.CreateClient();
        var project = new InventionProject
        {
            Id = Guid.NewGuid(),
            Idea = Idea.Trim(),
            Name = BuildProjectName(Idea),
            SavedAt = DateTimeOffset.UtcNow
        };

        try
        {
            var plan = await PostAsync<DevelopmentPlanResult>(client, "/develop", project.Idea);
            project.Analysis = plan.Analysis;
            project.Design = plan.Design;
            project.Materials = plan.Materials;
            project.Construction = plan.Construction;
            project.Costs = plan.Costs;
            project.Category = plan.Category;
            project.AiMode = plan.AiMode;
            project.AiModel = plan.Model;
            project.SupplierMessage = plan.SupplierMessage;
            project.SupplierProducts = plan.Materials.BillOfMaterials
                .Where(item => item.PriceStatus == "available" && item.UnitPrice.HasValue)
                .Select(item => new SupplierProduct
                {
                    Product = item.Name,
                    Price = item.UnitPrice!.Value,
                    Currency = item.Currency,
                    Supplier = item.Supplier,
                    ProductSource = item.ProductLink,
                    CheckedAt = item.PriceCheckedAt
                })
                .ToList();

            WriteWorkflowToSession(project);
            SetCurrentProject(project);
            Section = "analysis";
            return Page();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            Message = $"Could not generate the invention plan: {exception.Message}";
            MessageIsError = true;
            return Page();
        }
    }

    public async Task<IActionResult> OnPostSaveProjectAsync()
    {
        Section = NormalizeWorkflowSection(SaveReturnSection);
        var project = ReadWorkflowFromSession();
        if (project is null)
        {
            Message = "There is no generated invention plan to save. Submit an idea first.";
            MessageIsError = true;
            return Page();
        }

        project.Name = string.IsNullOrWhiteSpace(ProjectName) ? BuildProjectName(project.Idea) : ProjectName.Trim();
        project.SavedAt = DateTimeOffset.UtcNow;

        try
        {
            await _projectStore.SaveAsync(project, HttpContext.RequestAborted);
            WriteWorkflowToSession(project);
            SetCurrentProject(project);
            Message = "Project saved to My Projects.";
            return Page();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Message = $"Could not save your project: {exception.Message}";
            MessageIsError = true;
            SetCurrentProject(project);
            return Page();
        }
    }

    private async Task<T> PostAsync<T>(HttpClient client, string path, string idea)
    {
        using var response = await client.PostAsJsonAsync(
            $"{_aiServiceBaseUrl}{path}",
            new { idea },
            HttpContext.RequestAborted);

        if (!response.IsSuccessStatusCode)
        {
            var errorMessage = await response.Content.ReadAsStringAsync(HttpContext.RequestAborted);
            throw new InvalidOperationException(
                $"{path} returned HTTP {(int)response.StatusCode}: {errorMessage}");
        }

        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, HttpContext.RequestAborted)
            ?? throw new JsonException($"{path} returned an empty response.");

        var successProperty = typeof(T).GetProperty("Success");
        if (successProperty?.GetValue(result) is false)
        {
            throw new InvalidOperationException($"{path} did not successfully process the idea.");
        }

        return result;
    }

    private InventionProject? ReadWorkflowFromSession()
    {
        var json = HttpContext.Session.GetString(WorkflowSessionKey);
        return string.IsNullOrEmpty(json) ? null : JsonSerializer.Deserialize<InventionProject>(json, JsonOptions);
    }

    private void WriteWorkflowToSession(InventionProject project)
    {
        HttpContext.Session.SetString(WorkflowSessionKey, JsonSerializer.Serialize(project, JsonOptions));
    }

    private void SetCurrentProject(InventionProject project)
    {
        CurrentProject = project;
        Idea = project.Idea;
        ProjectName = project.Name;
        WriteWorkflowToSession(project);
    }

    private static string BuildProjectName(string idea)
    {
        var singleLine = string.Join(' ', idea.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return singleLine.Length <= 64 ? singleLine : singleLine[..61] + "...";
    }

    private static string NormalizeSection(string? section)
    {
        var allowedSections = new[] { "analysis", "design", "materials", "construction", "cost", "supplier", "my-projects" };
        return allowedSections.Contains(section, StringComparer.OrdinalIgnoreCase)
            ? section!.ToLowerInvariant()
            : "analysis";
    }

    private static string NormalizeWorkflowSection(string? section)
    {
        var normalized = NormalizeSection(section);
        return normalized == "my-projects" ? "analysis" : normalized;
    }
}
