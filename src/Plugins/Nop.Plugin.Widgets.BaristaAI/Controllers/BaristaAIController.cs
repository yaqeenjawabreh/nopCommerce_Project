using Microsoft.AspNetCore.Mvc;
using Nop.Plugin.Widgets.BaristaAI.Models;
using Nop.Plugin.Widgets.BaristaAI.Services;
using Nop.Services.Localization;
using Nop.Services.Logging;
using Nop.Web.Controllers;

namespace Nop.Plugin.Widgets.BaristaAI.Controllers;

/// <summary>
/// Public endpoint used by the chat widget
/// </summary>
public class BaristaAIController : BasePublicController
{
    private readonly BaristaAIService _baristaAIService;
    private readonly BaristaAISettings _settings;
    private readonly ILocalizationService _localizationService;
    private readonly ILogger _logger;

    public BaristaAIController(BaristaAIService baristaAIService,
        BaristaAISettings settings,
        ILocalizationService localizationService,
        ILogger logger)
    {
        _baristaAIService = baristaAIService;
        _settings = settings;
        _localizationService = localizationService;
        _logger = logger;
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Ask([FromBody] ChatRequestModel model)
    {
        if (!_settings.Enabled)
            return NotFound();

        try
        {
            var response = await _baristaAIService.AskAsync(model, Url);
            return Json(response);
        }
        catch (Exception exception)
        {
            await _logger.ErrorAsync("Barista AI: error while answering a message", exception);
            return Json(new ChatResponseModel
            {
                Reply = await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Error"),
                Engine = "error"
            });
        }
    }
}
