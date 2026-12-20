using Nop.Core;

namespace Nop.Plugin.Widgets.BaristaAI.Domain;

/// <summary>
/// Represents one question/answer exchange with Barista AI
/// </summary>
public class BaristaChatLog : BaseEntity
{
    /// <summary>
    /// Gets or sets the store identifier
    /// </summary>
    public int StoreId { get; set; }

    /// <summary>
    /// Gets or sets the customer identifier
    /// </summary>
    public int CustomerId { get; set; }

    /// <summary>
    /// Gets or sets the language identifier
    /// </summary>
    public int LanguageId { get; set; }

    /// <summary>
    /// Gets or sets the customer question
    /// </summary>
    public string Question { get; set; }

    /// <summary>
    /// Gets or sets the assistant answer
    /// </summary>
    public string Answer { get; set; }

    /// <summary>
    /// Gets or sets the recommended product identifiers (comma separated)
    /// </summary>
    public string ProductIds { get; set; }

    /// <summary>
    /// Gets or sets the engine that answered (Gemini, Claude, Offline...)
    /// </summary>
    public string Engine { get; set; }

    /// <summary>
    /// Gets or sets the date and time of the exchange
    /// </summary>
    public DateTime CreatedOnUtc { get; set; }
}
