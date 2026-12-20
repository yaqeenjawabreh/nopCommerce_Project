using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Nop.Core;
using Nop.Plugin.Widgets.BaristaAI.Models;
using Nop.Services.Customers;
using Nop.Services.Localization;
using Nop.Web.Framework.Components;
using Nop.Web.Framework.Mvc.Routing;

namespace Nop.Plugin.Widgets.BaristaAI.Components;

/// <summary>
/// Renders the floating Barista AI chat on public pages
/// </summary>
public class BaristaAIViewComponent : NopViewComponent
{
    private readonly BaristaAISettings _settings;
    private readonly ICustomerService _customerService;
    private readonly ILocalizationService _localizationService;
    private readonly IWorkContext _workContext;

    public BaristaAIViewComponent(BaristaAISettings settings,
        ICustomerService customerService,
        ILocalizationService localizationService,
        IWorkContext workContext)
    {
        _settings = settings;
        _customerService = customerService;
        _localizationService = localizationService;
        _workContext = workContext;
    }

    public async Task<IViewComponentResult> InvokeAsync(string widgetZone, object additionalData)
    {
        if (!_settings.Enabled)
            return Content(string.Empty);

        var customer = await _workContext.GetCurrentCustomerAsync();
        var language = await _workContext.GetWorkingLanguageAsync();

        //the product page the customer is viewing (used to suggest complementary products)
        var productId = 0;
        if (string.Equals(HttpContext.GetRouteValue("controller")?.ToString(), "Product", StringComparison.InvariantCultureIgnoreCase))
            int.TryParse(HttpContext.GetRouteValue(NopRoutingDefaults.RouteValue.ProductId)?.ToString(), out productId);

        var model = new PublicInfoModel
        {
            ChatScope = $"{customer.Id}-{language.Id}-{(await _workContext.GetWorkingCurrencyAsync()).Id}",
            AskUrl = Url.RouteUrl(BaristaAIDefaults.AskRouteName),
            ProductId = productId,
            IsRtl = language.Rtl,
            CustomerName = await _customerService.IsRegisteredAsync(customer) ? customer.FirstName : string.Empty
        };

        if (productId > 0)
            model.StarterSuggestions.Add(await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.StarterProduct"));
        model.StarterSuggestions.Add(await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Starter1"));
        model.StarterSuggestions.Add(await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Starter2"));
        model.StarterSuggestions.Add(await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Starter3"));
        model.StarterSuggestions.Add(await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Starter4"));

        return View("~/Plugins/Widgets.BaristaAI/Views/PublicInfo.cshtml", model);
    }
}
