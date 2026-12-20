namespace Nop.Plugin.Widgets.BaristaAI.Services;

/// <summary>
/// Represents an answer produced by the assistant (AI or offline)
/// </summary>
public class AssistantAnswer
{
    public string Reply { get; set; }

    public List<int> ProductIds { get; set; } = new();

    public List<string> Suggestions { get; set; } = new();
}

/// <summary>
/// Built-in assistant that works without any external AI service.
/// It understands common Arabic/English intents and answers from live store data.
/// Used when no API key is configured or when the AI provider is unreachable.
/// </summary>
public class OfflineAssistant
{
    #region Keywords

    private static readonly string[] _greetingWords = { "مرحبا", "مرحبتين", "هلا", "اهلا", "السلام", "سلام", "هاي", "صباح", "مساء", "hi", "hello", "hey", "salam", "good" };
    private static readonly string[] _orderWords = { "طلب", "طلبي", "طلبيتي", "طلباتي", "الطلب", "اوردر", "اوردري", "order", "orders", "tracking", "track", "تتبع", "شحنتي" };
    private static readonly string[] _shippingWords = { "شحن", "الشحن", "توصيل", "التوصيل", "بتوصلو", "توصلو", "بيوصل", "يوصل", "delivery", "deliver", "shipping", "ship", "استلام", "pickup", "اربد", "الزرقاء", "العقبه", "محافظه", "محافظات" };
    private static readonly string[] _paymentWords = { "دفع", "الدفع", "ادفع", "بدفع", "payment", "pay", "paypal", "بايبال", "باي", "كاش", "cash", "visa", "فيزا", "بطاقه", "card", "كريدت" };
    private static readonly string[] _discountWords = { "خصم", "خصومات", "الخصم", "كوبون", "كوبونات", "كود", "عرض", "عروض", "تخفيض", "تخفيضات", "discount", "discounts", "coupon", "code", "offer", "offers", "promo", "sale" };
    private static readonly string[] _recipeWords = { "وصفه", "وصفات", "طريقه", "احضر", "بحضر", "تحضير", "اعمل", "بعمل", "نسبه", "recipe", "recipes", "brew", "brewing", "how", "make", "ratio" };
    private static readonly string[] _setupWords = { "بلزمني", "يلزمني", "بيلزمني", "يكمل", "كمل", "تكمل", "اكمل", "معها", "معه", "complete", "goes", "else", "setup", "pair", "match" };
    private static readonly string[] _policyWords = { "ارجاع", "الارجاع", "استرجاع", "استرداد", "استبدال", "ترجيع", "رجع", "return", "returns", "refund", "exchange", "policy", "سياسه", "ضمان", "warranty" };
    private static readonly string[] _aboutWords = { "مين", "انتو", "انتم", "محلكم", "موقعكم", "عنوانكم", "عنوان", "تواصل", "رقمكم", "تلفون", "هاتف", "واتس", "contact", "about", "phone", "address", "where", "location", "hours", "دوام" };
    private static readonly string[] _stockWords = { "متوفر", "متوفره", "موجود", "موجوده", "متاح", "خلص", "stock", "available", "availability" };
    private static readonly string[] _categoryWords = { "اقسام", "الاقسام", "فئات", "الفئات", "بتبيعو", "تبيعو", "categories", "category", "sell" };
    private static readonly string[] _bestSellerWords = { "مبيعا", "مبيع", "مبيعات", "مشهور", "مطلوب", "ترند", "popular", "bestseller", "bestsellers", "sellers", "trending", "favorite", "favourite" };
    private static readonly string[] _giftWords = { "هديه", "هدايا", "gift", "present" };
    private static readonly string[] _cheapWords = { "ارخص", "رخيص", "اوفر", "اقتصادي", "cheap", "cheapest", "budget", "affordable" };
    private static readonly string[] _maxPriceWords = { "تحت", "اقل", "حدود", "ميزانيه", "ميزانيتي", "under", "below", "less", "max", "maximum", "budget", "within" };
    private static readonly string[] _minPriceWords = { "فوق", "اكثر", "اعلى", "over", "above", "more" };

