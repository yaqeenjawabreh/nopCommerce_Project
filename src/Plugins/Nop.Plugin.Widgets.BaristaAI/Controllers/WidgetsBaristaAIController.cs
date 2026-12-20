using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Nop.Core;
using Nop.Data;
using Nop.Plugin.Widgets.BaristaAI.Domain;
using Nop.Plugin.Widgets.BaristaAI.Models;
using Nop.Plugin.Widgets.BaristaAI.Services;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Helpers;
using Nop.Services.Localization;
using Nop.Services.Messages;
using Nop.Services.Security;
using Nop.Web.Framework;
using Nop.Web.Framework.Controllers;
using Nop.Web.Framework.Mvc.Filters;

namespace Nop.Plugin.Widgets.BaristaAI.Controllers;

[AuthorizeAdmin]
[Area(AreaNames.ADMIN)]
[AutoValidateAntiforgeryToken]
public class WidgetsBaristaAIController : BasePluginController
{
    #region Fields

    private readonly BaristaAIService _baristaAIService;
    private readonly ICustomerService _customerService;
    private readonly IDateTimeHelper _dateTimeHelper;
    private readonly ILocalizationService _localizationService;
    private readonly INotificationService _notificationService;
    private readonly IProductService _productService;
    private readonly IRepository<BaristaChatLog> _chatLogRepository;
    private readonly ISettingService _settingService;
    private readonly IStoreContext _storeContext;

    #endregion

    #region Ctor

    public WidgetsBaristaAIController(BaristaAIService baristaAIService,
        ICustomerService customerService,
        IDateTimeHelper dateTimeHelper,
        ILocalizationService localizationService,
        INotificationService notificationService,
        IProductService productService,
        IRepository<BaristaChatLog> chatLogRepository,
        ISettingService settingService,
        IStoreContext storeContext)
    {
        _baristaAIService = baristaAIService;
        _customerService = customerService;
        _dateTimeHelper = dateTimeHelper;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _productService = productService;
        _chatLogRepository = chatLogRepository;
        _settingService = settingService;
        _storeContext = storeContext;
    }

    #endregion

    #region Utilities

    private async Task<ConfigurationModel> PrepareModelAsync(BaristaAISettings settings)
    {
        var model = new ConfigurationModel
        {
            Enabled = settings.Enabled,
            ProviderId = (int)settings.Provider,
            HasApiKey = !string.IsNullOrWhiteSpace(settings.ApiKey),
            ModelName = settings.Model,
            ApiBaseUrl = settings.ApiBaseUrl,
            Temperature = settings.Temperature,
            MaxProductsPerAnswer = settings.MaxProductsPerAnswer,
            ShareCouponCodes = settings.ShareCouponCodes,
            LogConversations = settings.LogConversations,
            KnowledgeBase = settings.KnowledgeBase
        };

        foreach (var provider in Enum.GetValues<AiProvider>())
        {
            var text = provider switch
            {
                AiProvider.Offline => "Offline (built-in, no API key)",
                AiProvider.Gemini => $"Google Gemini (default model: {AiClient.GetDefaultModel(provider)})",
                AiProvider.OpenAiCompatible => $"OpenAI-compatible: OpenAI / Groq / OpenRouter (default model: {AiClient.GetDefaultModel(provider)})",
                AiProvider.Claude => $"Anthropic Claude (default model: {AiClient.GetDefaultModel(provider)})",
                _ => provider.ToString()
            };
            model.AvailableProviders.Add(new SelectListItem(text, ((int)provider).ToString(), provider == settings.Provider));
        }

        //statistics
        var store = await _storeContext.GetActiveStoreScopeConfigurationAsync();
        var logs = _chatLogRepository.Table;
        if (store > 0)
            logs = logs.Where(log => log.StoreId == store);

        var weekAgo = DateTime.UtcNow.AddDays(-7);
        model.TotalConversations = logs.Count();
        model.ConversationsLast7Days = logs.Count(log => log.CreatedOnUtc >= weekAgo);

        var recent = logs.OrderByDescending(log => log.Id).Take(25).ToList();
        var customers = (await _customerService.GetCustomersByIdsAsync(recent.Select(log => log.CustomerId).Distinct().ToArray()))
            .ToDictionary(c => c.Id);
        var guest = await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Guest");

        foreach (var log in recent)
        {
            customers.TryGetValue(log.CustomerId, out var customer);
            model.RecentConversations.Add(new ChatLogModel
            {
                CreatedOn = await _dateTimeHelper.ConvertToUserTimeAsync(log.CreatedOnUtc, DateTimeKind.Utc),
                Customer = string.IsNullOrEmpty(customer?.Email) ? guest : customer.Email,
                Question = log.Question,
                Answer = log.Answer?.Length > 300 ? log.Answer[..300] + "…" : log.Answer,
                Engine = log.Engine,
                ProductsCount = string.IsNullOrEmpty(log.ProductIds) ? 0 : log.ProductIds.Split(',').Length
            });
        }

        var topIds = logs.OrderByDescending(log => log.Id).Take(2000).Select(log => log.ProductIds).ToList()
            .Where(ids => !string.IsNullOrEmpty(ids))
            .SelectMany(ids => ids.Split(','))
            .Select(id => int.TryParse(id, out var value) ? value : 0)
            .Where(id => id > 0)
            .GroupBy(id => id)
            .OrderByDescending(group => group.Count())
            .Take(5)
            .ToList();

        foreach (var group in topIds)
        {
            var product = await _productService.GetProductByIdAsync(group.Key);
            if (product != null)
                model.TopRecommendedProducts.Add(new TopProductModel { ProductId = product.Id, Name = product.Name, Count = group.Count() });
        }

        return model;
    }

