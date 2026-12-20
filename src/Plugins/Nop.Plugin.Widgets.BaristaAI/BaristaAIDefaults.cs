namespace Nop.Plugin.Widgets.BaristaAI;

/// <summary>
/// Represents plugin constants
/// </summary>
public static class BaristaAIDefaults
{
    /// <summary>
    /// Plugin system name
    /// </summary>
    public static string SystemName => "Widgets.BaristaAI";

    /// <summary>
    /// Name of the public route that answers chat messages
    /// </summary>
    public static string AskRouteName => "Plugin.Widgets.BaristaAI.Ask";

    /// <summary>
    /// Name of the admin configuration route
    /// </summary>
    public static string ConfigurationRouteName => "Plugin.Widgets.BaristaAI.Configure";

    /// <summary>
    /// Name of the HTTP client used to call AI providers
    /// </summary>
    public static string HttpClientName => "BaristaAI";

    /// <summary>
    /// How many past messages are sent back to the AI model
    /// </summary>
    public static int MaxHistoryMessages => 10;

    /// <summary>
    /// Maximum length of one customer message
    /// </summary>
    public static int MaxMessageLength => 600;

    /// <summary>
    /// Fixed-rate shipping settings keys (Shipping.FixedByWeightByTotal plugin)
    /// </summary>
    public static string FixedRateSettingsKey => "ShippingRateComputationMethod.FixedByWeightByTotal.Rate.ShippingMethodId{0}";

    /// <summary>
    /// Fixed-rate shipping transit days settings key
    /// </summary>
    public static string TransitDaysSettingsKey => "ShippingRateComputationMethod.FixedByWeightByTotal.TransitDays.ShippingMethodId{0}";
}
