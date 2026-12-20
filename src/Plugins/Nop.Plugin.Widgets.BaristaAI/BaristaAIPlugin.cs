using Nop.Core;
using Nop.Core.Domain.Cms;
using Nop.Plugin.Widgets.BaristaAI.Components;
using Nop.Plugin.Widgets.BaristaAI.Domain;
using Nop.Services.Cms;
using Nop.Services.Configuration;
using Nop.Services.Localization;
using Nop.Services.Plugins;
using Nop.Web.Framework.Infrastructure;

namespace Nop.Plugin.Widgets.BaristaAI;

/// <summary>
/// Represents the Barista AI widget plugin
/// </summary>
public class BaristaAIPlugin : BasePlugin, IWidgetPlugin
{
    #region Fields

    private readonly ILanguageService _languageService;
    private readonly ILocalizationService _localizationService;
    private readonly ISettingService _settingService;
    private readonly IWebHelper _webHelper;
    private readonly WidgetSettings _widgetSettings;

    #endregion

    #region Ctor

    public BaristaAIPlugin(ILanguageService languageService,
        ILocalizationService localizationService,
        ISettingService settingService,
        IWebHelper webHelper,
        WidgetSettings widgetSettings)
    {
        _languageService = languageService;
        _localizationService = localizationService;
        _settingService = settingService;
        _webHelper = webHelper;
        _widgetSettings = widgetSettings;
    }

    #endregion

    #region Resources

