namespace Nop.Plugin.Widgets.BaristaAI.Models;

/// <summary>
/// Represents a message sent by the chat widget
/// </summary>
public record ChatRequestModel
{
    /// <summary>
    /// Gets or sets the customer message
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the identifier of the product page the customer is viewing (0 if none)
    /// </summary>
    public int ProductId { get; set; }

    /// <summary>
    /// Gets or sets the previous messages of this conversation
    /// </summary>
    public List<ChatHistoryItem> History { get; set; } = new();
}

/// <summary>
/// Represents one previous message of the conversation
/// </summary>
public record ChatHistoryItem
{
    /// <summary>
    /// Gets or sets the role: "user" or "assistant"
    /// </summary>
    public string Role { get; set; }

    /// <summary>
    /// Gets or sets the text
    /// </summary>
    public string Text { get; set; }
}
