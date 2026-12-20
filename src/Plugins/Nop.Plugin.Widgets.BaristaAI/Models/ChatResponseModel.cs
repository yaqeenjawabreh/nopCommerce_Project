namespace Nop.Plugin.Widgets.BaristaAI.Models;

/// <summary>
/// Represents the assistant answer returned to the chat widget
/// </summary>
public record ChatResponseModel
{
    /// <summary>
    /// Gets or sets the answer text
    /// </summary>
    public string Reply { get; set; }

    /// <summary>
    /// Gets or sets the recommended products
    /// </summary>
    public List<ProductCardModel> Products { get; set; } = new();

    /// <summary>
    /// Gets or sets short follow-up suggestions the customer can tap
    /// </summary>
    public List<string> Suggestions { get; set; } = new();

    /// <summary>
    /// Gets or sets the engine that produced the answer
    /// </summary>
    public string Engine { get; set; }
}

/// <summary>
/// Represents a product card inside the chat
/// </summary>
public record ProductCardModel
{
    public int Id { get; set; }

    public string Name { get; set; }

    public string Price { get; set; }

    public string OldPrice { get; set; }

    public string Url { get; set; }

    public string ImageUrl { get; set; }

    public bool InStock { get; set; }

    public string AddToCartUrl { get; set; }
}
