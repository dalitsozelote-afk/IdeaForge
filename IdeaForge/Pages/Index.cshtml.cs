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

    public IndexModel(IHttpClientFactory httpClientFactory, InventionProjectStore projectStore)
    {
        _httpClientFactory = httpClientFactory;
        _projectStore = projectStore;
    }

    [BindProperty]
    public string Idea { get; set; } = "";

    [BindProperty]
    public string ProjectName { get; set; } = "";

    public string Section { get; private set; } = "analysis";
    public string Message { get; private set; } = "";
    public InventionProject? CurrentProject { get; private set; }
    public IReadOnlyList<InventionProject> SavedProjects { get; private set; } = Array.Empty<InventionProject>();

    public async Task OnGetAsync(string? section, Guid? projectId)
    {
        Section = NormalizeSection(section);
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
            project.Analysis = await PostAsync<AnalysisResult>(client, "/analyze", project.Idea);
            project.Design = await PostAsync<DesignResult>(client, "/design", project.Idea);
            project.Materials = await PostAsync<MaterialsResult>(client, "/materials", project.Idea);
            project.Construction = await PostAsync<ConstructionResult>(client, "/construction", project.Idea);
            project.Costs = await PostAsync<CostEstimate>(client, "/cost", project.Idea);
            project.Category = project.Design.Category;

            try
            {
                var priceResponse = await client.GetAsync("http://127.0.0.1:8000/online-prices", HttpContext.RequestAborted);
                if (priceResponse.IsSuccessStatusCode)
                {
                    var prices = await priceResponse.Content.ReadFromJsonAsync<SupplierPricesResult>(JsonOptions, HttpContext.RequestAborted);
                    if (prices?.Success == true)
                    {
                        project.SupplierProducts = prices.Products;
                    }
                    else
                    {
                        project.SupplierMessage = prices?.Message ?? "Supplier prices are temporarily unavailable.";
                    }
                }
                else
                {
                    project.SupplierMessage = $"Supplier prices are temporarily unavailable (HTTP {(int)priceResponse.StatusCode}).";
                }
            }
            catch (HttpRequestException)
            {
                project.SupplierMessage = "Supplier prices could not be reached. The rest of your invention plan is available.";
            }

            WriteWorkflowToSession(project);
            SetCurrentProject(project);
            Section = "analysis";
            return Page();
        }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or InvalidOperationException)
        {
            Message = $"Could not generate the complete invention plan: {exception.Message}";
            return Page();
        }
    }

    public async Task<IActionResult> OnPostSaveProjectAsync()
    {
        var project = ReadWorkflowFromSession();
        if (project is null)
        {
            Message = "There is no generated invention plan to save. Submit an idea first.";
            Section = "analysis";
            return Page();
        }

        project.Name = string.IsNullOrWhiteSpace(ProjectName) ? BuildProjectName(project.Idea) : ProjectName.Trim();
        project.SavedAt = DateTimeOffset.UtcNow;

        try
        {
            await _projectStore.SaveAsync(project, HttpContext.RequestAborted);
            WriteWorkflowToSession(project);
            SetCurrentProject(project);
            Section = "my-projects";
            SavedProjects = await _projectStore.GetAllAsync(HttpContext.RequestAborted);
            Message = "Project saved to My Projects.";
            return Page();
        }
        catch (IOException exception)
        {
            Message = $"Could not save your project: {exception.Message}";
            SetCurrentProject(project);
            Section = "analysis";
            return Page();
        }
    }

    private async Task<T> PostAsync<T>(HttpClient client, string path, string idea)
    {
        using var response = await client.PostAsJsonAsync(
            $"http://127.0.0.1:8000{path}",
            new { idea },
            HttpContext.RequestAborted);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"{path} returned HTTP {(int)response.StatusCode}.");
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
}