    private static Dictionary<string, string> EnglishResources => new()
    {
        ["Plugins.Widgets.BaristaAI.Title"] = "Barista AI",
        ["Plugins.Widgets.BaristaAI.Subtitle"] = "Your smart coffee assistant",
        ["Plugins.Widgets.BaristaAI.Open"] = "Chat with Barista AI",
        ["Plugins.Widgets.BaristaAI.Close"] = "Close",
        ["Plugins.Widgets.BaristaAI.Clear"] = "New chat",
        ["Plugins.Widgets.BaristaAI.Placeholder"] = "Ask about products, delivery, offers...",
        ["Plugins.Widgets.BaristaAI.Send"] = "Send",
        ["Plugins.Widgets.BaristaAI.Welcome"] = "Hi{0}! ☕ I'm Barista, the Hail & Bean assistant. Tell me what you like to brew, your budget, or ask me about delivery, payment, offers and your orders.",
        ["Plugins.Widgets.BaristaAI.Typing"] = "Barista is typing…",
        ["Plugins.Widgets.BaristaAI.AddToCart"] = "Add to cart",
        ["Plugins.Widgets.BaristaAI.Added"] = "Added ✓",
        ["Plugins.Widgets.BaristaAI.View"] = "View",
        ["Plugins.Widgets.BaristaAI.OutOfStock"] = "Out of stock",
        ["Plugins.Widgets.BaristaAI.Error"] = "Sorry, something went wrong. Please try again.",
        ["Plugins.Widgets.BaristaAI.Disclaimer"] = "AI assistant · answers may contain mistakes",
        ["Plugins.Widgets.BaristaAI.Starter1"] = "Help me choose a coffee maker",
        ["Plugins.Widgets.BaristaAI.Starter2"] = "A gift under 25 JD",
        ["Plugins.Widgets.BaristaAI.Starter3"] = "Any current offers?",
        ["Plugins.Widgets.BaristaAI.Starter4"] = "Where is my order?",
        ["Plugins.Widgets.BaristaAI.StarterProduct"] = "What goes well with this product?",

        ["Plugins.Widgets.BaristaAI.Configuration"] = "Barista AI settings",
        ["Plugins.Widgets.BaristaAI.Instructions"] = "Barista AI is an AI customer-support and shopping assistant. It reads live store data (products, prices, stock, categories, shipping, payment methods, active discounts, store pages and the logged-in customer's orders) and answers in Arabic or English. Without an API key it works in Offline mode (built-in rules). For real AI answers choose a provider and paste your API key, e.g. a free Gemini key from Google AI Studio (aistudio.google.com/apikey).",
        ["Plugins.Widgets.BaristaAI.Fields.Enabled"] = "Show chat in the store",
        ["Plugins.Widgets.BaristaAI.Fields.Enabled.Hint"] = "Show the Barista AI chat button on every page of the store.",
        ["Plugins.Widgets.BaristaAI.Fields.Provider"] = "AI provider",
        ["Plugins.Widgets.BaristaAI.Fields.Provider.Hint"] = "Offline uses the built-in assistant (no key needed). Gemini, OpenAI-compatible (OpenAI, Groq, OpenRouter…) and Claude need an API key.",
        ["Plugins.Widgets.BaristaAI.Fields.ApiKey"] = "API key",
        ["Plugins.Widgets.BaristaAI.Fields.ApiKey.Hint"] = "The secret key of the selected provider. It is stored in the store settings and never shown to customers. Leave empty to keep the saved key.",
        ["Plugins.Widgets.BaristaAI.Fields.ApiKey.Saved"] = "A key is saved. Leave empty to keep it.",
        ["Plugins.Widgets.BaristaAI.Fields.Model"] = "Model",
        ["Plugins.Widgets.BaristaAI.Fields.Model.Hint"] = "Model name. Leave empty to use the default of the selected provider.",
        ["Plugins.Widgets.BaristaAI.Fields.ApiBaseUrl"] = "API base URL",
        ["Plugins.Widgets.BaristaAI.Fields.ApiBaseUrl.Hint"] = "Only for OpenAI-compatible providers, e.g. https://api.openai.com/v1 or https://api.groq.com/openai/v1",
        ["Plugins.Widgets.BaristaAI.Fields.Temperature"] = "Creativity (temperature)",
        ["Plugins.Widgets.BaristaAI.Fields.Temperature.Hint"] = "0 = precise and consistent, 1 = more creative. 0.4 – 0.6 is recommended.",
        ["Plugins.Widgets.BaristaAI.Fields.MaxProductsPerAnswer"] = "Max products per answer",
        ["Plugins.Widgets.BaristaAI.Fields.MaxProductsPerAnswer.Hint"] = "Maximum number of product cards in one answer.",
        ["Plugins.Widgets.BaristaAI.Fields.ShareCouponCodes"] = "Share coupon codes",
        ["Plugins.Widgets.BaristaAI.Fields.ShareCouponCodes.Hint"] = "Allow the assistant to tell customers the codes of active discounts.",
        ["Plugins.Widgets.BaristaAI.Fields.LogConversations"] = "Save conversations",
        ["Plugins.Widgets.BaristaAI.Fields.LogConversations.Hint"] = "Save questions and answers so you can review what customers ask.",
        ["Plugins.Widgets.BaristaAI.Fields.KnowledgeBase"] = "Store knowledge base",
        ["Plugins.Widgets.BaristaAI.Fields.KnowledgeBase.Hint"] = "Extra information the assistant can use: FAQ, return policy, contact details, opening hours… Write it in Arabic and/or English.",
        ["Plugins.Widgets.BaristaAI.Test"] = "Test connection",
        ["Plugins.Widgets.BaristaAI.Test.Success"] = "Connection works. The AI answered: {0}",
        ["Plugins.Widgets.BaristaAI.Test.Failed"] = "Connection failed: {0}",
        ["Plugins.Widgets.BaristaAI.Stats"] = "Conversations",
        ["Plugins.Widgets.BaristaAI.Stats.Total"] = "Total questions",
        ["Plugins.Widgets.BaristaAI.Stats.Last7Days"] = "Last 7 days",
        ["Plugins.Widgets.BaristaAI.Stats.TopProducts"] = "Most recommended products",
        ["Plugins.Widgets.BaristaAI.Stats.Recent"] = "Latest questions",
        ["Plugins.Widgets.BaristaAI.Stats.Date"] = "Date",
        ["Plugins.Widgets.BaristaAI.Stats.Customer"] = "Customer",
        ["Plugins.Widgets.BaristaAI.Stats.Question"] = "Question",
        ["Plugins.Widgets.BaristaAI.Stats.Answer"] = "Answer",
        ["Plugins.Widgets.BaristaAI.Stats.Engine"] = "Engine",
        ["Plugins.Widgets.BaristaAI.Stats.None"] = "No conversations yet.",
        ["Plugins.Widgets.BaristaAI.Guest"] = "Guest"
    };

