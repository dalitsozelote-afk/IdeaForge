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
    public string AiMode { get; set; } = "legacy";
    public string AiModel { get; set; } = "";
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
    [JsonPropertyName("needs_clarification")]
    public bool NeedsClarification { get; set; }
    [JsonPropertyName("clarification_question")]
    public string ClarificationQuestion { get; set; } = "";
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
    [JsonPropertyName("blueprint_type")]
    public string BlueprintType { get; set; } = "component_map";
    [JsonPropertyName("design_summary")]
    public string DesignSummary { get; set; } = "";
    [JsonPropertyName("physical_structure")]
    public string PhysicalStructure { get; set; } = "";
    public string Note { get; set; } = "";
    public string Status { get; set; } = "";
    [JsonPropertyName("power_sources")]
    public List<string> PowerSources { get; set; } = new();
    public List<string> Sensors { get; set; } = new();
    public List<string> Controllers { get; set; } = new();
    [JsonPropertyName("operating_sequence")]
    public List<string> OperatingSequence { get; set; } = new();
    public List<DesignComponent> Components { get; set; } = new();
    public List<DesignConnection> Connections { get; set; } = new();
}

public sealed class DesignComponent
{
    public string Name { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string Role { get; set; } = "structure";
    public int X { get; set; }
    public int Y { get; set; }
}

public sealed class DesignConnection
{
    [JsonPropertyName("from_index")]
    public int FromIndex { get; set; }

    [JsonPropertyName("to_index")]
    public int ToIndex { get; set; }

    public string Label { get; set; } = "";
    [JsonPropertyName("connection_type")]
    public string ConnectionType { get; set; } = "mechanical";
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
    [JsonPropertyName("bill_of_materials")]
    public List<BillOfMaterialsItem> BillOfMaterials { get; set; } = new();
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
    [JsonPropertyName("safety_considerations")]
    public List<string> SafetyConsiderations { get; set; } = new();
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
    [JsonPropertyName("priced_material_subtotal")]
    public decimal PricedMaterialSubtotal { get; set; }
    [JsonPropertyName("priced_item_count")]
    public int PricedItemCount { get; set; }
    [JsonPropertyName("unpriced_item_count")]
    public int UnpricedItemCount { get; set; }
    [JsonPropertyName("labour_cost")]
    public decimal? LabourCost { get; set; }
    [JsonPropertyName("labour_price_status")]
    public string LabourPriceStatus { get; set; } = "unavailable";
    [JsonPropertyName("transport_cost")]
    public decimal? TransportCost { get; set; }
    [JsonPropertyName("transport_price_status")]
    public string TransportPriceStatus { get; set; } = "unavailable";
    [JsonPropertyName("project_total")]
    public decimal? ProjectTotal { get; set; }
    [JsonPropertyName("is_complete")]
    public bool IsComplete { get; set; }
    public List<CostItem> Items { get; set; } = new();
}

public sealed class BillOfMaterialsItem
{
    public string Name { get; set; } = "";
    public string Specification { get; set; } = "";
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = "";
    public string Reason { get; set; } = "";
    [JsonPropertyName("supplier_search_terms")]
    public string SupplierSearchTerms { get; set; } = "";
    [JsonPropertyName("unit_price")]
    public decimal? UnitPrice { get; set; }
    [JsonPropertyName("total_price")]
    public decimal? TotalPrice { get; set; }
    public string Currency { get; set; } = "MWK";
    public string Supplier { get; set; } = "";
    [JsonPropertyName("product_link")]
    public string ProductLink { get; set; } = "";
    [JsonPropertyName("price_source")]
    public string PriceSource { get; set; } = "";
    [JsonPropertyName("price_checked_at")]
    public DateTimeOffset? PriceCheckedAt { get; set; }
    [JsonPropertyName("price_status")]
    public string PriceStatus { get; set; } = "unavailable";
}

public sealed class DevelopmentPlanResult
{
    public bool Success { get; set; }
    [JsonPropertyName("original_idea")]
    public string OriginalIdea { get; set; } = "";
    public string Title { get; set; } = "";
    public string Category { get; set; } = "other";
    public AnalysisResult Analysis { get; set; } = new();
    public DesignResult Design { get; set; } = new();
    public MaterialsResult Materials { get; set; } = new();
    public ConstructionResult Construction { get; set; } = new();
    public CostEstimate Costs { get; set; } = new();
    [JsonPropertyName("ai_mode")]
    public string AiMode { get; set; } = "";
    public string Model { get; set; } = "";
    public string Status { get; set; } = "";
    [JsonPropertyName("supplier_message")]
    public string SupplierMessage { get; set; } = "";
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
    [JsonPropertyName("checked_at")]
    public DateTimeOffset? CheckedAt { get; set; }
}
