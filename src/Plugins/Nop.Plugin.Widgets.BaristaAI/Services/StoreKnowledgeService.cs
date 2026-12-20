using Nop.Core;
using Nop.Core.Caching;
using Nop.Core.Domain.Catalog;
using Nop.Core.Domain.Customers;
using Nop.Core.Domain.Directory;
using Nop.Core.Domain.Discounts;
using Nop.Core.Domain.Localization;
using Nop.Core.Domain.Orders;
using Nop.Core.Domain.Shipping;
using Nop.Services.Catalog;
using Nop.Services.Configuration;
using Nop.Services.Customers;
using Nop.Services.Directory;
using Nop.Services.Discounts;
using Nop.Services.Localization;
using Nop.Services.Orders;
using Nop.Services.Payments;
using Nop.Services.Shipping;
using Nop.Services.Topics;

namespace Nop.Plugin.Widgets.BaristaAI.Services;

/// <summary>
/// Collects live store data (catalog, shipping, payment, discounts, policies, customer's own orders)
/// </summary>
public class StoreKnowledgeService
{
    #region Fields

    private static readonly CacheKey _knowledgeCacheKey = new("Nop.plugins.widgets.baristaai.knowledge-{0}-{1}-{2}-{3}", "Nop.plugins.widgets.baristaai.");

    private readonly BaristaAISettings _baristaSettings;
    private readonly ICategoryService _categoryService;
    private readonly ICurrencyService _currencyService;
    private readonly ICustomerService _customerService;
    private readonly IDiscountService _discountService;
    private readonly ILanguageService _languageService;
    private readonly ILocalizationService _localizationService;
    private readonly IOrderService _orderService;
    private readonly IPaymentPluginManager _paymentPluginManager;
    private readonly IPriceFormatter _priceFormatter;
    private readonly IProductService _productService;
    private readonly ISettingService _settingService;
    private readonly IShippingService _shippingService;
    private readonly IShoppingCartService _shoppingCartService;
    private readonly IStaticCacheManager _staticCacheManager;
    private readonly IStoreContext _storeContext;
    private readonly ITopicService _topicService;
    private readonly IWorkContext _workContext;
    private readonly ShippingSettings _shippingSettings;

    #endregion

    #region Ctor

    public StoreKnowledgeService(BaristaAISettings baristaSettings,
        ICategoryService categoryService,
        ICurrencyService currencyService,
        ICustomerService customerService,
        IDiscountService discountService,
        ILanguageService languageService,
        ILocalizationService localizationService,
        IOrderService orderService,
        IPaymentPluginManager paymentPluginManager,
        IPriceFormatter priceFormatter,
        IProductService productService,
        ISettingService settingService,
        IShippingService shippingService,
        IShoppingCartService shoppingCartService,
        IStaticCacheManager staticCacheManager,
        IStoreContext storeContext,
        ITopicService topicService,
        IWorkContext workContext,
        ShippingSettings shippingSettings)
    {
        _baristaSettings = baristaSettings;
        _categoryService = categoryService;
        _currencyService = currencyService;
        _customerService = customerService;
        _discountService = discountService;
        _languageService = languageService;
        _localizationService = localizationService;
        _orderService = orderService;
        _paymentPluginManager = paymentPluginManager;
        _priceFormatter = priceFormatter;
        _productService = productService;
        _settingService = settingService;
        _shippingService = shippingService;
        _shoppingCartService = shoppingCartService;
        _staticCacheManager = staticCacheManager;
        _storeContext = storeContext;
        _topicService = topicService;
        _workContext = workContext;
        _shippingSettings = shippingSettings;
    }

    #endregion

    #region Utilities

    private async Task<string> FormatAsync(decimal amountInPrimaryCurrency, Currency currency, Language language)
    {
        var converted = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(amountInPrimaryCurrency, currency);
        return await FormatForLanguageAsync(converted, currency.CurrencyCode, language);
    }