    private static Dictionary<string, string> ArabicResources => new()
    {
        ["Plugins.Widgets.BaristaAI.Title"] = "باريستا AI",
        ["Plugins.Widgets.BaristaAI.Subtitle"] = "مساعدك الذكي للقهوة",
        ["Plugins.Widgets.BaristaAI.Open"] = "احكي مع باريستا AI",
        ["Plugins.Widgets.BaristaAI.Close"] = "إغلاق",
        ["Plugins.Widgets.BaristaAI.Clear"] = "محادثة جديدة",
        ["Plugins.Widgets.BaristaAI.Placeholder"] = "اسأل عن المنتجات، التوصيل، العروض...",
        ["Plugins.Widgets.BaristaAI.Send"] = "إرسال",
        ["Plugins.Widgets.BaristaAI.Welcome"] = "أهلاً فيك{0}! ☕ أنا باريستا، مساعد هيل وبن. احكيلي شو بتحب تحضّر أو قديش ميزانيتك، أو اسألني عن التوصيل والدفع والعروض وطلباتك.",
        ["Plugins.Widgets.BaristaAI.Typing"] = "باريستا عم يكتب…",
        ["Plugins.Widgets.BaristaAI.AddToCart"] = "أضف للسلة",
        ["Plugins.Widgets.BaristaAI.Added"] = "تمت الإضافة ✓",
        ["Plugins.Widgets.BaristaAI.View"] = "عرض",
        ["Plugins.Widgets.BaristaAI.OutOfStock"] = "غير متوفر",
        ["Plugins.Widgets.BaristaAI.Error"] = "عذراً، صار في مشكلة. جرّب مرة ثانية.",
        ["Plugins.Widgets.BaristaAI.Disclaimer"] = "مساعد ذكي · ممكن يغلط أحياناً",
        ["Plugins.Widgets.BaristaAI.Starter1"] = "ساعدني أختار ماكينة قهوة",
        ["Plugins.Widgets.BaristaAI.Starter2"] = "هدية تحت 25 دينار",
        ["Plugins.Widgets.BaristaAI.Starter3"] = "شو العروض الحالية؟",
        ["Plugins.Widgets.BaristaAI.Starter4"] = "وين طلبي؟",
        ["Plugins.Widgets.BaristaAI.StarterProduct"] = "شو بيلزمني مع هالمنتج؟",

        ["Plugins.Widgets.BaristaAI.Configuration"] = "إعدادات باريستا AI",
        ["Plugins.Widgets.BaristaAI.Instructions"] = "باريستا AI مساعد ذكي لخدمة العملاء والتسوّق. بيقرأ بيانات المتجر الحية (المنتجات، الأسعار، المخزون، الأقسام، الشحن، طرق الدفع، الخصومات الفعّالة، صفحات المتجر وطلبات الزبون المسجّل) وبيجاوب بالعربي والإنجليزي. بدون مفتاح API بيشتغل بوضع Offline (قواعد مدمجة). للإجابات بالذكاء الاصطناعي اختر المزوّد والصق مفتاح API، مثلاً مفتاح Gemini مجاني من Google AI Studio (aistudio.google.com/apikey).",
        ["Plugins.Widgets.BaristaAI.Fields.Enabled"] = "إظهار الشات بالمتجر",
        ["Plugins.Widgets.BaristaAI.Fields.Enabled.Hint"] = "إظهار زر باريستا AI بكل صفحات المتجر.",
        ["Plugins.Widgets.BaristaAI.Fields.Provider"] = "مزوّد الذكاء الاصطناعي",
        ["Plugins.Widgets.BaristaAI.Fields.Provider.Hint"] = "Offline بيستخدم المساعد المدمج (بدون مفتاح). Gemini و OpenAI-compatible و Claude بدهم مفتاح API.",
        ["Plugins.Widgets.BaristaAI.Fields.ApiKey"] = "مفتاح API",
        ["Plugins.Widgets.BaristaAI.Fields.ApiKey.Hint"] = "المفتاح السري للمزوّد. بينحفظ بإعدادات المتجر وما بيظهر للزبائن أبداً. اتركه فاضي عشان تحافظ على المفتاح المحفوظ.",
        ["Plugins.Widgets.BaristaAI.Fields.ApiKey.Saved"] = "في مفتاح محفوظ. اتركه فاضي للإبقاء عليه.",
        ["Plugins.Widgets.BaristaAI.Fields.Model"] = "النموذج (Model)",
        ["Plugins.Widgets.BaristaAI.Fields.Model.Hint"] = "اسم النموذج. اتركه فاضي لاستخدام النموذج الافتراضي للمزوّد.",
        ["Plugins.Widgets.BaristaAI.Fields.ApiBaseUrl"] = "رابط الـ API",
        ["Plugins.Widgets.BaristaAI.Fields.ApiBaseUrl.Hint"] = "فقط لمزوّدي OpenAI-compatible، مثل https://api.openai.com/v1 أو https://api.groq.com/openai/v1",
        ["Plugins.Widgets.BaristaAI.Fields.Temperature"] = "الإبداع (Temperature)",
        ["Plugins.Widgets.BaristaAI.Fields.Temperature.Hint"] = "0 = دقيق وثابت، 1 = إبداعي أكثر. المستحسن 0.4 – 0.6.",
        ["Plugins.Widgets.BaristaAI.Fields.MaxProductsPerAnswer"] = "أقصى عدد منتجات بالرد",
        ["Plugins.Widgets.BaristaAI.Fields.MaxProductsPerAnswer.Hint"] = "أقصى عدد بطاقات منتجات بالرد الواحد.",
        ["Plugins.Widgets.BaristaAI.Fields.ShareCouponCodes"] = "مشاركة أكواد الخصم",
        ["Plugins.Widgets.BaristaAI.Fields.ShareCouponCodes.Hint"] = "السماح للمساعد إنه يحكي للزبائن أكواد الخصومات الفعّالة.",
        ["Plugins.Widgets.BaristaAI.Fields.LogConversations"] = "حفظ المحادثات",
        ["Plugins.Widgets.BaristaAI.Fields.LogConversations.Hint"] = "حفظ الأسئلة والأجوبة عشان تشوف شو بيسألوا الزبائن.",
        ["Plugins.Widgets.BaristaAI.Fields.KnowledgeBase"] = "قاعدة معرفة المتجر",
        ["Plugins.Widgets.BaristaAI.Fields.KnowledgeBase.Hint"] = "معلومات إضافية بيستخدمها المساعد: أسئلة شائعة، سياسة الإرجاع، معلومات التواصل، أوقات الدوام… بالعربي و/أو الإنجليزي.",
        ["Plugins.Widgets.BaristaAI.Test"] = "اختبار الاتصال",
        ["Plugins.Widgets.BaristaAI.Test.Success"] = "الاتصال شغّال. رد الذكاء الاصطناعي: {0}",
        ["Plugins.Widgets.BaristaAI.Test.Failed"] = "فشل الاتصال: {0}",
        ["Plugins.Widgets.BaristaAI.Stats"] = "المحادثات",
        ["Plugins.Widgets.BaristaAI.Stats.Total"] = "مجموع الأسئلة",
        ["Plugins.Widgets.BaristaAI.Stats.Last7Days"] = "آخر 7 أيام",
        ["Plugins.Widgets.BaristaAI.Stats.TopProducts"] = "أكثر المنتجات اللي رشّحها",
        ["Plugins.Widgets.BaristaAI.Stats.Recent"] = "آخر الأسئلة",
        ["Plugins.Widgets.BaristaAI.Stats.Date"] = "التاريخ",
        ["Plugins.Widgets.BaristaAI.Stats.Customer"] = "الزبون",
        ["Plugins.Widgets.BaristaAI.Stats.Question"] = "السؤال",
        ["Plugins.Widgets.BaristaAI.Stats.Answer"] = "الرد",
        ["Plugins.Widgets.BaristaAI.Stats.Engine"] = "المحرّك",
        ["Plugins.Widgets.BaristaAI.Stats.None"] = "لسا ما في محادثات.",
        ["Plugins.Widgets.BaristaAI.Guest"] = "زائر"
    };

