record Account(string Code, string Name, string Description);
static class Catalog
{
    public static readonly Account[] Accounts =
    [
        new("6100", "Cleaning services", "Janitorial, window cleaning, and waste disposal for Northstar facilities."),
        new("6110", "Building maintenance", "General repairs, handyman work, and routine facility upkeep."),
        new("6120", "Electrical services", "Electrician work, lighting, and electrical repairs."),
        new("6130", "Plumbing and HVAC", "Plumbing, heating, ventilation, and air-conditioning services."),
        new("6140", "Equipment and tools", "Tool rental, small equipment purchases, and safety gear."),
        new("6150", "Office supplies", "Stationery, printer supplies, and other office consumables."),
        new("6160", "Professional fees", "Legal, accounting, consulting, and other professional services."),
        new("6170", "Travel and transport", "Fuel, parking, mileage, and public transport for facility operations."),
        new("6180", "Utilities", "Electricity, water, gas, and other utility costs for facilities."),
        new("6190", "Miscellaneous operating expenses", "Other operating expenses not covered by the accounts above."),
    ];
    public static bool Valid(string? code) => Accounts.Any(a => a.Code == code);
}