    /// <summary>
    /// Formats an amount (already in the given currency): the store format for Arabic,
    /// Latin digits for English (the dinar's display locale is Arabic, e.g. "22٫000 د.أ.")
    /// </summary>
    private async Task<string> FormatForLanguageAsync(decimal amount, string currencyCode, Language language)
    {
        if (language.UniqueSeoCode.Equals("ar", StringComparison.InvariantCultureIgnoreCase))
        {
            var currency = await _currencyService.GetCurrencyByCodeAsync(currencyCode);
            return currency != null
                ? await _priceFormatter.FormatPriceAsync(amount, true, currency, language.Id, false)
                : $"{amount:0.###} {currencyCode}";
        }

        var english = System.Globalization.CultureInfo.GetCultureInfo("en-US");
        return currencyCode?.ToUpperInvariant() switch
        {
            "JOD" => amount.ToString("#,0.000", english) + " JD",
            "USD" => "$" + amount.ToString("#,0.00", english),
            _ => amount.ToString("#,0.00", english) + " " + currencyCode
        };
    }

    private async Task<List<ProductInfo>> PrepareProductsAsync(int storeId, Currency currency, Language language, IList<Language> allLanguages)
    {
        var products = await _productService.SearchProductsAsync(storeId: storeId, visibleIndividuallyOnly: true, pageSize: 500);
        var result = new List<ProductInfo>();
        var categoryNames = new Dictionary<int, string>();

        foreach (var product in products)
        {
            var name = await _localizationService.GetLocalizedAsync(product, p => p.Name, language.Id);
            var shortDescription = TextHelper.StripHtml(await _localizationService.GetLocalizedAsync(product, p => p.ShortDescription, language.Id), 220);

            //category
            var productCategory = (await _categoryService.GetProductCategoriesByProductIdAsync(product.Id)).FirstOrDefault();
            var categoryName = string.Empty;
            if (productCategory != null)
            {
                if (!categoryNames.TryGetValue(productCategory.CategoryId, out categoryName))
                {
                    var category = await _categoryService.GetCategoryByIdAsync(productCategory.CategoryId);
                    categoryName = category == null ? string.Empty : await _localizationService.GetLocalizedAsync(category, c => c.Name, language.Id);
                    categoryNames[productCategory.CategoryId] = categoryName;
                }
            }

            //stock
            var inStock = true;
            int? stockQuantity = null;
            if (product.ManageInventoryMethod == ManageInventoryMethod.ManageStock)
            {
                stockQuantity = await _productService.GetTotalStockQuantityAsync(product);
                inStock = stockQuantity > 0 || product.BackorderMode != BackorderMode.NoBackorders;
            }

            //searchable text in every language (for the offline assistant)
            var searchParts = new List<string> { product.Name, product.ShortDescription, product.Sku, categoryName };
            foreach (var otherLanguage in allLanguages)
            {
                searchParts.Add(await _localizationService.GetLocalizedAsync(product, p => p.Name, otherLanguage.Id, false, false));
                searchParts.Add(await _localizationService.GetLocalizedAsync(product, p => p.ShortDescription, otherLanguage.Id, false, false));
                searchParts.Add(await _localizationService.GetLocalizedAsync(product, p => p.FullDescription, otherLanguage.Id, false, false));
                if (productCategory != null)
                {
                    var category = await _categoryService.GetCategoryByIdAsync(productCategory.CategoryId);
                    if (category != null)
                        searchParts.Add(await _localizationService.GetLocalizedAsync(category, c => c.Name, otherLanguage.Id));
                }
            }

            var priceInCustomerCurrency = await _currencyService.ConvertFromPrimaryStoreCurrencyAsync(product.Price, currency);

            result.Add(new ProductInfo
            {
                Id = product.Id,
                Name = name,
                Category = categoryName,
                CategoryId = productCategory?.CategoryId ?? 0,
                PriceInCustomerCurrency = Math.Round(priceInCustomerCurrency, 3),
                Price = product.CallForPrice ? string.Empty : await FormatAsync(product.Price, currency, language),
                OldPrice = product.OldPrice > product.Price ? await FormatAsync(product.OldPrice, currency, language) : null,
                InStock = inStock,
                StockQuantity = stockQuantity,
                IsNew = product.MarkAsNew,
                Featured = product.ShowOnHomepage,
                ShortDescription = shortDescription,
                SearchText = TextHelper.Normalize(string.Join(' ', searchParts.Where(part => !string.IsNullOrEmpty(part)).Select(part => TextHelper.StripHtml(part))))
            });
        }

        return result;
    }