    private static readonly string[] _stopWords =
    {
        "في", "من", "على", "عن", "مع", "الى", "إلى", "او", "و", "يا", "شو", "ايش", "اي", "هل", "بدي", "بدنا", "ممكن", "لو", "انا", "عندكم", "عندك", "عنده",
        "الي", "اللي", "هاد", "هاي", "هذا", "هذه", "كيف", "لي", "الو", "بس", "كثير", "شي", "اشي", "حدا", "دينار", "jd", "jod",
        "the", "a", "an", "of", "for", "to", "in", "on", "and", "or", "is", "are", "do", "you", "have", "i", "me", "my", "want", "need", "please", "with", "what", "which", "can"
    };

    private static readonly Dictionary<string, string[]> _synonyms = new()
    {
        ["تركي"] = new[] { "turkish", "cezve", "ركوه", "هيل" },
        ["تركيه"] = new[] { "turkish", "cezve", "ركوه", "هيل" },
        ["turkish"] = new[] { "تركي", "cezve", "ركوه" },
        ["ركوه"] = new[] { "cezve", "turkish" },
        ["اسبريسو"] = new[] { "espresso", "موكا", "moka" },
        ["اسبرسو"] = new[] { "espresso", "موكا", "moka" },
        ["espresso"] = new[] { "اسبريسو", "moka" },
        ["موكا"] = new[] { "moka", "espresso" },
        ["تقطير"] = new[] { "v60", "dripper", "pour", "filter", "chemex" },
        ["فلتر"] = new[] { "filter", "v60", "dripper", "chemex", "paper" },
        ["مقطره"] = new[] { "dripper", "v60" },
        ["بارد"] = new[] { "cold", "iced", "ice", "مثلج" },
        ["بارده"] = new[] { "cold", "iced", "ice", "مثلج" },
        ["مثلج"] = new[] { "iced", "cold" },
        ["cold"] = new[] { "بارد", "iced" },
        ["حليب"] = new[] { "milk", "frother", "رغوه", "pitcher" },
        ["رغوه"] = new[] { "frother", "foam", "milk" },
        ["لاتيه"] = new[] { "latte", "milk", "frother" },
        ["كابتشينو"] = new[] { "cappuccino", "milk", "frother" },
        ["مطحنه"] = new[] { "grinder", "طاحونه", "burr" },
        ["طاحونه"] = new[] { "grinder", "مطحنه" },
        ["grinder"] = new[] { "مطحنه" },
        ["ميزان"] = new[] { "scale" },
        ["scale"] = new[] { "ميزان" },
        ["غلايه"] = new[] { "kettle", "ابريق" },
        ["ابريق"] = new[] { "kettle", "غلايه" },
        ["kettle"] = new[] { "غلايه", "ابريق" },
        ["سفر"] = new[] { "travel", "tumbler", "portable", "ترمس" },
        ["ترمس"] = new[] { "tumbler", "thermos", "travel" },
        ["هيل"] = new[] { "cardamom" },
        ["cardamom"] = new[] { "هيل" },
        ["نكهه"] = new[] { "syrup", "flavor", "سيرب" },
        ["نكهات"] = new[] { "syrup", "flavor", "سيرب" },
        ["سيرب"] = new[] { "syrup" },
        ["syrup"] = new[] { "سيرب", "نكهه" },
        ["كوب"] = new[] { "cup", "mug", "tumbler" },
        ["كاسه"] = new[] { "cup", "mug" },
        ["مج"] = new[] { "mug", "cup" },
        ["فنجان"] = new[] { "cup", "espresso", "turkish" },
        ["فناجين"] = new[] { "cup", "espresso", "turkish" },
        ["ماكينه"] = new[] { "machine", "maker", "brewer" },
        ["مكينه"] = new[] { "machine", "maker", "brewer" },
        ["machine"] = new[] { "ماكينه" },
        ["فرنسي"] = new[] { "french", "press", "بريس" },
        ["فرنش"] = new[] { "french", "press", "بريس" },
        ["french"] = new[] { "فرنش", "بريس" },
        ["كولد"] = new[] { "cold", "بارد" },
        ["ايس"] = new[] { "iced", "مثلج" },
        ["ايروبرس"] = new[] { "aeropress" },
        ["كيمكس"] = new[] { "chemex" },
        ["مكبس"] = new[] { "press", "french" },
        ["حبوب"] = new[] { "beans", "whole" },
        ["بن"] = new[] { "coffee", "beans" },
        ["قهوه"] = new[] { "coffee" },
        ["coffee"] = new[] { "قهوه" },
        ["مختصه"] = new[] { "specialty", "single", "origin" },
        ["شوكولاته"] = new[] { "chocolate", "mocha" },
        ["كراميل"] = new[] { "caramel" },
        ["فانيلا"] = new[] { "vanilla" },
        ["اكسسوارات"] = new[] { "accessories" }
    };

