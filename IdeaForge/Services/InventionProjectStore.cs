using System.Text.Json;
using IdeaForge.Models;

namespace IdeaForge.Services;

public sealed class InventionProjectStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly SemaphoreSlim _gate = new(1, 1);

    public InventionProjectStore(IWebHostEnvironment environment, IConfiguration configuration)
    {
        var configuredPath = configuration["IdeaForge:ProjectStorePath"];
        _filePath = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(environment.ContentRootPath, "App_Data", "invention-projects.json")
            : Path.GetFullPath(configuredPath);
    }

    public async Task<IReadOnlyList<InventionProject>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var projects = await ReadAllAsync(cancellationToken);
            return projects
                .OrderByDescending(project => project.SavedAt)
                .ToArray();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<InventionProject?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var projects = await ReadAllAsync(cancellationToken);
            return projects.FirstOrDefault(project => project.Id == id);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SaveAsync(InventionProject project, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var projects = await ReadAllAsync(cancellationToken);
            var existingIndex = projects.FindIndex(item => item.Id == project.Id);
            if (existingIndex >= 0)
            {
                projects[existingIndex] = project;
            }
            else
            {
                projects.Add(project);
            }

            var directory = Path.GetDirectoryName(_filePath)
                ?? throw new InvalidOperationException("The project store path must include a directory.");
            Directory.CreateDirectory(directory);

            var temporaryPath = $"{_filePath}.{Guid.NewGuid():N}.tmp";
            var serialized = JsonSerializer.Serialize(projects, JsonOptions);
            await File.WriteAllTextAsync(temporaryPath, serialized, cancellationToken);
            File.Move(temporaryPath, _filePath, overwrite: true);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<List<InventionProject>> ReadAllAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            return new List<InventionProject>();
        }

        await using var stream = File.OpenRead(_filePath);
        return await JsonSerializer.DeserializeAsync<List<InventionProject>>(stream, JsonOptions, cancellationToken)
            ?? throw new JsonException("The saved project file did not contain a project list.");
    }
}