    private async Task<List<string>> PrepareShippingLinesAsync(Currency currency, Language language)
    {
        var lines = new List<string>();
        var fixedRates = _shippingSettings.ActiveShippingRateComputationMethodSystemNames
            .Contains("Shipping.FixedByWeightByTotal", StringComparer.InvariantCultureIgnoreCase);
        var byWeight = await _settingService.GetSettingByKeyAsync<bool>("FixedByWeightByTotalSettings.ShippingByWeightByTotalEnabled");

        foreach (var method in await _shippingService.GetAllShippingMethodsAsync())
        {
            var name = await _localizationService.GetLocalizedAsync(method, m => m.Name, language.Id);
            var description = TextHelper.StripHtml(await _localizationService.GetLocalizedAsync(method, m => m.Description, language.Id), 200);
            var line = $"- {name}";

            if (fixedRates && !byWeight)
            {
                var rate = await _settingService.GetSettingByKeyAsync<decimal>(string.Format(BaristaAIDefaults.FixedRateSettingsKey, method.Id));
                var days = await _settingService.GetSettingByKeyAsync<int?>(string.Format(BaristaAIDefaults.TransitDaysSettingsKey, method.Id));
                line += $": {(rate > 0 ? await FormatAsync(rate, currency, language) : (language.UniqueSeoCode == "ar" ? "مجاناً" : "free"))}";
                if (days > 0)
                    line += language.UniqueSeoCode == "ar" ? $"، مدة التوصيل حوالي {days} يوم" : $", delivery in about {days} day(s)";
            }

            if (!string.IsNullOrEmpty(description))
                line += $" ({description})";

            lines.Add(line);
        }

        if (_shippingSettings.FreeShippingOverXEnabled && _shippingSettings.FreeShippingOverXValue > 0)
        {
            var threshold = await FormatAsync(_shippingSettings.FreeShippingOverXValue, currency, language);
            lines.Add(language.UniqueSeoCode == "ar"
                ? $"- الشحن مجاني للطلبات اللي مجموعها {threshold} أو أكثر"
                : $"- Free shipping on orders of {threshold} or more");
        }

        return lines;
    }

    private async Task<List<string>> PreparePaymentLinesAsync(Customer customer, int storeId, Language language)
    {
        var lines = new List<string>();
        foreach (var method in await _paymentPluginManager.LoadActivePluginsAsync(customer, storeId))
        {
            if (method.PluginDescriptor.SystemName == "Payments.PayPalCommerce" &&
                await method.HidePaymentMethodAsync(await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, storeId)))
                continue;
            var name = await _localizationService.GetLocalizedFriendlyNameAsync(method, language.Id);
            string description;
            try
            {
                description = TextHelper.StripHtml(await method.GetPaymentMethodDescriptionAsync(), 200);
            }
            catch
            {
                description = string.Empty;
            }

            lines.Add(string.IsNullOrEmpty(description) ? $"- {name}" : $"- {name}: {description}");
        }