    #endregion

    #region Utilities

    private static bool HasAny(IEnumerable<string> tokens, IEnumerable<string> words) =>
        tokens.Any(token => words.Any(word => token == word || (word.Length > 3 && token.StartsWith(word))));

    private static string Pick(bool ar, string arabic, string english) => ar ? arabic : english;

    private static (decimal? min, decimal? max) ParseBudget(List<string> tokens)
    {
        decimal? min = null;
        decimal? max = null;
        for (var i = 0; i < tokens.Count; i++)
        {
            if (!TextHelper.TryParseNumber(tokens[i], out var number) || number <= 0 || number > 100000)
                continue;

            var before = tokens.Skip(Math.Max(0, i - 3)).Take(Math.Min(3, i)).ToList();
            if (HasAny(before, _minPriceWords))
                min = number;
            else
                max = number; //"20 دينار", "تحت 20", "under 20" -> budget
        }

        return (min, max);
    }

    /// <summary>
    /// Adds variants without the Arabic definite article and attached prepositions: "العروض" -> "عروض", "بالهيل" -> "هيل"
    /// </summary>
    private static List<string> WithPrefixVariants(List<string> tokens)
    {
        var result = new List<string>(tokens);
        foreach (var token in tokens)
        {
            foreach (var prefix in new[] { "وال", "بال", "فال", "كال", "لل", "ال", "ب", "و", "ل", "ف" })
            {
                if (token.StartsWith(prefix) && token.Length - prefix.Length >= 3)
                    result.Add(token[prefix.Length..]);
            }
        }

        return result.Distinct().ToList();
    }

    private static List<string> ExpandTokens(List<string> tokens)
    {
        var expanded = WithPrefixVariants(tokens);

        foreach (var token in expanded.ToList())
        {
            if (_synonyms.TryGetValue(token, out var synonyms))
                expanded.AddRange(synonyms);
        }

        return expanded.Distinct().ToList();
    }

    private static List<ProductInfo> SearchProducts(StoreKnowledge knowledge, List<string> tokens, decimal? min, decimal? max)
    {
        var searchTokens = ExpandTokens(tokens.Where(token => !_stopWords.Contains(token) && !TextHelper.TryParseNumber(token, out _)).ToList());

        var scored = knowledge.Products
            .Where(product => (!max.HasValue || product.PriceInCustomerCurrency <= max) && (!min.HasValue || product.PriceInCustomerCurrency >= min))
            .Select(product =>
            {
                var name = TextHelper.Normalize(product.Name);
                var score = 0;
                foreach (var token in searchTokens)
                {
                    if (name.Contains(token))
                        score += 4;
                    else if (product.SearchText.Contains(token))
                        score += token.Length > 3 ? 2 : 1;
                }

                if (score > 0 && product.InStock)
                    score += 1;

                return (product, score);
            })
            .Where(item => item.score > 0)
            .OrderByDescending(item => item.score)
            .ThenByDescending(item => item.product.Featured)
            .ToList();

        if (scored.Count == 0)
            return new List<ProductInfo>();

        //keep only results close to the best match
        var threshold = Math.Max(2, scored[0].score / 2);
        return scored.Where(item => item.score >= threshold).Select(item => item.product).ToList();
    }

    private static List<string> ComplementaryKeywords(ProductInfo product)
    {
        var text = product.SearchText;
        if (text.Contains("turkish") || text.Contains("cezve") || text.Contains("تركي"))
            return new() { "turkish", "cardamom", "هيل", "cup", "فنجان" };
        if (text.Contains("v60") || text.Contains("dripper") || text.Contains("chemex") || text.Contains("pour"))
            return new() { "filter", "kettle", "scale", "grinder", "specialty", "beans" };
        if (text.Contains("espresso") || text.Contains("moka") || text.Contains("machine"))
            return new() { "grinder", "tamper", "milk", "frother", "beans", "espresso", "cup" };
        if (text.Contains("french") || text.Contains("press") || text.Contains("cold"))
            return new() { "grinder", "beans", "coffee", "scale" };
        if (text.Contains("cup") || text.Contains("mug") || text.Contains("tumbler"))
            return new() { "coffee", "syrup", "beans", "frother" };
        if (text.Contains("syrup") || text.Contains("سيرب"))
            return new() { "frother", "milk", "cup", "coffee" };
        if (text.Contains("coffee") || text.Contains("beans"))
            return new() { "grinder", "brewer", "dripper", "press", "cup" };

        return new() { "coffee", "cup", "grinder" };
    }

