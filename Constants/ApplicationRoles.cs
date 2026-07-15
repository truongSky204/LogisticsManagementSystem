namespace TransportLogisticsManagement.Constants;

public static class ApplicationRoles
{
    public const string Admin = "Admin";
    public const string Dispatcher = "Điều phối";
    public const string Warehouse = "Kho";
    public const string Accountant = "Kế toán";
    public const string Driver = "Tài xế";

    public const string AdminId = "10000000-0000-0000-0000-000000000001";
    public const string DispatcherId = "10000000-0000-0000-0000-000000000002";
    public const string WarehouseId = "10000000-0000-0000-0000-000000000003";
    public const string AccountantId = "10000000-0000-0000-0000-000000000004";
    public const string DriverId = "10000000-0000-0000-0000-000000000005";

    public static IReadOnlyList<string> Names { get; } =
    [
        Admin,
        Dispatcher,
        Warehouse,
        Accountant,
        Driver
    ];

    public static IReadOnlyList<ApplicationRoleDefinition> Definitions { get; } =
    [
        new(AdminId, Admin, "ADMIN"),
        new(DispatcherId, Dispatcher, "ĐIỀU PHỐI"),
        new(WarehouseId, Warehouse, "KHO"),
        new(AccountantId, Accountant, "KẾ TOÁN"),
        new(DriverId, Driver, "TÀI XẾ")
    ];
}

public sealed record ApplicationRoleDefinition(
    string Id,
    string Name,
    string NormalizedName);