        return lines;
    }

    private async Task<List<string>> PrepareDiscountLinesAsync(Currency currency, Language language)
    {
        var lines = new List<string>();
        var ar = language.UniqueSeoCode == "ar";
        var now = DateTime.UtcNow;

        foreach (var discount in await _discountService.GetAllDiscountsAsync(isActive: true))
        {
            if ((discount.StartDateUtc.HasValue && discount.StartDateUtc > now) || (discount.EndDateUtc.HasValue && discount.EndDateUtc < now))
                continue;

            //only share discounts customers can use themselves
            if (!discount.RequiresCouponCode && discount.DiscountType != DiscountType.AssignedToOrderSubTotal && discount.DiscountType != DiscountType.AssignedToOrderTotal)
                continue;

            var value = discount.UsePercentage
                ? $"{discount.DiscountPercentage:0.##}%"
                : await FormatAsync(discount.DiscountAmount, currency, language);
            var target = discount.DiscountType switch
            {
                DiscountType.AssignedToShipping => ar ? "على الشحن" : "on shipping",
                DiscountType.AssignedToOrderTotal => ar ? "على مجموع الطلب" : "on the order total",
                DiscountType.AssignedToOrderSubTotal => ar ? "على مجموع المنتجات" : "on the order subtotal",
                _ => ar ? "على منتجات محددة" : "on selected products"
            };

            var line = $"- {discount.Name}: {value} {target}";
            if (discount.RequiresCouponCode)
            {
                line += _baristaSettings.ShareCouponCodes && !string.IsNullOrEmpty(discount.CouponCode)
                    ? (ar ? $"، كود الخصم: {discount.CouponCode}" : $", coupon code: {discount.CouponCode}")
                    : (ar ? "، يحتاج كود خصم (لا تكشف الكود)" : ", requires a coupon code (do not reveal it)");
            }

            if (discount.DiscountLimitation == DiscountLimitationType.NTimesPerCustomer)
                line += ar ? $"، مرة/مرات لكل زبون: {discount.LimitationTimes}" : $", limited to {discount.LimitationTimes} use(s) per customer";
            if (discount.EndDateUtc.HasValue)
                line += ar ? $"، ينتهي {discount.EndDateUtc:yyyy-MM-dd}" : $", ends {discount.EndDateUtc:yyyy-MM-dd}";

            lines.Add(line);
        }

        return lines;
    }

    private async Task<List<string>> PreparePolicyLinesAsync(int storeId, Language language)
    {
        var lines = new List<string>();
        foreach (var systemName in new[] { "AboutUs", "ShippingInfo", "ConditionsOfUse", "PrivacyInfo" })
        {
            var topic = await _topicService.GetTopicBySystemNameAsync(systemName, storeId);
            if (topic == null || !topic.Published)
                continue;

            var title = await _localizationService.GetLocalizedAsync(topic, t => t.Title, language.Id);
            var body = TextHelper.StripHtml(await _localizationService.GetLocalizedAsync(topic, t => t.Body, language.Id), 900);

            //skip default placeholder texts of a fresh installation
            if (string.IsNullOrEmpty(body) || body.StartsWith("Put your", StringComparison.InvariantCultureIgnoreCase))
                continue;

            lines.Add($"[{title}] {body}");
        }

        return lines;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Gets store knowledge for the current store, language and currency
    /// </summary>
    public async Task<StoreKnowledge> GetStoreKnowledgeAsync(Language language = null)
    {
        var store = await _storeContext.GetCurrentStoreAsync();
        language ??= await _workContext.GetWorkingLanguageAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();
        var customer = await _workContext.GetCurrentCustomerAsync();

        var cacheKey = _staticCacheManager.PrepareKeyForDefaultCache(_knowledgeCacheKey, store.Id, language.Id, currency.Id, customer.Id);
        cacheKey.CacheTime = 2;

        return await _staticCacheManager.GetAsync(cacheKey, async () =>
        {
            var allLanguages = await _languageService.GetAllLanguagesAsync(storeId: store.Id);
            var categoryNames = new List<string>();
            foreach (var category in await _categoryService.GetAllCategoriesAsync(store.Id))
                categoryNames.Add(await _localizationService.GetLocalizedAsync(category, x => x.Name, language.Id));

            return new StoreKnowledge
            {
                StoreName = await _localizationService.GetLocalizedAsync(store, s => s.Name, language.Id),
                LanguageCode = language.UniqueSeoCode,
                CurrencyCode = currency.CurrencyCode,
                Categories = categoryNames,
                Products = await PrepareProductsAsync(store.Id, currency, language, allLanguages),
                ShippingLines = await PrepareShippingLinesAsync(currency, language),
                PaymentLines = await PreparePaymentLinesAsync(customer, store.Id, language),
                DiscountLines = await PrepareDiscountLinesAsync(currency, language),
                PolicyLines = await PreparePolicyLinesAsync(store.Id, language),
                ExtraKnowledge = _baristaSettings.KnowledgeBase ?? string.Empty
            };
        });
    }

    /// <summary>
    /// Gets data about the current customer: product being viewed, cart and own orders
    /// </summary>
    public async Task<CustomerContext> GetCustomerContextAsync(StoreKnowledge knowledge, int currentProductId, Language language = null)
    {
        var customer = await _workContext.GetCurrentCustomerAsync();
        var store = await _storeContext.GetCurrentStoreAsync();
        language ??= await _workContext.GetWorkingLanguageAsync();
        var currency = await _workContext.GetWorkingCurrencyAsync();
        var ar = language.UniqueSeoCode == "ar";

        var context = new CustomerContext
        {
            IsRegistered = await _customerService.IsRegisteredAsync(customer),
            FirstName = customer.FirstName,
            CurrentProduct = knowledge.Products.FirstOrDefault(p => p.Id == currentProductId)
        };

        //shopping cart
        var cart = await _shoppingCartService.GetShoppingCartAsync(customer, ShoppingCartType.ShoppingCart, store.Id);
        foreach (var item in cart)
        {
            var product = knowledge.Products.FirstOrDefault(p => p.Id == item.ProductId);
            if (product == null)
                continue;

            context.CartProductIds.Add(product.Id);
            context.CartLines.Add($"{item.Quantity} × [{product.Id}] {product.Name} ({product.Price})");
        }

        //own orders (registered customers only)
        if (!context.IsRegistered)
            return context;

        var orders = await _orderService.SearchOrdersAsync(storeId: store.Id, customerId: customer.Id, pageSize: 5);
        foreach (var order in orders)
        {
            var items = await _orderService.GetOrderItemsAsync(order.Id);
            var itemNames = new List<string>();
            foreach (var item in items)
            {
                context.PurchasedProductIds.Add(item.ProductId);
                var product = knowledge.Products.FirstOrDefault(p => p.Id == item.ProductId);
                var name = product?.Name ?? (await _productService.GetProductByIdAsync(item.ProductId))?.Name ?? $"#{item.ProductId}";
                itemNames.Add($"{item.Quantity} × {name}");
            }

            var total = await FormatForLanguageAsync(_currencyService.ConvertCurrency(order.OrderTotal, order.CurrencyRate),
                order.CustomerCurrencyCode, language);

            var paymentMethod = await _paymentPluginManager.LoadPluginBySystemNameAsync(order.PaymentMethodSystemName);

            context.Orders.Add(new OrderInfo
            {
                Number = order.CustomOrderNumber,
                CreatedOn = order.CreatedOnUtc,
                OrderStatus = await _localizationService.GetLocalizedEnumAsync(order.OrderStatus, language.Id),
                PaymentStatus = await _localizationService.GetLocalizedEnumAsync(order.PaymentStatus, language.Id),
                ShippingStatus = await _localizationService.GetLocalizedEnumAsync(order.ShippingStatus, language.Id),
                PaymentMethod = paymentMethod != null ? await _localizationService.GetLocalizedFriendlyNameAsync(paymentMethod, language.Id) : order.PaymentMethodSystemName,
                ShippingMethod = order.ShippingMethod,
                Total = total,
                Items = string.Join(ar ? "، " : ", ", itemNames)
            });
        }

        return context;
    }

    #endregion
}