    private static List<ProductInfo> Complementary(StoreKnowledge knowledge, IEnumerable<ProductInfo> baseProducts, ICollection<int> exclude)
    {
        var result = new List<ProductInfo>();
        foreach (var baseProduct in baseProducts)
        {
            var keywords = ComplementaryKeywords(baseProduct);
            var candidates = knowledge.Products
                .Where(p => p.CategoryId != baseProduct.CategoryId && !exclude.Contains(p.Id) && p.InStock)
                .Select(p => (product: p, score: keywords.Count(k => p.SearchText.Contains(k)) * 2 + (p.Featured ? 1 : 0)))
                .Where(x => x.score > 1)
                .OrderByDescending(x => x.score)
                .Select(x => x.product);

            foreach (var candidate in candidates)
            {
                if (result.All(p => p.Id != candidate.Id))
                    result.Add(candidate);
                if (result.Count >= 6)
                    break;
            }
        }

        //spread across categories
        return result.GroupBy(p => p.CategoryId).SelectMany(g => g.Take(2)).ToList();
    }

    private static string Recipe(bool ar, List<string> tokens, out string[] productKeywords)
    {
        bool Has(params string[] words) => tokens.Any(t => words.Any(w => t.Contains(w)));

        if (Has("v60", "تقطير", "pour", "مقطره", "dripper"))
        {
            productKeywords = new[] { "v60", "dripper", "filter", "kettle", "scale" };
            return Pick(ar,
                "**وصفة V60 (كوب واحد):**\n- 15 غ قهوة طحنة متوسطة-ناعمة مع 250 مل ماء على 92–94°م.\n- اشطفي الفلتر بماء سخن وكبّي الماء.\n- مرحلة التفتيح (Bloom): 40 مل ماء واستني 30–45 ثانية.\n- كمّلي صب بحركة دائرية لحد 250 مل. الوقت الكلي 2:30–3:00 دقيقة.",
                "**V60 recipe (one cup):**\n- 15 g medium-fine coffee with 250 ml water at 92–94°C.\n- Rinse the paper filter with hot water and discard it.\n- Bloom: pour 40 ml and wait 30–45 seconds.\n- Pour slowly in circles up to 250 ml. Total time 2:30–3:00 min.");
        }

        if (Has("تركي", "turkish", "ركوه", "cezve"))
        {
            productKeywords = new[] { "turkish", "cezve", "cardamom", "cup" };
            return Pick(ar,
                "**القهوة التركية:**\n- ملعقة صغيرة كبيرة (حوالي 7 غ) قهوة تركية ناعمة جداً لكل 70 مل ماء بارد بالركوة.\n- زيدي السكر والهيل حسب الرغبة وحرّكي قبل ما تسخن.\n- على نار هادية وبدون تحريك، أول ما ترتفع الوجه شيليها قبل ما تغلي.\n- صبّي بهدوء عشان تحافظي على الوجه.",
                "**Turkish coffee:**\n- One heaped teaspoon (~7 g) of extra-fine Turkish coffee per 70 ml of cold water in the cezve.\n- Add sugar and cardamom to taste and stir before it heats up.\n- Heat slowly without stirring; take it off when the foam rises, before it boils.\n- Pour gently to keep the foam.");
        }

        if (Has("فرنسي", "فرنش", "french", "مكبس", "press"))
        {
            productKeywords = new[] { "french", "press", "grinder", "beans" };
            return Pick(ar,
                "**الفرنش برس:**\n- 30 غ قهوة طحنة خشنة مع 500 مل ماء على 93°م.\n- حرّكي، سكّري الغطا واستني 4 دقايق.\n- اكبسي ببطء وقدّميها فوراً.",
                "**French press:**\n- 30 g coarse coffee with 500 ml water at 93°C.\n- Stir, put the lid on and steep for 4 minutes.\n- Press slowly and serve right away.");
        }

        if (Has("بارد", "cold", "مثلج", "iced", "كولد"))
        {
            productKeywords = new[] { "cold", "iced", "tumbler", "syrup", "press" };
            return Pick(ar,
                "**الكولد برو:**\n- 100 غ قهوة طحنة خشنة لكل 1 لتر ماء بارد.\n- غطّيها وخلّيها بالثلاجة 12–18 ساعة.\n- صفّيها، وقدّميها على ثلج مخففة 1:1 بماء أو حليب.",
                "**Cold brew:**\n- 100 g coarse coffee per 1 L of cold water.\n- Cover and steep in the fridge for 12–18 hours.\n- Filter and serve over ice, diluted 1:1 with water or milk.");
        }

        if (Has("ايروبرس", "aeropress", "ايرو"))
        {
            productKeywords = new[] { "aeropress", "grinder", "kettle" };
            return Pick(ar,
                "**الإيروبرس:**\n- 15 غ قهوة طحنة متوسطة-ناعمة مع 220 مل ماء على 85–90°م.\n- حرّكي 10 ثواني واستني دقيقة ونص.\n- اكبسي بهدوء خلال 30 ثانية.",
                "**AeroPress:**\n- 15 g medium-fine coffee with 220 ml water at 85–90°C.\n- Stir for 10 seconds and steep for 1:30.\n- Press gently over 30 seconds.");
        }

        if (Has("كيمكس", "chemex"))
        {
            productKeywords = new[] { "chemex", "filter", "kettle", "scale" };
            return Pick(ar,
                "**الكيمكس:**\n- 32 غ قهوة طحنة متوسطة-خشنة مع 500 مل ماء على 94°م.\n- Bloom بـ 60 مل ماء لمدة 45 ثانية.\n- صبّي على مراحل. الوقت الكلي حوالي 4 دقايق.",
                "**Chemex:**\n- 32 g medium-coarse coffee with 500 ml water at 94°C.\n- Bloom with 60 ml for 45 seconds.\n- Pour in stages. Total time about 4 minutes.");
        }

        if (Has("اسبريسو", "اسبرسو", "espresso", "موكا", "moka", "لاتيه", "latte", "كابتشينو", "cappuccino"))
        {
            productKeywords = new[] { "espresso", "moka", "milk", "frother", "grinder" };
            return Pick(ar,
                "**الإسبريسو والموكا بوت:**\n- إسبريسو: 18 غ قهوة ناعمة تطلع حوالي 36 غ خلال 25–30 ثانية.\n- موكا بوت: عبّي الماء السخن تحت الصمام، واملي سلة القهوة بدون كبس، وحطيها على نار متوسطة. شيليها أول ما تبلّش تقرقر.\n- للاتيه: زيدي حليب مرغّى (حوالي 150 مل).",
                "**Espresso & moka pot:**\n- Espresso: 18 g fine coffee gives about 36 g in 25–30 seconds.\n- Moka pot: fill hot water below the valve and the basket level without tamping, then use medium heat. Remove it when it starts gurgling.\n- For a latte, add about 150 ml of frothed milk.");
        }

        productKeywords = Array.Empty<string>();
        return null;
    }