    private static void Apply(ConfigurationModel model, BaristaAISettings settings)
    {
        settings.Enabled = model.Enabled;
        settings.Provider = Enum.IsDefined(typeof(AiProvider), model.ProviderId) ? (AiProvider)model.ProviderId : AiProvider.Offline;
        if (!string.IsNullOrWhiteSpace(model.ApiKey))
            settings.ApiKey = model.ApiKey.Trim();
        settings.Model = model.ModelName?.Trim();
        settings.ApiBaseUrl = model.ApiBaseUrl?.Trim();
        settings.Temperature = Math.Clamp(model.Temperature, 0, 1);
        settings.MaxProductsPerAnswer = Math.Clamp(model.MaxProductsPerAnswer, 1, 8);
        settings.ShareCouponCodes = model.ShareCouponCodes;
        settings.LogConversations = model.LogConversations;
        settings.KnowledgeBase = model.KnowledgeBase;
        if (settings.RequestTimeoutSeconds <= 0)
            settings.RequestTimeoutSeconds = 30;
    }

    #endregion

    #region Methods

    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure()
    {
        var settings = await _settingService.LoadSettingAsync<BaristaAISettings>();
        return View("~/Plugins/Widgets.BaristaAI/Views/Configure.cshtml", await PrepareModelAsync(settings));
    }

    [HttpPost, ActionName("Configure")]
    [FormValueRequired("save")]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> Configure(ConfigurationModel model)
    {
        var settings = await _settingService.LoadSettingAsync<BaristaAISettings>();
        Apply(model, settings);
        await _settingService.SaveSettingAsync(settings);
        await _settingService.ClearCacheAsync();

        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Admin.Plugins.Saved"));

        return RedirectToAction("Configure");
    }

    [HttpPost, ActionName("Configure")]
    [FormValueRequired("test")]
    [CheckPermission(StandardPermission.Configuration.MANAGE_WIDGETS)]
    public async Task<IActionResult> TestConnection(ConfigurationModel model)
    {
        //save first, so the test uses exactly what the admin sees
        var settings = await _settingService.LoadSettingAsync<BaristaAISettings>();
        Apply(model, settings);
        await _settingService.SaveSettingAsync(settings);
        await _settingService.ClearCacheAsync();

        if (settings.Provider == AiProvider.Offline)
        {
            _notificationService.WarningNotification("Offline mode does not use an external AI. Choose a provider and paste an API key to test.");
            return RedirectToAction("Configure");
        }

        var (success, message) = await _baristaAIService.TestConnectionAsync(settings);
        if (success)
            _notificationService.SuccessNotification(string.Format(await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Test.Success"), message));
        else
            _notificationService.ErrorNotification(string.Format(await _localizationService.GetResourceAsync("Plugins.Widgets.BaristaAI.Test.Failed"), message));

        return RedirectToAction("Configure");
    }

    #endregion
}
