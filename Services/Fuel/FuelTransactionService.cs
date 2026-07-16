using System.Globalization;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Fuel;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Fuel;

namespace TransportLogisticsManagement.Services.Fuel;

public sealed class FuelTransactionService(
    IFuelTransactionRepository fuelRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : IFuelTransactionService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private const decimal MaximumDatabaseAmount = 9_999_999_999_999_999.99m;
    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    private static readonly HashSet<string> AllowedSortColumns =
    [
        "vehicle",
        "driver",
        "liters",
        "unitPrice",
        "totalAmount",
        "createdAt"
    ];

    public async Task<FuelTransactionIndexViewModel> GetIndexAsync(
        FuelTransactionIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var pageSize = AllowedPageSizes.Contains(query.PageSize)
            ? query.PageSize
            : 10;
        var sortBy = AllowedSortColumns.Contains(query.SortBy)
            ? query.SortBy
            : "createdAt";
        var sortDirection = string.Equals(
            query.SortDirection,
            "asc",
            StringComparison.OrdinalIgnoreCase)
            ? "asc"
            : "desc";
        var dateFrom = query.DateFrom?.Date;
        var dateTo = query.DateTo?.Date;
        var dateRangeError = dateFrom.HasValue &&
                             dateTo.HasValue &&
                             dateFrom.Value > dateTo.Value
            ? "Ngày bắt đầu không được lớn hơn ngày kết thúc."
            : null;

        var result = await fuelRepository.GetPagedAsync(
            new FuelTransactionQuery
            {
                SearchTerm = searchTerm,
                VehicleId = query.VehicleId is > 0 ? query.VehicleId : null,
                DriverId = query.DriverId is > 0 ? query.DriverId : null,
                CreatedFrom = dateFrom.HasValue
                    ? ToUtcStartOfDay(dateFrom.Value)
                    : null,
                CreatedToExclusive = dateTo.HasValue
                    ? ToUtcStartOfDay(dateTo.Value.AddDays(1))
                    : null,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);
        var vehicles = await fuelRepository.GetVehicleReferencesAsync(cancellationToken);
        var drivers = await fuelRepository.GetDriverReferencesAsync(cancellationToken);

        return new FuelTransactionIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            Vehicles = MapReferenceOptions(vehicles),
            Drivers = MapReferenceOptions(drivers),
            SearchTerm = searchTerm,
            VehicleId = query.VehicleId is > 0 ? query.VehicleId : null,
            DriverId = query.DriverId is > 0 ? query.DriverId : null,
            DateFrom = dateFrom,
            DateTo = dateTo,
            DateRangeError = dateRangeError,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalItems = result.TotalItems,
            TotalPages = result.TotalPages
        };
    }

    public async Task<FuelTransactionFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var viewModel = new FuelTransactionFormViewModel();
        await PopulateOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<FuelTransactionFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var transaction = await fuelRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (transaction is null)
        {
            return null;
        }

        var viewModel = new FuelTransactionFormViewModel
        {
            Id = transaction.Id,
            VehicleId = transaction.VehicleId,
            DriverId = transaction.DriverId,
            Liters = transaction.Liters,
            UnitPrice = transaction.UnitPrice
        };
        await PopulateOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<FuelTransactionDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var transaction = await fuelRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (transaction is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            transaction.CreatedBy,
            transaction.UpdatedBy,
            cancellationToken);
        return MapDetails(transaction, actors);
    }

    public async Task<bool> PopulateFormOptionsAsync(
        FuelTransactionFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default)
    {
        if (isEdit && await fuelRepository.GetByIdAsync(
                viewModel.Id,
                asTracking: false,
                cancellationToken) is null)
        {
            return false;
        }

        await PopulateOptionsAsync(viewModel, cancellationToken);
        return true;
    }

    public async Task<FuelTransactionOperationResult> CreateAsync(
        FuelTransactionFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(viewModel, cancellationToken);
        if (!TryCalculateTotal(
                viewModel,
                errors,
                out var liters,
                out var unitPrice,
                out var totalAmount))
        {
            return FuelTransactionOperationResult.Failure(errors);
        }

        if (errors.Count > 0)
        {
            return FuelTransactionOperationResult.Failure(errors);
        }

        var transaction = new FuelTransaction
        {
            VehicleId = viewModel.VehicleId!.Value,
            DriverId = viewModel.DriverId!.Value,
            Liters = liters,
            UnitPrice = unitPrice,
            TotalAmount = totalAmount,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId
        };

        await using var databaseTransaction = await fuelRepository.BeginTransactionAsync(
            cancellationToken);
        await fuelRepository.AddAsync(transaction, cancellationToken);
        await fuelRepository.SaveChangesAsync(cancellationToken);

        await AddAuditAsync(
            actorUserId,
            "CreateFuelTransaction",
            transaction.Id.ToString(CultureInfo.InvariantCulture),
            $"Tạo giao dịch {transaction.Liters:N2} lít, thành tiền {transaction.TotalAmount:N0} đồng.",
            ipAddress,
            cancellationToken);
        await fuelRepository.SaveChangesAsync(cancellationToken);
        await databaseTransaction.CommitAsync(cancellationToken);
        return FuelTransactionOperationResult.Success();
    }

    public async Task<FuelTransactionOperationResult> UpdateAsync(
        FuelTransactionFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var transaction = await fuelRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);
        if (transaction is null)
        {
            return FuelTransactionOperationResult.NotFound();
        }

        var errors = await ValidateAsync(viewModel, cancellationToken);
        if (!TryCalculateTotal(
                viewModel,
                errors,
                out var liters,
                out var unitPrice,
                out var totalAmount) ||
            errors.Count > 0)
        {
            return FuelTransactionOperationResult.Failure(errors);
        }

        transaction.VehicleId = viewModel.VehicleId!.Value;
        transaction.DriverId = viewModel.DriverId!.Value;
        transaction.Liters = liters;
        transaction.UnitPrice = unitPrice;
        transaction.TotalAmount = totalAmount;
        transaction.UpdatedAt = DateTimeOffset.UtcNow;
        transaction.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateFuelTransaction",
            transaction.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật giao dịch nhiên liệu #{transaction.Id}.",
            ipAddress,
            cancellationToken);
        await fuelRepository.SaveChangesAsync(cancellationToken);
        return FuelTransactionOperationResult.Success();
    }

    public async Task<FuelTransactionOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var transaction = await fuelRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);
        if (transaction is null)
        {
            return FuelTransactionOperationResult.NotFound();
        }

        transaction.IsDeleted = true;
        transaction.UpdatedAt = DateTimeOffset.UtcNow;
        transaction.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "DeleteFuelTransaction",
            transaction.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm giao dịch nhiên liệu #{transaction.Id}.",
            ipAddress,
            cancellationToken);
        await fuelRepository.SaveChangesAsync(cancellationToken);
        return FuelTransactionOperationResult.Success();
    }

    private async Task<Dictionary<string, string>> ValidateAsync(
        FuelTransactionFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();

        if (viewModel.VehicleId is null or <= 0)
        {
            errors[nameof(viewModel.VehicleId)] = "Vui lòng chọn phương tiện.";
        }
        else if (!await fuelRepository.VehicleExistsAsync(
                     viewModel.VehicleId.Value,
                     cancellationToken))
        {
            errors[nameof(viewModel.VehicleId)] =
                "Phương tiện không tồn tại hoặc đã bị xóa.";
        }

        if (viewModel.DriverId is null or <= 0)
        {
            errors[nameof(viewModel.DriverId)] = "Vui lòng chọn tài xế.";
        }
        else if (!await fuelRepository.DriverExistsAsync(
                     viewModel.DriverId.Value,
                     cancellationToken))
        {
            errors[nameof(viewModel.DriverId)] =
                "Tài xế không tồn tại hoặc đã bị xóa.";
        }

        if (viewModel.Liters is null or <= 0 or > MaximumDatabaseAmount)
        {
            errors[nameof(viewModel.Liters)] = "Số lít phải lớn hơn 0.";
        }

        if (viewModel.UnitPrice is null or <= 0 or > MaximumDatabaseAmount)
        {
            errors[nameof(viewModel.UnitPrice)] = "Đơn giá phải lớn hơn 0.";
        }

        return errors;
    }

    private static bool TryCalculateTotal(
        FuelTransactionFormViewModel viewModel,
        IDictionary<string, string> errors,
        out decimal liters,
        out decimal unitPrice,
        out decimal totalAmount)
    {
        liters = 0;
        unitPrice = 0;
        totalAmount = 0;
        if (!viewModel.Liters.HasValue || !viewModel.UnitPrice.HasValue ||
            viewModel.Liters.Value <= 0 || viewModel.UnitPrice.Value <= 0)
        {
            return false;
        }

        try
        {
            liters = Math.Round(
                viewModel.Liters.Value,
                2,
                MidpointRounding.AwayFromZero);
            unitPrice = Math.Round(
                viewModel.UnitPrice.Value,
                2,
                MidpointRounding.AwayFromZero);

            if (liters <= 0 || unitPrice <= 0)
            {
                errors[string.Empty] =
                    "Số lít và đơn giá phải lớn hơn 0 sau khi làm tròn.";
                return false;
            }

            totalAmount = Math.Round(
                liters * unitPrice,
                2,
                MidpointRounding.AwayFromZero);
        }
        catch (OverflowException)
        {
            errors[string.Empty] = "Thành tiền vượt quá giới hạn cho phép.";
            return false;
        }

        if (totalAmount <= 0 || totalAmount > MaximumDatabaseAmount)
        {
            errors[string.Empty] = "Thành tiền vượt quá giới hạn cho phép.";
            return false;
        }

        return true;
    }

    private async Task PopulateOptionsAsync(
        FuelTransactionFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        var vehicles = await fuelRepository.GetVehicleReferencesAsync(cancellationToken);
        var drivers = await fuelRepository.GetDriverReferencesAsync(cancellationToken);
        viewModel.Vehicles = MapReferenceOptions(vehicles);
        viewModel.Drivers = MapReferenceOptions(drivers);
    }

    private Task AddAuditAsync(
        string actorUserId,
        string action,
        string entityId,
        string details,
        string? ipAddress,
        CancellationToken cancellationToken) =>
        auditLogRepository.AddAsync(
            new AuditLog
            {
                UserId = actorUserId,
                Action = action,
                EntityType = nameof(FuelTransaction),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

    private static FuelTransactionListItemViewModel MapListItem(
        FuelTransaction transaction) => new()
        {
            Id = transaction.Id,
            VehicleDisplayName =
                $"{transaction.Vehicle.VehicleCode} - {transaction.Vehicle.LicensePlate}",
            DriverDisplayName =
                $"{transaction.Driver.DriverCode} - {transaction.Driver.FullName}",
            Liters = transaction.Liters,
            UnitPrice = transaction.UnitPrice,
            TotalAmount = transaction.TotalAmount,
            CreatedAt = transaction.CreatedAt
        };

    private static FuelTransactionDetailsViewModel MapDetails(
        FuelTransaction transaction,
        AuditActorDisplayNames actors) => new()
        {
            Id = transaction.Id,
            VehicleDisplayName =
                $"{transaction.Vehicle.VehicleCode} - {transaction.Vehicle.LicensePlate}",
            DriverDisplayName =
                $"{transaction.Driver.DriverCode} - {transaction.Driver.FullName}",
            Liters = transaction.Liters,
            UnitPrice = transaction.UnitPrice,
            TotalAmount = transaction.TotalAmount,
            CreatedAt = transaction.CreatedAt,
            UpdatedAt = transaction.UpdatedAt,
            CreatedBy = actors.CreatedBy,
            UpdatedBy = actors.UpdatedBy
        };

    private static IReadOnlyList<FuelReferenceOptionViewModel> MapReferenceOptions(
        IEnumerable<FuelReference> references) =>
        references.Select(reference => new FuelReferenceOptionViewModel
        {
            Value = reference.Id,
            DisplayName = reference.DisplayName
        }).ToList();

    private static DateTimeOffset ToUtcStartOfDay(DateTime date) =>
        new DateTimeOffset(date.Date, VietnamOffset).ToUniversalTime();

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
}
