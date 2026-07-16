using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Maintenance;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Maintenance;

namespace TransportLogisticsManagement.Services.Maintenance;

public sealed partial class MaintenanceService(
    IMaintenanceRepository maintenanceRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : IMaintenanceService
{
    private static readonly HashSet<string> AllowedSortColumns =
    [
        "vehicle",
        "maintenanceType",
        "maintenanceDate",
        "cost",
        "status"
    ];

    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    public async Task<MaintenanceIndexViewModel> GetIndexAsync(
        MaintenanceIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var status = query.Status.HasValue && Enum.IsDefined(query.Status.Value)
            ? query.Status
            : null;
        var pageSize = AllowedPageSizes.Contains(query.PageSize)
            ? query.PageSize
            : 10;
        var sortBy = AllowedSortColumns.Contains(query.SortBy)
            ? query.SortBy
            : "maintenanceDate";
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

        var result = await maintenanceRepository.GetPagedAsync(
            new MaintenanceQuery
            {
                SearchTerm = searchTerm,
                VehicleId = query.VehicleId is > 0 ? query.VehicleId : null,
                Status = status,
                DateFrom = dateFrom,
                DateTo = dateTo,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);
        var vehicles = await maintenanceRepository.GetVehicleReferencesAsync(
            cancellationToken);

        return new MaintenanceIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            Vehicles = MapVehicleOptions(vehicles),
            Statuses = BuildStatusOptions(),
            SearchTerm = searchTerm,
            VehicleId = query.VehicleId is > 0 ? query.VehicleId : null,
            Status = status,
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

    public async Task<MaintenanceFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var viewModel = new MaintenanceFormViewModel
        {
            MaintenanceDate = DateTime.Today,
            Status = MaintenanceStatus.Scheduled
        };
        await PopulateOptionsAsync(
            viewModel,
            MaintenanceStatus.Scheduled,
            isEdit: false,
            cancellationToken);
        return viewModel;
    }

    public async Task<MaintenanceFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var record = await maintenanceRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (record is null)
        {
            return null;
        }

        var viewModel = new MaintenanceFormViewModel
        {
            Id = record.Id,
            VehicleId = record.VehicleId,
            MaintenanceType = record.MaintenanceType,
            MaintenanceDate = record.MaintenanceDate,
            Cost = record.Cost,
            Status = record.Status,
            IsEdit = true,
            IsVehicleLocked = record.Status != MaintenanceStatus.Scheduled
        };
        await PopulateOptionsAsync(viewModel, record.Status, true, cancellationToken);
        return viewModel;
    }

    public async Task<MaintenanceDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var record = await maintenanceRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (record is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            record.CreatedBy,
            record.UpdatedBy,
            cancellationToken);
        return MapDetails(record, actors);
    }

    public async Task<bool> PopulateFormOptionsAsync(
        MaintenanceFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default)
    {
        var currentStatus = MaintenanceStatus.Scheduled;
        if (isEdit)
        {
            var record = await maintenanceRepository.GetByIdAsync(
                viewModel.Id,
                asTracking: false,
                cancellationToken);
            if (record is null)
            {
                return false;
            }

            currentStatus = record.Status;
            viewModel.IsEdit = true;
            viewModel.IsVehicleLocked = record.Status != MaintenanceStatus.Scheduled;
        }

        await PopulateOptionsAsync(viewModel, currentStatus, isEdit, cancellationToken);
        return true;
    }

    public async Task<MaintenanceOperationResult> CreateAsync(
        MaintenanceFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = ValidateFields(viewModel);
        if (viewModel.Status is not (
                MaintenanceStatus.Scheduled or MaintenanceStatus.InProgress))
        {
            errors[nameof(viewModel.Status)] =
                "Bản ghi mới chỉ có thể ở trạng thái Đã lên lịch hoặc Đang bảo trì.";
        }

        Vehicle? vehicle = null;
        if (viewModel.VehicleId is > 0)
        {
            vehicle = await maintenanceRepository.GetVehicleByIdAsync(
                viewModel.VehicleId.Value,
                asTracking: true,
                cancellationToken);
            if (vehicle is null)
            {
                errors[nameof(viewModel.VehicleId)] =
                    "Phương tiện không tồn tại hoặc đã bị xóa.";
            }
        }

        if (vehicle is not null && viewModel.Status == MaintenanceStatus.InProgress)
        {
            await ValidateCanStartAsync(vehicle, null, errors, cancellationToken);
        }

        if (errors.Count > 0 || vehicle is null)
        {
            return MaintenanceOperationResult.Failure(errors);
        }

        var now = DateTimeOffset.UtcNow;
        var record = new MaintenanceRecord
        {
            VehicleId = vehicle.Id,
            MaintenanceType = NormalizeRequiredText(viewModel.MaintenanceType),
            MaintenanceDate = viewModel.MaintenanceDate!.Value.Date,
            Cost = Math.Round(
                viewModel.Cost!.Value,
                2,
                MidpointRounding.AwayFromZero),
            Status = viewModel.Status,
            CreatedAt = now,
            CreatedBy = actorUserId
        };

        await using var transaction = await maintenanceRepository.BeginTransactionAsync(
            cancellationToken);
        if (record.Status == MaintenanceStatus.InProgress)
        {
            SetVehicleStatus(vehicle, VehicleStatus.Maintenance, now, actorUserId);
        }

        await maintenanceRepository.AddAsync(record, cancellationToken);

        try
        {
            await maintenanceRepository.SaveChangesAsync(cancellationToken);
            await AddAuditAsync(
                actorUserId,
                "CreateMaintenanceRecord",
                record.Id.ToString(CultureInfo.InvariantCulture),
                $"Tạo bảo trì '{record.MaintenanceType}' cho xe '{vehicle.LicensePlate}'.",
                ipAddress,
                cancellationToken);
            await maintenanceRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return MaintenanceOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            errors[string.Empty] = "Phương tiện đã có một bảo trì đang thực hiện.";
            return MaintenanceOperationResult.Failure(errors);
        }
    }

    public async Task<MaintenanceOperationResult> UpdateAsync(
        MaintenanceFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var record = await maintenanceRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);
        if (record is null)
        {
            return MaintenanceOperationResult.NotFound();
        }

        var errors = ValidateFields(viewModel);
        ValidateTransition(record.Status, viewModel.Status, errors);

        Vehicle? selectedVehicle = null;
        if (viewModel.VehicleId is > 0)
        {
            if (record.VehicleId == viewModel.VehicleId.Value)
            {
                selectedVehicle = record.Vehicle;
            }
            else
            {
                selectedVehicle = await maintenanceRepository.GetVehicleByIdAsync(
                    viewModel.VehicleId.Value,
                    asTracking: true,
                    cancellationToken);
            }

            if (selectedVehicle is null)
            {
                errors[nameof(viewModel.VehicleId)] =
                    "Phương tiện không tồn tại hoặc đã bị xóa.";
            }
        }

        if (record.Status != MaintenanceStatus.Scheduled &&
            viewModel.VehicleId != record.VehicleId)
        {
            errors[nameof(viewModel.VehicleId)] =
                "Không thể đổi phương tiện sau khi bảo trì đã bắt đầu.";
        }

        if (selectedVehicle is not null &&
            record.Status == MaintenanceStatus.Scheduled &&
            viewModel.Status == MaintenanceStatus.InProgress)
        {
            await ValidateCanStartAsync(
                selectedVehicle,
                record.Id,
                errors,
                cancellationToken);
        }

        if (errors.Count > 0 || selectedVehicle is null)
        {
            return MaintenanceOperationResult.Failure(errors);
        }

        var previousStatus = record.Status;
        var now = DateTimeOffset.UtcNow;

        await using var transaction = await maintenanceRepository.BeginTransactionAsync(
            cancellationToken);
        if (previousStatus == MaintenanceStatus.Scheduled &&
            viewModel.Status == MaintenanceStatus.InProgress)
        {
            SetVehicleStatus(
                selectedVehicle,
                VehicleStatus.Maintenance,
                now,
                actorUserId);
        }
        else if (previousStatus == MaintenanceStatus.InProgress &&
                 viewModel.Status is MaintenanceStatus.Completed or
                     MaintenanceStatus.Cancelled &&
                 record.Vehicle.Status == VehicleStatus.Maintenance)
        {
            SetVehicleStatus(
                record.Vehicle,
                VehicleStatus.Available,
                now,
                actorUserId);
        }

        record.VehicleId = selectedVehicle.Id;
        record.MaintenanceType = NormalizeRequiredText(viewModel.MaintenanceType);
        record.MaintenanceDate = viewModel.MaintenanceDate!.Value.Date;
        record.Cost = Math.Round(
            viewModel.Cost!.Value,
            2,
            MidpointRounding.AwayFromZero);
        record.Status = viewModel.Status;
        record.UpdatedAt = now;
        record.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateMaintenanceRecord",
            record.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật bảo trì '{record.MaintenanceType}' cho xe '{selectedVehicle.LicensePlate}'.",
            ipAddress,
            cancellationToken);

        try
        {
            await maintenanceRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return MaintenanceOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            errors[string.Empty] = "Phương tiện đã có một bảo trì đang thực hiện.";
            return MaintenanceOperationResult.Failure(errors);
        }
    }

    public async Task<MaintenanceOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var record = await maintenanceRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);
        if (record is null)
        {
            return MaintenanceOperationResult.NotFound();
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await maintenanceRepository.BeginTransactionAsync(
            cancellationToken);
        if (record.Status == MaintenanceStatus.InProgress &&
            record.Vehicle.Status == VehicleStatus.Maintenance)
        {
            SetVehicleStatus(
                record.Vehicle,
                VehicleStatus.Available,
                now,
                actorUserId);
        }

        record.IsDeleted = true;
        record.UpdatedAt = now;
        record.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "DeleteMaintenanceRecord",
            record.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm bảo trì '{record.MaintenanceType}' của xe '{record.Vehicle.LicensePlate}'.",
            ipAddress,
            cancellationToken);
        await maintenanceRepository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return MaintenanceOperationResult.Success();
    }

    private async Task ValidateCanStartAsync(
        Vehicle vehicle,
        int? excludedRecordId,
        IDictionary<string, string> errors,
        CancellationToken cancellationToken)
    {
        if (vehicle.Status != VehicleStatus.Available)
        {
            errors[nameof(MaintenanceFormViewModel.VehicleId)] =
                "Chỉ phương tiện đang sẵn sàng mới có thể bắt đầu bảo trì.";
            return;
        }

        if (await maintenanceRepository.HasActiveTripAsync(
                vehicle.Id,
                cancellationToken))
        {
            errors[nameof(MaintenanceFormViewModel.VehicleId)] =
                "Phương tiện đang được phân công cho một chuyến chưa kết thúc.";
            return;
        }

        if (await maintenanceRepository.HasOtherInProgressRecordAsync(
                vehicle.Id,
                excludedRecordId,
                cancellationToken))
        {
            errors[nameof(MaintenanceFormViewModel.VehicleId)] =
                "Phương tiện đã có một bảo trì đang thực hiện.";
        }
    }

    private async Task PopulateOptionsAsync(
        MaintenanceFormViewModel viewModel,
        MaintenanceStatus currentStatus,
        bool isEdit,
        CancellationToken cancellationToken)
    {
        var vehicles = await maintenanceRepository.GetVehicleReferencesAsync(
            cancellationToken);
        viewModel.Vehicles = MapVehicleOptions(vehicles);
        viewModel.Statuses = BuildStatusOptions(currentStatus, isEdit);
    }

    private static Dictionary<string, string> ValidateFields(
        MaintenanceFormViewModel viewModel)
    {
        var errors = new Dictionary<string, string>();

        if (viewModel.VehicleId is null or <= 0)
        {
            errors[nameof(viewModel.VehicleId)] = "Vui lòng chọn phương tiện.";
        }

        if (string.IsNullOrWhiteSpace(viewModel.MaintenanceType))
        {
            errors[nameof(viewModel.MaintenanceType)] =
                "Vui lòng nhập loại bảo trì.";
        }
        else if (viewModel.MaintenanceType.Trim().Length > 150)
        {
            errors[nameof(viewModel.MaintenanceType)] =
                "Loại bảo trì không được vượt quá 150 ký tự.";
        }

        if (!viewModel.MaintenanceDate.HasValue)
        {
            errors[nameof(viewModel.MaintenanceDate)] =
                "Vui lòng chọn ngày bảo trì.";
        }

        if (viewModel.Cost is null or < 0 or > 9_999_999_999_999_999.99m)
        {
            errors[nameof(viewModel.Cost)] = "Chi phí không hợp lệ.";
        }

        if (!Enum.IsDefined(viewModel.Status))
        {
            errors[nameof(viewModel.Status)] = "Trạng thái không hợp lệ.";
        }

        return errors;
    }

    private static void ValidateTransition(
        MaintenanceStatus currentStatus,
        MaintenanceStatus requestedStatus,
        IDictionary<string, string> errors)
    {
        if (!Enum.IsDefined(requestedStatus))
        {
            return;
        }

        var isAllowed = (currentStatus, requestedStatus) switch
        {
            (MaintenanceStatus.Scheduled, MaintenanceStatus.Scheduled) => true,
            (MaintenanceStatus.Scheduled, MaintenanceStatus.InProgress) => true,
            (MaintenanceStatus.Scheduled, MaintenanceStatus.Cancelled) => true,
            (MaintenanceStatus.InProgress, MaintenanceStatus.InProgress) => true,
            (MaintenanceStatus.InProgress, MaintenanceStatus.Completed) => true,
            (MaintenanceStatus.InProgress, MaintenanceStatus.Cancelled) => true,
            (MaintenanceStatus.Completed, MaintenanceStatus.Completed) => true,
            (MaintenanceStatus.Cancelled, MaintenanceStatus.Cancelled) => true,
            _ => false
        };

        if (!isAllowed)
        {
            errors[nameof(MaintenanceFormViewModel.Status)] =
                "Không thể chuyển bảo trì sang trạng thái đã chọn.";
        }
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
                EntityType = nameof(MaintenanceRecord),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

    private static MaintenanceListItemViewModel MapListItem(
        MaintenanceRecord record) => new()
        {
            Id = record.Id,
            VehicleDisplayName =
                $"{record.Vehicle.VehicleCode} - {record.Vehicle.LicensePlate}",
            MaintenanceType = record.MaintenanceType,
            MaintenanceDate = record.MaintenanceDate,
            Cost = record.Cost,
            Status = record.Status,
            StatusDisplayName = GetStatusDisplayName(record.Status),
            StatusCssClass = GetStatusCssClass(record.Status)
        };

    private static MaintenanceDetailsViewModel MapDetails(
        MaintenanceRecord record,
        AuditActorDisplayNames actors) => new()
        {
            Id = record.Id,
            VehicleId = record.VehicleId,
            VehicleCode = record.Vehicle.VehicleCode,
            LicensePlate = record.Vehicle.LicensePlate,
            MaintenanceType = record.MaintenanceType,
            MaintenanceDate = record.MaintenanceDate,
            Cost = record.Cost,
            Status = record.Status,
            StatusDisplayName = GetStatusDisplayName(record.Status),
            StatusCssClass = GetStatusCssClass(record.Status),
            CreatedAt = record.CreatedAt,
            UpdatedAt = record.UpdatedAt,
            CreatedBy = actors.CreatedBy,
            UpdatedBy = actors.UpdatedBy
        };

    private static IReadOnlyList<MaintenanceReferenceOptionViewModel> MapVehicleOptions(
        IEnumerable<MaintenanceVehicleReference> vehicles) =>
        vehicles.Select(vehicle => new MaintenanceReferenceOptionViewModel
        {
            Value = vehicle.Id,
            DisplayName = $"{vehicle.VehicleCode} - {vehicle.LicensePlate} · " +
                GetVehicleStatusDisplayName(vehicle.Status)
        }).ToList();

    private static IReadOnlyList<MaintenanceStatusOptionViewModel> BuildStatusOptions() =>
        Enum.GetValues<MaintenanceStatus>()
            .Select(status => new MaintenanceStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();

    private static IReadOnlyList<MaintenanceStatusOptionViewModel> BuildStatusOptions(
        MaintenanceStatus currentStatus,
        bool isEdit)
    {
        IEnumerable<MaintenanceStatus> statuses = isEdit
            ? currentStatus switch
            {
                MaintenanceStatus.Scheduled =>
                    [MaintenanceStatus.Scheduled, MaintenanceStatus.InProgress, MaintenanceStatus.Cancelled],
                MaintenanceStatus.InProgress =>
                    [MaintenanceStatus.InProgress, MaintenanceStatus.Completed, MaintenanceStatus.Cancelled],
                _ => [currentStatus]
            }
            : [MaintenanceStatus.Scheduled, MaintenanceStatus.InProgress];

        return statuses.Select(status => new MaintenanceStatusOptionViewModel
        {
            Value = status,
            DisplayName = GetStatusDisplayName(status)
        }).ToList();
    }

    private static string GetStatusDisplayName(MaintenanceStatus status) => status switch
    {
        MaintenanceStatus.Scheduled => "Đã lên lịch",
        MaintenanceStatus.InProgress => "Đang bảo trì",
        MaintenanceStatus.Completed => "Hoàn thành",
        MaintenanceStatus.Cancelled => "Đã hủy",
        _ => "Không xác định"
    };

    private static string GetStatusCssClass(MaintenanceStatus status) => status switch
    {
        MaintenanceStatus.Scheduled => "maintenance-status-warning",
        MaintenanceStatus.InProgress => "maintenance-status-info",
        MaintenanceStatus.Completed => "maintenance-status-success",
        MaintenanceStatus.Cancelled => "maintenance-status-danger",
        _ => "maintenance-status-secondary"
    };

    private static string GetVehicleStatusDisplayName(VehicleStatus status) => status switch
    {
        VehicleStatus.Available => "Sẵn sàng",
        VehicleStatus.InTransit => "Đang vận chuyển",
        VehicleStatus.Maintenance => "Đang bảo trì",
        VehicleStatus.Repairing => "Đang sửa chữa",
        VehicleStatus.Inactive => "Ngừng hoạt động",
        _ => "Không xác định"
    };

    private static void SetVehicleStatus(
        Vehicle vehicle,
        VehicleStatus status,
        DateTimeOffset now,
        string actorUserId)
    {
        vehicle.Status = status;
        vehicle.UpdatedAt = now;
        vehicle.UpdatedBy = actorUserId;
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

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleWhitespaceRegex();
}
