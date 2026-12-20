using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Nop.Web.Framework;
using Nop.Web.Framework.Mvc.Routing;
using Nop.Web.Infrastructure;

namespace Nop.Plugin.Widgets.BaristaAI.Infrastructure;

/// <summary>
/// Registers plugin routes
/// </summary>
public class RouteProvider : BaseRouteProvider, IRouteProvider
{
    public void RegisterRoutes(IEndpointRouteBuilder endpointRouteBuilder)
    {
        var lang = GetLanguageRoutePattern();

        endpointRouteBuilder.MapControllerRoute(name: BaristaAIDefaults.AskRouteName,
            pattern: $"{lang}/barista-ai/ask",
            defaults: new { controller = "BaristaAI", action = "Ask" });

        endpointRouteBuilder.MapControllerRoute(name: BaristaAIDefaults.ConfigurationRouteName,
            pattern: "Admin/BaristaAI/Configure",
            defaults: new { controller = "WidgetsBaristaAI", action = "Configure", area = AreaNames.ADMIN });
    }

    public int Priority => 0;
}