    #endregion

    #region Methods

    /// <summary>
    /// Answers the customer message using store data only
    /// </summary>
    public AssistantAnswer Answer(string message, bool ar, StoreKnowledge knowledge, CustomerContext customer, int maxProducts)
    {
        var rawTokens = TextHelper.Tokenize(TextHelper.Normalize(message));
        var tokens = WithPrefixVariants(rawTokens);
        var answer = new AssistantAnswer();
        var name = string.IsNullOrWhiteSpace(customer.FirstName) ? string.Empty : " " + customer.FirstName;

        List<int> Ids(IEnumerable<ProductInfo> products) => products.Take(maxProducts).Select(p => p.Id).ToList();

        //greeting
        if (rawTokens.Count == 0 || (rawTokens.Count <= 4 && HasAny(tokens, _greetingWords)))
        {
            answer.Reply = Pick(ar,
                $"أهلاً فيك{name}! ☕ أنا باريستا، مساعدك بـ {knowledge.StoreName}. بقدر أساعدك تختار ماكينة أو أدوات أو قهوة، وبجاوبك عن الأسعار والتوصيل والدفع والخصومات وطلباتك.",
                $"Hi{name}! ☕ I'm Barista, your assistant at {knowledge.StoreName}. I can help you pick machines, tools or coffee, and answer questions about prices, delivery, payment, discounts and your orders.");
            answer.Suggestions = ar
                ? new() { "ساعدني أختار ماكينة قهوة", "شو العروض الحالية؟", "كيف التوصيل؟" }
                : new() { "Help me choose a coffee maker", "Any current offers?", "How does delivery work?" };
            answer.ProductIds = Ids(knowledge.Products.Where(p => p.Featured && p.InStock));
            return answer;
        }

        //orders
        if (HasAny(tokens, _orderWords) && !HasAny(tokens, _recipeWords))
        {
            if (!customer.IsRegistered)
            {
                answer.Reply = Pick(ar,
                    "عشان أقدر أشوف طلباتك لازم تسجّلي دخول لحسابك أول. بعدها اسأليني \"وين طلبي؟\" وبعطيك حالته.",
                    "Please log in to your account first so I can look up your orders. Then ask me \"Where is my order?\".");
            }
            else if (customer.Orders.Count == 0)
            {
                answer.Reply = Pick(ar, "ما لقيت طلبات على حسابك لسا. بتحبي أساعدك تختاري أول طلب؟ ☕", "I couldn't find any orders on your account yet. Want help choosing your first order? ☕");
            }
            else
            {
                var lines = customer.Orders.Take(3).Select(o => ar
                    ? $"- طلب رقم **{o.Number}** ({o.CreatedOn:yyyy-MM-dd}): الحالة {o.OrderStatus}، الدفع {o.PaymentStatus}، الشحن {o.ShippingStatus}، المجموع {o.Total}"
                    : $"- Order **#{o.Number}** ({o.CreatedOn:yyyy-MM-dd}): status {o.OrderStatus}, payment {o.PaymentStatus}, shipping {o.ShippingStatus}, total {o.Total}");
                answer.Reply = Pick(ar, "هاي آخر طلباتك:\n", "Here are your latest orders:\n") + string.Join("\n", lines);
            }

            answer.Suggestions = ar ? new() { "كيف التوصيل؟", "شو طرق الدفع؟" } : new() { "How does delivery work?", "Payment methods?" };
            return answer;
        }

        //shipping
        if (HasAny(tokens, _shippingWords))
        {
            answer.Reply = Pick(ar, "خيارات التوصيل عنا:\n", "Our delivery options:\n") + string.Join("\n", knowledge.ShippingLines);
            answer.Suggestions = ar ? new() { "شو طرق الدفع؟", "في خصومات؟" } : new() { "Payment methods?", "Any discounts?" };
            return answer;
        }

        //payment
        if (HasAny(tokens, _paymentWords))
        {
            answer.Reply = Pick(ar, "طرق الدفع المتاحة:\n", "Available payment methods:\n") + string.Join("\n", knowledge.PaymentLines);
            answer.Suggestions = ar ? new() { "كيف التوصيل؟", "في خصومات؟" } : new() { "How does delivery work?", "Any discounts?" };
            return answer;
        }

        //discounts
        if (HasAny(tokens, _discountWords))
        {
            answer.Reply = knowledge.DiscountLines.Count == 0
                ? Pick(ar, "حالياً ما في عروض فعّالة، بس تابعينا لأنه العروض بتتجدد 🙂", "There are no active offers right now, but keep an eye out, they change often 🙂")
                : Pick(ar, "العروض الحالية:\n", "Current offers:\n") + string.Join("\n", knowledge.DiscountLines) +
                  Pick(ar, "\nبتحطي الكود بصفحة السلة قبل الدفع.", "\nEnter the code on the cart page before checkout.");
            answer.ProductIds = Ids(knowledge.Products.Where(p => p.OldPrice != null && p.InStock));
            answer.Suggestions = ar ? new() { "شو الأكثر مبيعاً؟", "هدية تحت 25 دينار" } : new() { "Best sellers?", "A gift under 25 JD" };
            return answer;
        }

        //returns / policies: only the lines that talk about returns
        if (HasAny(tokens, _policyWords))
        {
            var candidates = knowledge.PolicyLines
                .SelectMany(line => line.Split('\n'))
                .Concat((knowledge.ExtraKnowledge ?? string.Empty).Split('\n'))
                .Select(line => line.Trim())
                .Select(line => line.StartsWith('[') && line.Contains(']') ? line[(line.IndexOf(']') + 1)..].Trim() : line)
                .Where(line => line.Length >= 25) //skip headings
                .Where(line => _policyWords.Any(word => TextHelper.Normalize(line).Contains(word)))
                .Distinct()
                .ToList();
            //prefer lines written in the reply language
            var sameLanguage = candidates.Where(line => TextHelper.IsArabic(line) == ar).ToList();
            var lines = (sameLanguage.Count > 0 ? sameLanguage : candidates).Take(5).ToList();
            answer.Reply = lines.Count == 0
                ? Pick(ar, "للاستفسار عن الإرجاع والاستبدال تواصلي معنا من صفحة \"اتصل بنا\" وبنرد عليك بأسرع وقت.", "For returns and exchanges, please contact us via the Contact us page and we'll reply as soon as possible.")
                : Pick(ar, "سياسة الإرجاع والاستبدال:\n", "Our returns & exchanges policy:\n") + string.Join("\n", lines.Select(line => line.StartsWith("- ") ? line : "- " + line));
            return answer;
        }

        //recipes
        if (HasAny(tokens, _recipeWords))
        {
            var recipe = Recipe(ar, tokens, out var keywords);
            if (recipe != null)
            {
                answer.Reply = recipe + Pick(ar, "\n\nوهاي أدوات بتساعدك:", "\n\nTools that will help:");
                answer.ProductIds = Ids(SearchProducts(knowledge, keywords.ToList(), null, null));
                answer.Suggestions = ar ? new() { "وصفة القهوة التركية", "وصفة الكولد برو" } : new() { "Turkish coffee recipe", "Cold brew recipe" };
                return answer;
            }

            answer.Reply = Pick(ar, "أكيد! أي طريقة تحضير بتحبي؟ V60، تركي، فرنش برس، إسبريسو/موكا، كولد برو، إيروبرس أو كيمكس.", "Sure! Which brewing method? V60, Turkish, French press, espresso/moka, cold brew, AeroPress or Chemex.");
            answer.Suggestions = ar ? new() { "وصفة V60", "وصفة القهوة التركية", "وصفة الكولد برو" } : new() { "V60 recipe", "Turkish coffee recipe", "Cold brew recipe" };
            return answer;
        }

        //about / contact
        if (HasAny(tokens, _aboutWords) && !tokens.Any(t => _synonyms.ContainsKey(t)))
        {
            var about = knowledge.PolicyLines.FirstOrDefault() ?? string.Empty;
            answer.Reply = string.IsNullOrWhiteSpace(knowledge.ExtraKnowledge) && string.IsNullOrEmpty(about)
                ? Pick(ar, $"{knowledge.StoreName} متجر أونلاين لأدوات ومستلزمات القهوة. بتقدري تتواصلي معنا من صفحة \"اتصل بنا\".", $"{knowledge.StoreName} is an online store for coffee tools and supplies. You can reach us via the Contact us page.")
                : TextHelper.StripHtml(string.Join("\n", new[] { about.StartsWith('[') && about.Contains(']') ? about[(about.IndexOf(']') + 1)..].Trim() : about, knowledge.ExtraKnowledge }.Where(x => !string.IsNullOrWhiteSpace(x))), 700);
            return answer;
        }

        //best sellers / popular
        if (HasAny(tokens, _bestSellerWords))
        {
            answer.Reply = Pick(ar, "هدول من أكثر المنتجات طلباً عنا ⭐:", "These are some of our most popular products ⭐:");
            answer.ProductIds = Ids(knowledge.Products.Where(p => p.InStock).OrderByDescending(p => p.Featured).ThenByDescending(p => p.IsNew).GroupBy(p => p.CategoryId).SelectMany(g => g.Take(2)));
            answer.Suggestions = ar ? new() { "هدية تحت 25 دينار", "شو العروض الحالية؟" } : new() { "A gift under 25 JD", "Any current offers?" };
            return answer;
        }

        //categories
        if (HasAny(tokens, _categoryWords))
        {
            answer.Reply = Pick(ar, "عنا هالأقسام:\n", "We have these categories:\n") + string.Join("\n", knowledge.Categories.Select(c => "- " + c));
            answer.ProductIds = Ids(knowledge.Products.Where(p => p.Featured).GroupBy(p => p.CategoryId).Select(g => g.First()));
            return answer;
        }

        var (min, max) = ParseBudget(tokens);

        //complete my setup (current product page or cart)
        if (HasAny(tokens, _setupWords))
        {
            var baseProducts = new List<ProductInfo>();
            if (customer.CurrentProduct != null)
                baseProducts.Add(customer.CurrentProduct);
            baseProducts.AddRange(knowledge.Products.Where(p => customer.CartProductIds.Contains(p.Id)));

            var mentioned = SearchProducts(knowledge, tokens, null, null).Take(1);
            baseProducts.AddRange(mentioned);

            if (baseProducts.Count > 0)
            {
                var exclude = customer.CartProductIds.Concat(baseProducts.Select(p => p.Id)).ToHashSet();
                var extras = Complementary(knowledge, baseProducts.DistinctBy(p => p.Id), exclude);
                answer.Reply = Pick(ar,
                    $"عشان تكمّلي تجربتك مع **{baseProducts[0].Name}**، هدول بيناسبوه:",
                    $"To complete your setup with **{baseProducts[0].Name}**, these go well with it:");
                answer.ProductIds = Ids(extras);
                return answer;
            }
        }

        //stock question about a product
        var matches = SearchProducts(knowledge, tokens, HasAny(tokens, _minPriceWords) ? min : null, max);
        if (HasAny(tokens, _stockWords) && (matches.Count > 0 || customer.CurrentProduct != null))
        {
            var product = matches.FirstOrDefault() ?? customer.CurrentProduct;
            answer.Reply = product.InStock
                ? Pick(ar, $"أيوا، **{product.Name}** متوفر حالياً بسعر {product.Price} ✅", $"Yes, **{product.Name}** is in stock at {product.Price} ✅")
                : Pick(ar, $"للأسف **{product.Name}** خلص حالياً. هاي بدائل قريبة منه:", $"Sorry, **{product.Name}** is out of stock right now. Here are close alternatives:");
            answer.ProductIds = product.InStock ? new() { product.Id } : Ids(matches.Where(p => p.InStock && p.Id != product.Id));
            return answer;
        }

        //gifts
        if (HasAny(tokens, _giftWords))
        {
            var gifts = knowledge.Products.Where(p => p.InStock && (!max.HasValue || p.PriceInCustomerCurrency <= max))
                .OrderByDescending(p => p.Featured).ThenByDescending(p => p.IsNew).ThenByDescending(p => p.PriceInCustomerCurrency)
                .GroupBy(p => p.CategoryId).SelectMany(g => g.Take(2)).ToList();
            answer.Reply = Pick(ar,
                max.HasValue ? $"أفكار هدايا حلوة بحدود {max:0.##}:" : "أفكار هدايا بتفرّح أي حدا بحب القهوة 🎁:",
                max.HasValue ? $"Lovely gift ideas within {max:0.##}:" : "Gift ideas any coffee lover will enjoy 🎁:");
            answer.ProductIds = Ids(gifts);
            return answer;
        }

        //product search
        if (HasAny(tokens, _cheapWords))
            matches = matches.Count > 0 ? matches.OrderBy(p => p.PriceInCustomerCurrency).ToList() : knowledge.Products.Where(p => p.InStock).OrderBy(p => p.PriceInCustomerCurrency).ToList();

        if (matches.Count == 0 && max.HasValue)
            matches = knowledge.Products.Where(p => p.InStock && p.PriceInCustomerCurrency <= max).OrderByDescending(p => p.Featured).ThenByDescending(p => p.PriceInCustomerCurrency).ToList();

        if (matches.Count > 0)
        {
            var top = matches.Take(maxProducts).ToList();
            answer.Reply = top.Count == 1
                ? Pick(ar, $"لقيتلك **{top[0].Name}** بسعر {top[0].Price}. {top[0].ShortDescription}", $"I found **{top[0].Name}** for {top[0].Price}. {top[0].ShortDescription}")
                : Pick(ar, "هاي أنسب الخيارات اللي لقيتها إلك:", "Here are the best matches I found for you:");
            answer.ProductIds = top.Select(p => p.Id).ToList();
            answer.Suggestions = ar ? new() { "شو بيلزمني معه؟", "في خصومات؟" } : new() { "What else do I need?", "Any discounts?" };
            return answer;
        }

        //not understood
        answer.Reply = Pick(ar,
            "ما فهمت عليك تماماً 🙈 جرّبي تحكيلي شو بتحبي تحضّري أو شو بتدوري عليه، مثلاً: \"بدي أدوات للقهوة التركية\" أو \"هدية تحت 20 دينار\".",
            "I didn't quite get that 🙈 Try telling me what you'd like to brew or what you're looking for, e.g. \"tools for Turkish coffee\" or \"a gift under 20 JD\".");
        answer.Suggestions = ar ? new() { "ساعدني أختار ماكينة قهوة", "وصفة V60", "شو العروض الحالية؟" } : new() { "Help me choose a coffee maker", "V60 recipe", "Any current offers?" };
        return answer;
    }

    #endregion
}
