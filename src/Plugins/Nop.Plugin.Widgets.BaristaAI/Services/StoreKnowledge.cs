namespace Nop.Plugin.Widgets.BaristaAI.Services;

/// <summary>
/// Represents live store data the assistant is allowed to use (built per language and currency)
/// </summary>
public class StoreKnowledge
{
    public string StoreName { get; set; }

    public string CurrencyCode { get; set; }

    public string LanguageCode { get; set; }

    public List<string> Categories { get; set; } = new();

    public List<ProductInfo> Products { get; set; } = new();

    public List<string> ShippingLines { get; set; } = new();

    public List<string> PaymentLines { get; set; } = new();

    public List<string> DiscountLines { get; set; } = new();

    public List<string> PolicyLines { get; set; } = new();

    public string ExtraKnowledge { get; set; }
}

/// <summary>
/// Represents a product as seen by the assistant
/// </summary>
public class ProductInfo
{
    public int Id { get; set; }

    public string Name { get; set; }

    public string Category { get; set; }

    public int CategoryId { get; set; }

    public decimal PriceInCustomerCurrency { get; set; }

    public string Price { get; set; }

    public string OldPrice { get; set; }

    public bool InStock { get; set; }

    public int? StockQuantity { get; set; }

    public bool IsNew { get; set; }

    public bool Featured { get; set; }

    public string ShortDescription { get; set; }

    /// <summary>
    /// Normalized text in all store languages, used by the offline assistant for matching
    /// </summary>
    public string SearchText { get; set; }
}

/// <summary>
/// Represents data about the current customer (only their own data)
/// </summary>
public class CustomerContext
{
    public bool IsRegistered { get; set; }

    public string FirstName { get; set; }

    public ProductInfo CurrentProduct { get; set; }

    public List<string> CartLines { get; set; } = new();

    public List<int> CartProductIds { get; set; } = new();

    public List<OrderInfo> Orders { get; set; } = new();

    public List<int> PurchasedProductIds { get; set; } = new();
}

/// <summary>
/// Represents one order of the current customer
/// </summary>
public class OrderInfo
{
    public string Number { get; set; }

    public DateTime CreatedOn { get; set; }

    public string OrderStatus { get; set; }

    public string PaymentStatus { get; set; }

    public string ShippingStatus { get; set; }

    public string PaymentMethod { get; set; }

    public string ShippingMethod { get; set; }

    public string Total { get; set; }

    public string Items { get; set; }
}
