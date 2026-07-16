using System.Globalization;
using System.Text.RegularExpressions;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Warehouses;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Warehouses;

namespace TransportLogisticsManagement.Services.Warehouses;

public sealed partial class WarehouseService(
    IWarehouseRepository warehouseRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : IWarehouseService
{
    private static readonly HashSet<string> AllowedSortColumns =
    [
        "name",
        "address",
        "capacity",
        "managerName"
    ];

    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    public async Task<WarehouseIndexViewModel> GetIndexAsync(
        WarehouseIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var pageSize = AllowedPageSizes.Contains(query.PageSize)
            ? query.PageSize
            : 10;
        var sortBy = AllowedSortColumns.Contains(query.SortBy)
            ? query.SortBy
            : "name";
        var sortDirection = string.Equals(
            query.SortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase)
            ? "desc"
            : "asc";

        var result = await warehouseRepository.GetPagedAsync(
            new WarehouseQuery
            {
                SearchTerm = searchTerm,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);

        return new WarehouseIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            SearchTerm = searchTerm,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalItems = result.TotalItems,
            TotalPages = result.TotalPages
        };
    }

    public WarehouseFormViewModel GetCreateViewModel() => new();

    public async Task<WarehouseFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        return warehouse is null
            ? null
            : new WarehouseFormViewModel
            {
                Id = warehouse.Id,
                Name = warehouse.Name,
                Address = warehouse.Address,
                Capacity = warehouse.Capacity,
                ManagerName = warehouse.ManagerName
            };
    }

    public async Task<WarehouseDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (warehouse is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            warehouse.CreatedBy,
            warehouse.UpdatedBy,
            cancellationToken);
        return MapDetails(warehouse, actors);
    }

    public async Task<WarehouseOperationResult> CreateAsync(
        WarehouseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = Validate(viewModel);
        if (errors.Count > 0)
        {
            return WarehouseOperationResult.Failure(errors);
        }

        var warehouse = new Warehouse
        {
            Name = NormalizeRequiredText(viewModel.Name),
            Address = NormalizeRequiredText(viewModel.Address),
            Capacity = viewModel.Capacity!.Value,
            ManagerName = NormalizeRequiredText(viewModel.ManagerName),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId
        };

        await using var transaction = await warehouseRepository.BeginTransactionAsync(
            cancellationToken);

        await warehouseRepository.AddAsync(warehouse, cancellationToken);
        await warehouseRepository.SaveChangesAsync(cancellationToken);

        await AddAuditAsync(
            actorUserId,
            "CreateWarehouse",
            warehouse.Id.ToString(CultureInfo.InvariantCulture),
            $"Tạo kho '{warehouse.Name}'.",
            ipAddress,
            cancellationToken);
        await warehouseRepository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return WarehouseOperationResult.Success();
    }

    public async Task<WarehouseOperationResult> UpdateAsync(
        WarehouseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);

        if (warehouse is null)
        {
            return WarehouseOperationResult.NotFound();
        }

        var errors = Validate(viewModel);
        if (errors.Count > 0)
        {
            return WarehouseOperationResult.Failure(errors);
        }

        warehouse.Name = NormalizeRequiredText(viewModel.Name);
        warehouse.Address = NormalizeRequiredText(viewModel.Address);
        warehouse.Capacity = viewModel.Capacity!.Value;
        warehouse.ManagerName = NormalizeRequiredText(viewModel.ManagerName);
        warehouse.UpdatedAt = DateTimeOffset.UtcNow;
        warehouse.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateWarehouse",
            warehouse.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật kho '{warehouse.Name}'.",
            ipAddress,
            cancellationToken);

        await warehouseRepository.SaveChangesAsync(cancellationToken);
        return WarehouseOperationResult.Success();
    }

    public async Task<WarehouseOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);

        if (warehouse is null)
        {
            return WarehouseOperationResult.NotFound();
        }

        warehouse.IsDeleted = true;
        warehouse.UpdatedAt = DateTimeOffset.UtcNow;
        warehouse.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "DeleteWarehouse",
            warehouse.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm kho '{warehouse.Name}'.",
            ipAddress,
            cancellationToken);

        await warehouseRepository.SaveChangesAsync(cancellationToken);
        return WarehouseOperationResult.Success();
    }

    private static Dictionary<string, string> Validate(
        WarehouseFormViewModel viewModel)
    {
        var errors = new Dictionary<string, string>();

        ValidateRequiredText(
            viewModel.Name,
            200,
            nameof(viewModel.Name),
            "Tên kho",
            errors);
        ValidateRequiredText(
            viewModel.Address,
            500,
            nameof(viewModel.Address),
            "Địa chỉ",
            errors);
        ValidateRequiredText(
            viewModel.ManagerName,
            150,
            nameof(viewModel.ManagerName),
            "Người quản lý",
            errors);

        if (viewModel.Capacity is null or <= 0 or > 1_000_000_000_000_000)
        {
            errors[nameof(viewModel.Capacity)] =
                "Sức chứa phải lớn hơn 0 và không vượt quá 1.000.000.000.000.000.";
        }

        return errors;
    }

    private Task AddAuditAsync(
        string actorUserId,
        string action,
        string entityId,
        string details,
        string? ipAddress,
        CancellationToken cancellationToken)
    {
        return auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = actorUserId,
                Action = action,
                EntityType = nameof(Warehouse),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);
    }

    private static WarehouseListItemViewModel MapListItem(Warehouse warehouse) =>
        new()
        {
            Id = warehouse.Id,
            Name = warehouse.Name,
            Address = warehouse.Address,
            Capacity = warehouse.Capacity,
            ManagerName = warehouse.ManagerName
        };

    private static WarehouseDetailsViewModel MapDetails(
        Warehouse warehouse,
        AuditActorDisplayNames actors) =>
        new()
        {
            Id = warehouse.Id,
            Name = warehouse.Name,
            Address = warehouse.Address,
            Capacity = warehouse.Capacity,
            ManagerName = warehouse.ManagerName,
            CreatedAt = warehouse.CreatedAt,
            UpdatedAt = warehouse.UpdatedAt,
            CreatedBy = actors.CreatedBy,
            UpdatedBy = actors.UpdatedBy
        };

    private static void ValidateRequiredText(
        string? value,
        int maximumLength,
        string key,
        string displayName,
        IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[key] = $"Vui lòng nhập {displayName.ToLowerInvariant()}.";
        }
        else if (value.Trim().Length > maximumLength)
        {
            errors[key] =
                $"{displayName} không được vượt quá {maximumLength} ký tự.";
        }
    }

    private static string NormalizeRequiredText(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : MultipleWhitespaceRegex().Replace(value.Trim(), " ");

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeIpAddress(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress))
        {
            return null;
        }

        var normalized = ipAddress.Trim();
        return normalized.Length <= 45 ? normalized : normalized[..45];
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleWhitespaceRegex();
}
