using System.Text.Json.Serialization;

namespace PCF.API.Modules.GlobalDto.cs;

public class Pagination
{
    [JsonPropertyName("total_pages")]
    public int TotalPages { get; set; }
    
    [JsonPropertyName("page")]
    public int Page { get; set; }
    
    [JsonPropertyName("limit")]
    public int Limit { get; set; }
    
    [JsonPropertyName("total_items")]
    public int TotalItems { get; set; }
    
    [JsonPropertyName("page_total_items")]
    public int PageTotalItems { get; set; }
    
    [JsonPropertyName("has_next")]
    public bool HasNext { get; set; }
    
    [JsonPropertyName("has_previous")]
    public bool HasPrevious { get; set; }
}