using Nop.Core.Configuration;
using Nop.Plugin.Widgets.BaristaAI.Domain;

namespace Nop.Plugin.Widgets.BaristaAI;

/// <summary>
/// Represents Barista AI settings
/// </summary>
public class BaristaAISettings : ISettings
{
    /// <summary>
    /// Gets or sets a value indicating whether the chat widget is shown in the store
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the AI provider
    /// </summary>
    public AiProvider Provider { get; set; }

    /// <summary>
    /// Gets or sets the API key of the selected provider
    /// </summary>
    public string ApiKey { get; set; }

    /// <summary>
    /// Gets or sets the model name (e.g. gemini-flash-latest)
    /// </summary>
    public string Model { get; set; }

    /// <summary>
    /// Gets or sets the base URL for OpenAI-compatible APIs (OpenAI, Groq, OpenRouter...)
    /// </summary>
    public string ApiBaseUrl { get; set; }

    /// <summary>
    /// Gets or sets the creativity of answers (0 - 1)
    /// </summary>
    public decimal Temperature { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of product cards in one answer
    /// </summary>
    public int MaxProductsPerAnswer { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the assistant may tell customers the active coupon codes
    /// </summary>
    public bool ShareCouponCodes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to save conversations so the admin can review them
    /// </summary>
    public bool LogConversations { get; set; }

    /// <summary>
    /// Gets or sets extra store knowledge (FAQ, policies, opening hours...) written by the admin
    /// </summary>
    public string KnowledgeBase { get; set; }

    /// <summary>
    /// Gets or sets the request timeout in seconds
    /// </summary>
    public int RequestTimeoutSeconds { get; set; }
}
