namespace Nop.Plugin.Widgets.BaristaAI.Models;

/// <summary>
/// Represents the chat widget model
/// </summary>
public record PublicInfoModel
{
    public string ChatScope { get; set; }

    public string AskUrl { get; set; }

    public int ProductId { get; set; }

    public bool IsRtl { get; set; }

    public string CustomerName { get; set; }

    public List<string> StarterSuggestions { get; set; } = new();
}
