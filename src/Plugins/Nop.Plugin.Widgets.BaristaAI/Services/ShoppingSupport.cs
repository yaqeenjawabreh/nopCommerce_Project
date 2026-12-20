using System.Globalization;
using System.Text.RegularExpressions;

namespace Nop.Plugin.Widgets.BaristaAI.Services;

internal static class ShoppingSupport
{
    private const string Amount = @"(?<amount>\d+(?:\.\d{1,3})?)(?![\d.])";
    private const string Currency = @"(?:jod|jd|usd|dollars?|دينار(?:ا)?|دنانير|د\.ا|دولار)";
    private const string OrderIntent = @"\b(?:طلبي|طلبيتي|طلباتي|شحنتي|تتبع|رقم الطلب|حاله الطلب|حاله طلبي|تفاصيل الطلب|تتبع الطلب|وين الطلب|اخر طلب|my orders?|order status|order details|order history|recent orders|last order|track(?:ing)?|order number)\b|\b(?:طلب|الطلب|order)\s+(?:(?:رقم|number|no\.?)\s+)?\d";
    private static readonly Regex Limit = new(
        @"\b(?<kind>تحت|اقل من|باقل من|ميزانيتي|ميزانيه|بحدود|لحد|حد اقصي|لا يتجاوز|ما يتجاوز|under|below|less than|up to|at most|max(?:imum)?|budget)(?:\s+(?:of|is|حدود))?\s*(?:"+Currency+@"\s*)?"+Amount+
        @"|(?<![\w.])"+Amount+@"\s*"+Currency+@"\b", RegexOptions.CultureInvariant);

    public static bool IsOrder(string text) => Regex.IsMatch(TextHelper.Normalize(text), OrderIntent);

    public static AssistantAnswer Direct(string message, bool ar, CustomerContext customer, StoreKnowledge store)
    {
        var text = TextHelper.Normalize(message);
        AssistantAnswer Say(string arabic, string english) => new() { Reply = ar ? arabic : english };
        if (Regex.IsMatch(text, @"^(?:كيف (?:اكمل الشراء|اطلب|اشتري)|how (?:do i|can i|to) (?:check out|checkout|place an order|order))\b"))
            return Say("افتح المنتج واختار «أضف للسلة». راجع الكمية وفعّل كود الخصم إن وُجد. تابع للدفع واختار العنوان والشحن وطريقة الدفع، ثم راجع الإجمالي وأكّد الطلب مرة واحدة.", "Add a product to your cart. Review quantities and apply any coupon, then check out. Choose your address, shipping and payment method, review the total and confirm once.");
        if (IsOrder(message) && !Regex.IsMatch(text, @"\b(?:recommend|suggest|اقتراح|اقترح|رشح|بناء علي)\b"))
        {
            if (!customer.IsRegistered)
                return Say("سجّل الدخول وافتح «حسابي ← الطلبات» لمتابعة طلباتك.", "Sign in and open My account → Orders to see your orders.");
            var number = Regex.Match(text, @"\b(?:طلباتي|طلبي|طلب|الطلب|order|orders|رقم|number|no\.?)\s+(?:(?:رقم|number|no\.?)\s+)?(\d+)\b");
            var orders = customer.Orders.AsEnumerable();
            if (!number.Success && Regex.IsMatch(text, @"\b\d+\b"))
                number = Regex.Match(text, @"\b(\d+)\b");
            if (number.Success)
                orders = orders.Where(o => o.Number == number.Groups[1].Value);
            else if (Regex.IsMatch(text, @"\b(?:اخر|latest|last)\b"))
                orders = orders.Take(1);
            var lines = orders.Select(o => ar
                ? $"طلب **#{o.Number}** ({o.CreatedOn:yyyy-MM-dd})\nالحالة: {o.OrderStatus} · الدفع: {o.PaymentStatus} ({o.PaymentMethod})\nالشحن: {o.ShippingStatus} · الإجمالي: {o.Total}\n{o.Items}"
                : $"Order **#{o.Number}** ({o.CreatedOn:yyyy-MM-dd})\nStatus: {o.OrderStatus} · Payment: {o.PaymentStatus} ({o.PaymentMethod})\nShipping: {o.ShippingStatus} · Total: {o.Total}\n{o.Items}").ToList();
            if (lines.Count == 0)
                return Say("ما لقيت طلب مطابق ضمن آخر خمسة طلبات بحسابك. راجع «حسابي ← الطلبات».", "No match in your five most recent orders. Check My account → Orders.");
            return new AssistantAnswer { Reply = string.Join("\n\n", lines) };
        }

        if (Regex.IsMatch(text, @"\b(?:paypal|بايبال|باي بال)\b") &&
            Regex.IsMatch(text, @"\b(?:كيف|خطوات|how|steps)\b") &&
            store.PaymentLines.Any(l => l.Contains("PayPal", StringComparison.OrdinalIgnoreCase)))
            return Say("من السلة اختار الدفع، ثم حدّد العنوان والشحن. اختار PayPal Commerce واضغط متابعة ثم زر PayPal. راجع المبلغ داخل PayPal وارجع للمتجر لتأكيد الطلب إذا طُلب منك. تأكد من حالة الدفع في «حسابي ← الطلبات» قبل إعادة المحاولة. لا ترسل بيانات الدخول هون.",
                "Go to checkout, select your address and shipping, then choose PayPal Commerce. Continue and select PayPal. Review the amount in PayPal and return to the store to confirm if prompted. Check My account → Orders before retrying. Never share login details in chat.");
        return null;
    }

