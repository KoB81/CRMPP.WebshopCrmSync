using Bogus;

namespace CRMPP.MockSystems.Data;

/// <summary>
/// In-memory fake dataset generated once at startup with a fixed seed.
/// All data is deterministic across restarts, which is critical for testing
/// idempotent sync logic — re-running a sync against the same data must
/// produce the same result.
/// </summary>
public class FakeDataStore
{
    public List<FakeProduct>  Catalog   { get; }
    public List<FakeCustomer> Customers { get; }
    public List<FakeOrder>    Orders    { get; }
    public List<FakeRefund>   Refunds   { get; }

    public FakeDataStore()
    {
        Randomizer.Seed = new Random(42);

        Catalog   = BuildProductCatalog();
        Customers = GenerateCustomers();
        Orders    = GenerateOrders(Customers, Catalog);
        Refunds   = GenerateRefunds(Orders);
    }

    // -------------------------------------------------------------------------
    // Product catalog — hardcoded, not Bogus-generated.
    // Stable SKUs and human-readable names make debugging easier than
    // random product names, and keep monetary calculations reproducible.
    // -------------------------------------------------------------------------

    private static List<FakeProduct> BuildProductCatalog() =>
    [
        // Electronics — all at 27% VAT
        new() { Sku = "SKU-E01", ProductName = "USB-C Hub 7-Port",           Category = "Electronics",    BasePrice = 34.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-E02", ProductName = "Wireless Keyboard",           Category = "Electronics",    BasePrice = 49.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-E03", ProductName = "Noise-Cancelling Headset",    Category = "Electronics",    BasePrice = 79.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-E04", ProductName = "27in Monitor Stand",          Category = "Electronics",    BasePrice = 59.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-E05", ProductName = "1080p Webcam",                Category = "Electronics",    BasePrice = 44.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-E06", ProductName = "Mechanical Keyboard",         Category = "Electronics",    BasePrice = 89.99m, TaxRate = 0.27m },

        // Office Supplies
        new() { Sku = "SKU-O01", ProductName = "A4 Notebook 200 Pages",       Category = "Office",         BasePrice =  5.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-O02", ProductName = "Ballpoint Pen Set 12pk",      Category = "Office",         BasePrice =  3.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-O03", ProductName = "Desk Organizer Bamboo",       Category = "Office",         BasePrice = 19.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-O04", ProductName = "Whiteboard Markers 8pk",      Category = "Office",         BasePrice =  7.49m, TaxRate = 0.27m },
        new() { Sku = "SKU-O05", ProductName = "Cable Management Kit",        Category = "Office",         BasePrice = 12.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-O06", ProductName = "Ergonomic Mouse Pad",         Category = "Office",         BasePrice = 16.99m, TaxRate = 0.27m },

        // Clothing
        new() { Sku = "SKU-C01", ProductName = "Classic Cotton T-Shirt",      Category = "Clothing",       BasePrice = 14.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-C02", ProductName = "Slim Fit Chinos",             Category = "Clothing",       BasePrice = 34.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-C03", ProductName = "Lightweight Hoodie",          Category = "Clothing",       BasePrice = 39.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-C04", ProductName = "Sports Running Socks 3pk",    Category = "Clothing",       BasePrice =  8.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-C05", ProductName = "Canvas Tote Bag",             Category = "Clothing",       BasePrice = 12.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-C06", ProductName = "Beanie Wool Blend",           Category = "Clothing",       BasePrice = 17.99m, TaxRate = 0.27m },
        new() { Sku = "SKU-C07", ProductName = "Leather Belt",                Category = "Clothing",       BasePrice = 22.99m, TaxRate = 0.27m },
    ];

    // -------------------------------------------------------------------------
    // Customers
    // -------------------------------------------------------------------------

    private static List<FakeCustomer> GenerateCustomers()
    {
        // European countries where the fictional webshop ships
        var countries = new[] { "DE", "AT", "HU", "PL", "CZ", "SK", "RO", "HR" };

        var faker = new Faker<FakeCustomer>()
            .RuleFor(c => c.CustomerId,  f => f.Random.Guid().ToString())
            .RuleFor(c => c.Email,       f => f.Internet.Email().ToLowerInvariant())
            .RuleFor(c => c.FirstName,   f => f.Name.FirstName())
            .RuleFor(c => c.LastName,    f => f.Name.LastName())
            .RuleFor(c => c.Phone,       f => f.Random.Bool(0.70f) ? f.Phone.PhoneNumber() : null)
            .RuleFor(c => c.CountryCode, f => f.PickRandom(countries))
            // City/PostalCode: null for ~10% — realistic incomplete records
            .RuleFor(c => c.City,        f => f.Random.Bool(0.90f) ? f.Address.City() : null)
            .RuleFor(c => c.PostalCode,  (f, c) => c.City is not null ? f.Address.ZipCode() : null);

        var customers = faker.Generate(200);

        // Intentionally duplicate the first 15 customers with the same email/name/phone
        // but a different CustomerId. These are the "second account" scenarios that the
        // dedup pipeline in Phase 4 will detect and flag.
        for (int i = 0; i < 15; i++)
        {
            var src = customers[i];
            customers.Add(new FakeCustomer
            {
                CustomerId  = Guid.NewGuid().ToString(),
                Email       = src.Email,
                FirstName   = src.FirstName,
                LastName    = src.LastName,
                Phone       = src.Phone,
                CountryCode = src.CountryCode,
                City        = src.City,
                PostalCode  = src.PostalCode,
            });
        }

        return customers;
    }

    // -------------------------------------------------------------------------
    // Orders
    // -------------------------------------------------------------------------

    private static List<FakeOrder> GenerateOrders(List<FakeCustomer> customers, List<FakeProduct> catalog)
    {
        // Build a weighted customer pool.
        // Customers 0–19  ("loyal"):       8–15 entries each → most orders
        // Customers 20–59 ("active"):       3–7 entries each
        // Customers 60–199 ("occasional"):  1–2 entries each
        // Customers 200–214 (duplicates):   0 entries — they exist for lookup only
        var rng = new Random(42);
        var pool = new List<FakeCustomer>();
        for (int i = 0; i < customers.Count; i++)
        {
            int weight = i < 20  ? rng.Next(8, 16)
                       : i < 60  ? rng.Next(3, 8)
                       : i < 200 ? rng.Next(1, 3)
                       : 0;  // duplicates: no orders
            for (int w = 0; w < weight; w++)
                pool.Add(customers[i]);
        }

        // Status distribution across 20 slots → 11/20=55% completed, 2/20=10% pending,
        // 2/20=10% cancelled, 3/20=15% fully_refunded, 2/20=10% partially_refunded
        var statuses = new[]
        {
            "completed","completed","completed","completed","completed",
            "completed","completed","completed","completed","completed","completed",
            "pending","pending",
            "cancelled","cancelled",
            "fully_refunded","fully_refunded","fully_refunded",
            "partially_refunded","partially_refunded"
        };

        var providers = new[] { "stripe","stripe","stripe","paypal","paypal","bank_transfer","cash_on_delivery" };

        var faker = new Faker<FakeOrder>()
            .RuleFor(o => o.OrderId,         f => f.Random.Guid().ToString())
            .RuleFor(o => o.Customer,        f => f.PickRandom(pool))
            .RuleFor(o => o.Status,          f => f.PickRandom(statuses))
            .RuleFor(o => o.Currency,        _ => "EUR")
            .RuleFor(o => o.PaymentProvider, f => f.PickRandom(providers))
            .RuleFor(o => o.PaymentReference, (f, o) =>
                // ~5% of orders have no payment reference (operational messiness)
                f.Random.Bool(0.95f)
                    ? o.PaymentProvider switch
                    {
                        "stripe"        => $"ch_{f.Random.AlphaNumeric(24)}",
                        "paypal"        => $"PAYID-{f.Random.AlphaNumeric(20).ToUpper()}",
                        "bank_transfer" => $"TRF{f.Random.Number(100000, 999999)}",
                        _               => $"COD{f.Random.Number(10000, 99999)}"
                    }
                    : null)
            .RuleFor(o => o.OrderedAt, f => f.Date.Between(DateTime.UtcNow.AddMonths(-18), DateTime.UtcNow))
            .RuleFor(o => o.LineItems,  (f, _) => BuildLineItems(f, catalog))
            // Monetary fields — derived from line items
            .RuleFor(o => o.SubtotalAmount, (_, o) => o.LineItems.Sum(li => li.LineTotal))
            .RuleFor(o => o.ShippingAmount, (_, o) => o.SubtotalAmount >= 75m ? 0.00m : 4.99m)
            .RuleFor(o => o.TaxAmount,      (_, o) => Math.Round(o.LineItems.Sum(li => li.LineTotal * li.TaxRate), 2))
            // Placeholders — recomputed in FinishWith after discount is applied
            .RuleFor(o => o.DiscountAmount, _ => 0m)
            .RuleFor(o => o.GrossTotal,     (_, o) => Math.Round(o.SubtotalAmount + o.ShippingAmount + o.TaxAmount, 2))
            .RuleFor(o => o.RefundedTotal,  _ => 0m)
            .RuleFor(o => o.NetTotal,       (_, o) => o.GrossTotal)
            .FinishWith((f, o) =>
            {
                // Apply coupon discount for 20% of orders (runs after all RuleFor)
                if (f.Random.Bool(0.20f))
                {
                    decimal pct = f.PickRandom(0.05m, 0.10m, 0.15m);
                    o.DiscountAmount = Math.Round(o.SubtotalAmount * pct, 2);
                    o.GrossTotal     = Math.Round(o.SubtotalAmount + o.ShippingAmount - o.DiscountAmount + o.TaxAmount, 2);
                    o.NetTotal       = o.GrossTotal;
                }

                // UpdatedAt: pending orders are never updated; all others bumped 1–72 hours
                o.UpdatedAt = o.Status == "pending"
                    ? o.OrderedAt
                    : o.OrderedAt.AddHours(f.Random.Double(1, 72));
            });

        return faker.Generate(1000);
    }

    private static List<FakeLineItem> BuildLineItems(Faker f, List<FakeProduct> catalog)
    {
        // Weighted count: 1 item = 25%, 2 = 40%, 3 = 25%, 4 = 10%
        int count = f.Random.WeightedRandom([1, 2, 3, 4], [0.25f, 0.40f, 0.25f, 0.10f]);

        // PickRandom with count picks randomly, then Distinct removes dupes
        var products = f.PickRandom(catalog, count).Distinct().ToList();

        return products.Select(p =>
        {
            int     qty  = f.Random.Int(1, 4);
            decimal line = Math.Round(p.BasePrice * qty, 2);
            return new FakeLineItem
            {
                Sku         = p.Sku,
                ProductName = p.ProductName,
                Quantity    = qty,
                UnitPrice   = p.BasePrice,
                TaxRate     = p.TaxRate,
                LineTotal   = line,
            };
        }).ToList();
    }

    // -------------------------------------------------------------------------
    // Refunds — generated after orders, mutates RefundedTotal/NetTotal in-place.
    // One refund per refundable order — prevents impossible states where
    // multiple refunds could exceed the order's GrossTotal.
    // -------------------------------------------------------------------------

    private static List<FakeRefund> GenerateRefunds(List<FakeOrder> orders)
    {
        var reasons = new string?[] { "wrong_item", "damaged", "not_as_described", "changed_mind", null };
        var pf      = new Faker();
        var refunds = new List<FakeRefund>();

        foreach (var order in orders.Where(o => o.Status == "fully_refunded"))
        {
            var refundDate = Clamp(order.UpdatedAt.AddHours(pf.Random.Double(1, 48)));
            refunds.Add(new FakeRefund
            {
                RefundId   = Guid.NewGuid().ToString(),
                Order      = order,
                Amount     = order.GrossTotal,
                Reason     = pf.PickRandom(reasons),
                RefundDate = refundDate,
            });
            order.RefundedTotal = order.GrossTotal;
            order.NetTotal      = 0m;
        }

        foreach (var order in orders.Where(o => o.Status == "partially_refunded"))
        {
            decimal pct    = Math.Round(pf.Random.Decimal(0.10m, 0.90m), 2);
            decimal amount = Math.Round(order.GrossTotal * pct, 2);
            var refundDate = Clamp(order.UpdatedAt.AddHours(pf.Random.Double(1, 48)));
            refunds.Add(new FakeRefund
            {
                RefundId   = Guid.NewGuid().ToString(),
                Order      = order,
                Amount     = amount,
                Reason     = pf.PickRandom(reasons),
                RefundDate = refundDate,
            });
            order.RefundedTotal = amount;
            order.NetTotal      = Math.Round(order.GrossTotal - amount, 2);
        }

        return refunds;

        // Guard: RefundDate must never exceed UtcNow (e.g. very recent orders)
        static DateTime Clamp(DateTime dt) =>
            dt > DateTime.UtcNow ? DateTime.UtcNow.AddMinutes(-5) : dt;
    }
}

// =============================================================================
// Data classes
// =============================================================================

public class FakeProduct
{
    public string  Sku         { get; set; } = string.Empty;
    public string  ProductName { get; set; } = string.Empty;
    public string  Category    { get; set; } = string.Empty;
    public decimal BasePrice   { get; set; }
    public decimal TaxRate     { get; set; }
}

public class FakeLineItem
{
    public string  Sku         { get; set; } = string.Empty;
    public string  ProductName { get; set; } = string.Empty;
    public int     Quantity    { get; set; }
    public decimal UnitPrice   { get; set; }
    public decimal TaxRate     { get; set; }
    public decimal LineTotal   { get; set; }  // Quantity × UnitPrice (ex-VAT)
}

public class FakeCustomer
{
    public string  CustomerId  { get; set; } = string.Empty;
    public string  Email       { get; set; } = string.Empty;
    public string  FirstName   { get; set; } = string.Empty;
    public string  LastName    { get; set; } = string.Empty;
    public string? Phone       { get; set; }
    public string  CountryCode { get; set; } = string.Empty;
    public string? City        { get; set; }
    public string? PostalCode  { get; set; }
}

public class FakeOrder
{
    public string         OrderId          { get; set; } = string.Empty;
    public FakeCustomer   Customer         { get; set; } = null!;
    public List<FakeLineItem> LineItems    { get; set; } = new();
    public string         Status           { get; set; } = string.Empty;
    public string         Currency         { get; set; } = "EUR";
    public decimal        SubtotalAmount   { get; set; }
    public decimal        ShippingAmount   { get; set; }
    public decimal        DiscountAmount   { get; set; }
    public decimal        TaxAmount        { get; set; }
    public decimal        GrossTotal       { get; set; }
    public decimal        RefundedTotal    { get; set; }
    public decimal        NetTotal         { get; set; }
    public string?        PaymentProvider  { get; set; }
    public string?        PaymentReference { get; set; }
    public DateTime       OrderedAt        { get; set; }
    public DateTime       UpdatedAt        { get; set; }
}

public class FakeRefund
{
    public string    RefundId   { get; set; } = string.Empty;
    public FakeOrder Order      { get; set; } = null!;
    public decimal   Amount     { get; set; }
    public string?   Reason     { get; set; }
    public DateTime  RefundDate { get; set; }
}
