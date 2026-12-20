using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Web.Framework.Models;
using Nop.Web.Framework.Mvc.ModelBinding;

namespace Nop.Plugin.Widgets.BaristaAI.Models;

/// <summary>
/// Represents the plugin configuration model
/// </summary>
public record ConfigurationModel : BaseNopModel
{
    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.Enabled")]
    public bool Enabled { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.Provider")]
    public int ProviderId { get; set; }
    public IList<SelectListItem> AvailableProviders { get; set; } = new List<SelectListItem>();

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.ApiKey")]
    public string ApiKey { get; set; }
    public bool HasApiKey { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.Model")]
    public string ModelName { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.ApiBaseUrl")]
    public string ApiBaseUrl { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.Temperature")]
    public decimal Temperature { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.MaxProductsPerAnswer")]
    public int MaxProductsPerAnswer { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.ShareCouponCodes")]
    public bool ShareCouponCodes { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.LogConversations")]
    public bool LogConversations { get; set; }

    [NopResourceDisplayName("Plugins.Widgets.BaristaAI.Fields.KnowledgeBase")]
    public string KnowledgeBase { get; set; }

    public int TotalConversations { get; set; }

    public int ConversationsLast7Days { get; set; }

    public IList<ChatLogModel> RecentConversations { get; set; } = new List<ChatLogModel>();

    public IList<TopProductModel> TopRecommendedProducts { get; set; } = new List<TopProductModel>();
}

/// <summary>
/// Represents a logged conversation row in the admin page
/// </summary>
public record ChatLogModel
{
    public DateTime CreatedOn { get; set; }

    public string Customer { get; set; }

    public string Question { get; set; }

    public string Answer { get; set; }

    public string Engine { get; set; }

    public int ProductsCount { get; set; }
}

/// <summary>
/// Represents a product that Barista AI recommended often
/// </summary>
public record TopProductModel
{
    public int ProductId { get; set; }

    public string Name { get; set; }

    public int Count { get; set; }
}