    #endregion

    #region Methods

    /// <summary>
    /// Gets widget zones where this widget should be rendered
    /// </summary>
    public Task<IList<string>> GetWidgetZonesAsync()
    {
        return Task.FromResult<IList<string>>(new List<string> { PublicWidgetZones.BodyEndHtmlTagBefore });
    }

    /// <summary>
    /// Gets a configuration page URL
    /// </summary>
    public override string GetConfigurationPageUrl()
    {
        return $"{_webHelper.GetStoreLocation()}Admin/BaristaAI/Configure";
    }

    /// <summary>
    /// Gets a type of a view component for displaying widget
    /// </summary>
    public Type GetWidgetViewComponent(string widgetZone)
    {
        return typeof(BaristaAIViewComponent);
    }

    /// <summary>
    /// Gets a value indicating whether to hide this plugin on the widget list page in the admin area
    /// </summary>
    public bool HideInWidgetList => false;

    /// <summary>
    /// Install plugin
    /// </summary>
    public override async Task InstallAsync()
    {
        await _settingService.SaveSettingAsync(new BaristaAISettings
        {
            Enabled = true,
            Provider = AiProvider.Offline,
            Model = string.Empty,
            ApiBaseUrl = "https://api.openai.com/v1",
            Temperature = 0.5m,
            MaxProductsPerAnswer = 4,
            ShareCouponCodes = true,
            LogConversations = true,
            RequestTimeoutSeconds = 30,
            KnowledgeBase = "Hail & Bean (هيل وبن) is an online store for coffee tools and supplies based in Amman, Jordan. Slogan: \"From Bean to Cup\" / \"كل اللي بتحتاجه لفنجانك\".\n" +
                "- We deliver to all governorates of Jordan. Orders are prepared within 24 hours.\n" +
                "- Returns: unused items in their original packaging can be returned or exchanged within 14 days of delivery. Coffee and syrups can't be returned once opened.\n" +
                "- Customers can create an account to track their orders from \"My account > Orders\".\n" +
                "- For any other question customers can use the Contact us page."
        });

        if (!_widgetSettings.ActiveWidgetSystemNames.Contains(BaristaAIDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Add(BaristaAIDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        //English for every language, then Arabic texts for Arabic languages
        await _localizationService.AddOrUpdateLocaleResourceAsync(EnglishResources);
        foreach (var language in await _languageService.GetAllLanguagesAsync(true))
        {
            if (language.UniqueSeoCode.Equals("ar", StringComparison.InvariantCultureIgnoreCase) || language.LanguageCulture.StartsWith("ar", StringComparison.InvariantCultureIgnoreCase))
                await _localizationService.AddOrUpdateLocaleResourceAsync(ArabicResources, language.Id);
        }

        await base.InstallAsync();
    }

    /// <summary>
    /// Uninstall plugin
    /// </summary>
    public override async Task UninstallAsync()
    {
        if (_widgetSettings.ActiveWidgetSystemNames.Contains(BaristaAIDefaults.SystemName))
        {
            _widgetSettings.ActiveWidgetSystemNames.Remove(BaristaAIDefaults.SystemName);
            await _settingService.SaveSettingAsync(_widgetSettings);
        }

        await _settingService.DeleteSettingAsync<BaristaAISettings>();
        await _localizationService.DeleteLocaleResourcesAsync("Plugins.Widgets.BaristaAI");

        await base.UninstallAsync();
    }

    #endregion
}
