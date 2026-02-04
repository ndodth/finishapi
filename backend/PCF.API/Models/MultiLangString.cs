
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace PCF.API.Models;

public class MultiLangString
{
    [JsonPropertyName("th")]
    [MaxLength(250)]
    public string? Th { get; init; } = string.Empty;

    [JsonPropertyName("en")]
    [MaxLength(250)]
    public string? En { get; init; } = string.Empty;
}