    // Keep the model's relevance ranking, but compute prices and totals from the catalog.
    public static AssistantAnswer CheckBudget(string message, bool ar, StoreKnowledge store, AssistantAnswer answer, int maxProducts)
    {
        var text = TextHelper.Normalize(message).TrimEnd('.');
        var match = Limit.Match(text);
        if (!match.Success || !decimal.TryParse(match.Groups["amount"].Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var cap)
            || Regex.IsMatch(text, @"\b(?:more than|above|over(?=\s+\d)|اكثر من|فوق|between|بين)\b"))
            return answer;
        var strict = match.Groups["kind"].Value is "تحت" or "اقل من" or "باقل من" or "under" or "below" or "less than";
        var bundle = Regex.IsMatch(text, @"\b(?:kit|bundle|combo|together|combined|set of products|تجميعه|بكج|باكج|مجموعه|مع بعض|سوا|مجموعهم|عده|مجموعها)\b");
        var currency = store.CurrencyCode;
        var requested = Regex.IsMatch(text, @"\b(?:usd|dollar[s]?|دولار)\b") || message.Contains('$') ? "USD"
            : Regex.IsMatch(text, @"\b(?:jod|jd|دينار|دنانير|د\.ا)\b") ? "JOD" : currency;
        if (requested != currency)
            return new AssistantAnswer { Reply = ar ? $"الأسعار المعروضة بعملة {currency}. غيّر العملة إلى {requested} واسألني مرة ثانية حتى أقارن بدقة." : $"Prices are in {currency}. Switch to {requested} and ask again so I can compare accurately." };
        if (Regex.IsMatch(text, @"\b(?:shipping|delivery fee|توصيل|الشحن|خصم|coupon|discount)\b") && answer.ProductIds.Count == 0)
            return answer;

        // Some providers omit product_ids. Recover exact catalog names from free text.
        var normalizedReply = TextHelper.Normalize(answer.Reply);
        var mentioned = store.Products.Where(p => !string.IsNullOrWhiteSpace(p.Name))
            .Select(p => (p.Id, Index: normalizedReply.IndexOf(TextHelper.Normalize(p.Name), StringComparison.Ordinal)))
            .Where(hit => hit.Index >= 0).OrderBy(hit => hit.Index).Select(hit => hit.Id);
        var ranked = answer.ProductIds.Concat(mentioned).Distinct().ToList();
        bool Fits(decimal value) => strict ? value < cap : value <= cap;
        var choices = ranked.Select(id => store.Products.FirstOrDefault(p => p.Id == id))
            .Where(p => p != null && p.InStock && !string.IsNullOrWhiteSpace(p.Price) && Fits(p.PriceInCustomerCurrency)).ToList();
        if (choices.Count == 0 && Regex.IsMatch(text, @"\b(?:هديه|هدايا|gift|gifts)\b"))
            choices = store.Products.Where(p => p.InStock && !string.IsNullOrWhiteSpace(p.Price) && Fits(p.PriceInCustomerCurrency))
                .OrderByDescending(p => p.Featured).ThenByDescending(p => p.PriceInCustomerCurrency)
                .DistinctBy(p => p.CategoryId).ToList();
        if (choices.Count == 0)
            return new AssistantAnswer { Reply = ar ? "ما لقيت خيار مطابق ومتوفّر ضمن الميزانية. بتحب نغيّر النوع أو الميزانية؟" : "None of the matching items are available within this budget. Would you like to change the type or budget?" };

        var selected = choices.Take(maxProducts).ToList();
        if (bundle)
        {
            // Find a fitting pair even when the highest ranked item would exhaust the budget.
            var pair = (from a in choices from b in choices where a.Id != b.Id &&
                Fits(a.PriceInCustomerCurrency + b.PriceInCustomerCurrency) select new[] { a, b }).FirstOrDefault();
            selected = pair != null && maxProducts >= 2 ? pair.ToList() : selected.Take(1).ToList();
        }
        var intro = bundle && selected.Count == 2
            ? (ar ? "اقتراح لقطعتين مع بعض" : "Two items together")
            : bundle ? (ar ? "ما لقيت قطعتين مناسبتين ضمن المبلغ. هذا خيار منفرد" : "I couldn't fit two matching items. Here's a single option")
            : (ar ? "كل خيار من هدول ضمن ميزانيتك لوحده" : "Each option fits your budget individually");
        var lines = selected.Select(p => $"- **{p.Name}** — {p.Price}" + (string.IsNullOrWhiteSpace(p.ShortDescription) ? "" : $"\n{p.ShortDescription}"));
        var result = intro + ":\n" + string.Join("\n", lines);
        if (bundle && selected.Count == 2)
        {
            var total = selected.Sum(p => p.PriceInCustomerCurrency).ToString("0.###", CultureInfo.InvariantCulture);
            result += ar ? $"\n**المجموع قبل الشحن: {total} {currency}**" : $"\n**Subtotal before shipping: {total} {currency}**";
        }
        return new AssistantAnswer { Reply = result, ProductIds = selected.Select(p => p.Id).ToList(),
            Suggestions = ar ? new() { "قارن بين الخيارات", "كيف أكمل الشراء؟" } : new() { "Compare the options", "How do I check out?" } };
    }
}

