namespace Nop.Plugin.Widgets.BaristaAI.Domain;

/// <summary>
/// Represents the AI provider used to generate answers
/// </summary>
public enum AiProvider
{
    /// <summary>
    /// No external AI: the built-in offline assistant answers using store data and rules
    /// </summary>
    Offline = 0,

    /// <summary>
    /// Google Gemini API (Google AI Studio key)
    /// </summary>
    Gemini = 10,

    /// <summary>
    /// Any OpenAI-compatible chat completions API (OpenAI, Groq, OpenRouter...)
    /// </summary>
    OpenAiCompatible = 20,

    /// <summary>
    /// Anthropic Claude API
    /// </summary>
    Claude = 30
}
