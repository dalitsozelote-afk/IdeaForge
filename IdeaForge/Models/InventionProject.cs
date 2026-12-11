using System.Text.Json.Serialization;

namespace IdeaForge.Models;

public sealed class InventionProject
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Idea { get; set; } = "";
    public string Category { get; set; } = "other";
    public DateTimeOffset SavedAt { get; set; }
    public AnalysisResult Analysis { get; set; } = new();
    public DesignResult Design { get; set; } = new();
    public MaterialsResult Materials { get; set; } = new();
    public ConstructionResult Construction { get; set; } = new();
    public CostEstimate Costs { get; set; } = new();
    public List<SupplierProduct> SupplierProducts { get; set; } = new();
    public string SupplierMessage { get; set; } = "";
}

public sealed class AnalysisResult
{
    public bool Success { get; set; }
    public string Problem { get; set; } = "";
    public string Solution { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string Status { get; set; } = "";
    public string Category { get; set; } = "other";
    [JsonPropertyName("analysis_method")]
    public string AnalysisMethod { get; set; } = "rule-based";
    public List<string> Improvements { get; set; } = new();
}

public sealed class DesignResult
{
    public bool Success { get; set; }
    public string Category { get; set; } = "other";
    [JsonPropertyName("design_title")]
    public string DesignTitle { get; set; } = "";
    [JsonPropertyName("design_type")]
    public string DesignType { get; set; } = "other";
    [JsonPropertyName("design_summary")]
    public string DesignSummary { get; set; } = "";
    public string Note { get; set; } = "";
    public string Status { get; set; } = "";
    public List<DesignComponent> Components { get; set; } = new();
}

public sealed class DesignComponent
{
    public string Name { get; set; } = "";
    public string Purpose { get; set; } = "";
}

public sealed class MaterialsResult
{
    public bool Success { get; set; }
    [JsonPropertyName("materials_title")]
    public string MaterialsTitle { get; set; } = "";
    public string Category { get; set; } = "other";
    public string Note { get; set; } = "";
    public string Status { get; set; } = "";
    public List<string> Materials { get; set; } = new();
}

public sealed class ConstructionResult
{
    public bool Success { get; set; }
    [JsonPropertyName("guide_title")]
    public string GuideTitle { get; set; } = "";
    public string Category { get; set; } = "other";
    public string Note { get; set; } = "";
    public string Status { get; set; } = "";
    public List<string> Steps { get; set; } = new();
}

public sealed class CostEstimate
{
    public bool Success { get; set; }
    [JsonPropertyName("cost_title")]
    public string CostTitle { get; set; } = "";
    public string Category { get; set; } = "other";
    public string Currency { get; set; } = "MWK";
    [JsonPropertyName("estimate_type")]
    public string EstimateType { get; set; } = "illustrative rule-based estimate";
    public string Note { get; set; } = "";
    public string Status { get; set; } = "";
    [JsonPropertyName("total_estimated_cost")]
    public decimal TotalEstimatedCost { get; set; }
    public List<CostItem> Items { get; set; } = new();
}

public sealed class SupplierPricesResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public string Error { get; set; } = "";
    public List<SupplierProduct> Products { get; set; } = new();
}

public sealed class CostItem
{
    public string Item { get; set; } = "";
    [JsonPropertyName("estimated_cost")]
    public decimal EstimatedCost { get; set; }
}

public sealed class SupplierProduct
{
    public string Product { get; set; } = "";
    public decimal Price { get; set; }
    public string Currency { get; set; } = "MWK";
    public string Supplier { get; set; } = "";
    [JsonPropertyName("product_source")]
    public string ProductSource { get; set; } = "";
}
