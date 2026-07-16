using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Vehicles;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Vehicles;

namespace TransportLogisticsManagement.Services.Vehicles;

public sealed partial class VehicleService(
    IVehicleRepository vehicleRepository,
    IAuditActorService auditActorService)
    : IVehicleService
{
    private static readonly HashSet<string> AllowedSortColumns =
    [
        "vehicleCode",
        "licensePlate",
        "vehicleType",
        "brand",
        "manufactureYear",
        "loadCapacity",
        "registrationDate",
        "registrationExpiryDate",
        "status"
    ];

    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    public async Task<VehicleIndexViewModel> GetIndexAsync(
        VehicleIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = string.IsNullOrWhiteSpace(query.SearchTerm)
            ? null
            : query.SearchTerm.Trim();
        var pageSize = AllowedPageSizes.Contains(query.PageSize) ? query.PageSize : 10;
        var page = Math.Max(query.Page, 1);
        var sortBy = AllowedSortColumns.Contains(query.SortBy)
            ? query.SortBy
            : "vehicleCode";
        var sortDirection = string.Equals(
            query.SortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase)
            ? "desc"
            : "asc";

        var result = await vehicleRepository.GetPagedAsync(
            new VehicleQuery
            {
                SearchTerm = searchTerm,
                NormalizedSearchTerm = searchTerm is null
                    ? null
                    : NormalizeLicensePlate(searchTerm),
                VehicleTypeId = query.VehicleTypeId,
                Status = query.Status,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        var vehicleTypes = await vehicleRepository.GetVehicleTypesAsync(cancellationToken);

        return new VehicleIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            VehicleTypes = vehicleTypes.Select(MapVehicleTypeOption).ToList(),
            Statuses = BuildStatusOptions(),
            SearchTerm = searchTerm,
            VehicleTypeId = query.VehicleTypeId,
            Status = query.Status,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Page = result.Page,
            PageSize = pageSize,
            TotalItems = result.TotalItems,
            TotalPages = result.TotalPages
        };
    }

    public async Task<VehicleFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        var viewModel = new VehicleFormViewModel
        {
            ManufactureYear = today.Year,
            RegistrationDate = today,
            RegistrationExpiryDate = today.AddYears(1),
            Status = VehicleStatus.Available
        };

        await PopulateFormOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<VehicleFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (vehicle is null)
        {
            return null;
        }

        var viewModel = new VehicleFormViewModel
        {
            Id = vehicle.Id,
            VehicleCode = vehicle.VehicleCode,
            LicensePlate = vehicle.LicensePlate,
            VehicleTypeId = vehicle.VehicleTypeId,
            Brand = vehicle.Brand,
            ManufactureYear = vehicle.ManufactureYear,
            LoadCapacity = vehicle.LoadCapacity,
            Color = vehicle.Color,
            RegistrationDate = vehicle.RegistrationDate,
            RegistrationExpiryDate = vehicle.RegistrationExpiryDate,
            Status = vehicle.Status,
            Notes = vehicle.Notes
        };

        await PopulateFormOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<VehicleDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (vehicle is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            vehicle.CreatedBy,
            vehicle.UpdatedBy,
            cancellationToken);

        return MapDetails(vehicle, actors);
    }

    public async Task PopulateFormOptionsAsync(
        VehicleFormViewModel viewModel,
        CancellationToken cancellationToken = default)
    {
        var vehicleTypes = await vehicleRepository.GetVehicleTypesAsync(cancellationToken);
        viewModel.VehicleTypes = vehicleTypes.Select(MapVehicleTypeOption).ToList();
        viewModel.Statuses = BuildStatusOptions();
    }

    public async Task<VehicleOperationResult> CreateAsync(
        VehicleFormViewModel viewModel,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(viewModel, null, cancellationToken);
        if (errors.Count > 0)
        {
            return VehicleOperationResult.Failure(errors);
        }

        var now = DateTimeOffset.UtcNow;
        var vehicle = new Vehicle
        {
            VehicleCode = NormalizeVehicleCode(viewModel.VehicleCode),
            LicensePlate = NormalizeLicensePlateForDisplay(viewModel.LicensePlate),
            NormalizedLicensePlate = NormalizeLicensePlate(viewModel.LicensePlate),
            VehicleTypeId = viewModel.VehicleTypeId,
            Brand = viewModel.Brand.Trim(),
            ManufactureYear = viewModel.ManufactureYear,
            LoadCapacity = viewModel.LoadCapacity,
            Color = NormalizeOptionalText(viewModel.Color),
            RegistrationDate = viewModel.RegistrationDate!.Value.Date,
            RegistrationExpiryDate = viewModel.RegistrationExpiryDate!.Value.Date,
            Status = viewModel.Status,
            Notes = NormalizeOptionalText(viewModel.Notes),
            CreatedAt = now,
            CreatedBy = NormalizeActor(actor)
        };

        await vehicleRepository.AddAsync(vehicle, cancellationToken);

        try
        {
            await vehicleRepository.SaveChangesAsync(cancellationToken);
            return VehicleOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return VehicleOperationResult.Failure(
                string.Empty,
                "Biển số xe hoặc mã phương tiện đã tồn tại.");
        }
    }

    public async Task<VehicleOperationResult> UpdateAsync(
        VehicleFormViewModel viewModel,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);

        if (vehicle is null)
        {
            return VehicleOperationResult.NotFound();
        }

        var errors = await ValidateAsync(viewModel, viewModel.Id, cancellationToken);
        if (errors.Count > 0)
        {
            return VehicleOperationResult.Failure(errors);
        }

        vehicle.VehicleCode = NormalizeVehicleCode(viewModel.VehicleCode);
        vehicle.LicensePlate = NormalizeLicensePlateForDisplay(viewModel.LicensePlate);
        vehicle.NormalizedLicensePlate = NormalizeLicensePlate(viewModel.LicensePlate);
        vehicle.VehicleTypeId = viewModel.VehicleTypeId;
        vehicle.Brand = viewModel.Brand.Trim();
        vehicle.ManufactureYear = viewModel.ManufactureYear;
        vehicle.LoadCapacity = viewModel.LoadCapacity;
        vehicle.Color = NormalizeOptionalText(viewModel.Color);
        vehicle.RegistrationDate = viewModel.RegistrationDate!.Value.Date;
        vehicle.RegistrationExpiryDate = viewModel.RegistrationExpiryDate!.Value.Date;
        vehicle.Status = viewModel.Status;
        vehicle.Notes = NormalizeOptionalText(viewModel.Notes);
        vehicle.UpdatedAt = DateTimeOffset.UtcNow;
        vehicle.UpdatedBy = NormalizeActor(actor);

        try
        {
            await vehicleRepository.SaveChangesAsync(cancellationToken);
            return VehicleOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return VehicleOperationResult.Failure(
                string.Empty,
                "Biển số xe hoặc mã phương tiện đã tồn tại.");
        }
    }

    public async Task<VehicleOperationResult> SoftDeleteAsync(
        int id,
        string actor,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await vehicleRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);

        if (vehicle is null)
        {
            return VehicleOperationResult.NotFound();
        }

        if (vehicle.Status == VehicleStatus.InTransit)
        {
            return VehicleOperationResult.Failure(
                string.Empty,
                "Không thể xóa phương tiện đang vận chuyển.");
        }

        vehicle.IsDeleted = true;
        vehicle.UpdatedAt = DateTimeOffset.UtcNow;
        vehicle.UpdatedBy = NormalizeActor(actor);

        await vehicleRepository.SaveChangesAsync(cancellationToken);
        return VehicleOperationResult.Success();
    }

    private async Task<Dictionary<string, string>> ValidateAsync(
        VehicleFormViewModel viewModel,
        int? excludedVehicleId,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        var vehicleCode = NormalizeVehicleCode(viewModel.VehicleCode);
        var normalizedLicensePlate = NormalizeLicensePlate(viewModel.LicensePlate);

        if (string.IsNullOrWhiteSpace(vehicleCode))
        {
            errors[nameof(viewModel.VehicleCode)] = "Vui lòng nhập mã phương tiện.";
        }
        else if (vehicleCode.Length > 30)
        {
            errors[nameof(viewModel.VehicleCode)] =
                "Mã phương tiện không được vượt quá 30 ký tự.";
        }
        else if (await vehicleRepository.VehicleCodeExistsAsync(
                     vehicleCode,
                     excludedVehicleId,
                     cancellationToken))
        {
            errors[nameof(viewModel.VehicleCode)] = "Mã phương tiện đã tồn tại.";
        }

        if (string.IsNullOrWhiteSpace(normalizedLicensePlate))
        {
            errors[nameof(viewModel.LicensePlate)] = "Biển số xe không hợp lệ.";
        }
        else if (viewModel.LicensePlate.Trim().Length > 20)
        {
            errors[nameof(viewModel.LicensePlate)] =
                "Biển số xe không được vượt quá 20 ký tự.";
        }
        else if (await vehicleRepository.LicensePlateExistsAsync(
                     normalizedLicensePlate,
                     excludedVehicleId,
                     cancellationToken))
        {
            errors[nameof(viewModel.LicensePlate)] = "Biển số xe đã tồn tại.";
        }

        if (viewModel.VehicleTypeId <= 0 ||
            !await vehicleRepository.VehicleTypeExistsAsync(
                viewModel.VehicleTypeId,
                cancellationToken))
        {
            errors[nameof(viewModel.VehicleTypeId)] = "Loại xe đã chọn không tồn tại.";
        }

        if (string.IsNullOrWhiteSpace(viewModel.Brand))
        {
            errors[nameof(viewModel.Brand)] = "Vui lòng nhập hãng xe.";
        }
        else if (viewModel.Brand.Trim().Length > 100)
        {
            errors[nameof(viewModel.Brand)] =
                "Hãng xe không được vượt quá 100 ký tự.";
        }

        if (!string.IsNullOrWhiteSpace(viewModel.Color) &&
            viewModel.Color.Trim().Length > 50)
        {
            errors[nameof(viewModel.Color)] =
                "Màu xe không được vượt quá 50 ký tự.";
        }

        if (!string.IsNullOrWhiteSpace(viewModel.Notes) &&
            viewModel.Notes.Trim().Length > 1000)
        {
            errors[nameof(viewModel.Notes)] =
                "Ghi chú không được vượt quá 1.000 ký tự.";
        }

        if (viewModel.LoadCapacity is <= 0 or > 1_000_000)
        {
            errors[nameof(viewModel.LoadCapacity)] =
                "Tải trọng phải lớn hơn 0 và không vượt quá 1.000.000 tấn.";
        }

        if (viewModel.ManufactureYear < 1900 ||
            viewModel.ManufactureYear > DateTime.Today.Year + 1)
        {
            errors[nameof(viewModel.ManufactureYear)] = "Năm sản xuất không hợp lệ.";
        }

        if (!viewModel.RegistrationDate.HasValue)
        {
            errors[nameof(viewModel.RegistrationDate)] = "Vui lòng nhập ngày đăng kiểm.";
        }

        if (!viewModel.RegistrationExpiryDate.HasValue)
        {
            errors[nameof(viewModel.RegistrationExpiryDate)] =
                "Vui lòng nhập ngày hết hạn đăng kiểm.";
        }

        if (viewModel.RegistrationDate.HasValue &&
            viewModel.RegistrationExpiryDate.HasValue &&
            viewModel.RegistrationDate.Value.Date >
            viewModel.RegistrationExpiryDate.Value.Date)
        {
            errors[nameof(viewModel.RegistrationExpiryDate)] =
                "Ngày đăng kiểm không được lớn hơn ngày hết hạn đăng kiểm.";
        }

        if (!Enum.IsDefined(viewModel.Status))
        {
            errors[nameof(viewModel.Status)] = "Trạng thái phương tiện không hợp lệ.";
        }

        return errors;
    }

    private static VehicleListItemViewModel MapListItem(Vehicle vehicle) => new()
    {
        Id = vehicle.Id,
        VehicleCode = vehicle.VehicleCode,
        LicensePlate = vehicle.LicensePlate,
        VehicleTypeName = vehicle.VehicleType.Name,
        Brand = vehicle.Brand,
        ManufactureYear = vehicle.ManufactureYear,
        LoadCapacity = vehicle.LoadCapacity,
        ResponsibleDriverName = "Chưa phân công",
        RegistrationDate = vehicle.RegistrationDate,
        RegistrationExpiryDate = vehicle.RegistrationExpiryDate,
        RegistrationExpiryCssClass = GetRegistrationExpiryCssClass(
            vehicle.RegistrationExpiryDate),
        StatusDisplayName = GetStatusDisplayName(vehicle.Status),
        StatusCssClass = GetStatusCssClass(vehicle.Status)
    };

    private static VehicleDetailsViewModel MapDetails(
        Vehicle vehicle,
        AuditActorDisplayNames actors) => new()
    {
        Id = vehicle.Id,
        VehicleCode = vehicle.VehicleCode,
        LicensePlate = vehicle.LicensePlate,
        VehicleTypeName = vehicle.VehicleType.Name,
        Brand = vehicle.Brand,
        ManufactureYear = vehicle.ManufactureYear,
        LoadCapacity = vehicle.LoadCapacity,
        Color = vehicle.Color,
        ResponsibleDriverName = "Chưa phân công",
        RegistrationDate = vehicle.RegistrationDate,
        RegistrationExpiryDate = vehicle.RegistrationExpiryDate,
        RegistrationExpiryCssClass = GetRegistrationExpiryCssClass(
            vehicle.RegistrationExpiryDate),
        StatusDisplayName = GetStatusDisplayName(vehicle.Status),
        StatusCssClass = GetStatusCssClass(vehicle.Status),
        Notes = vehicle.Notes,
        CreatedAt = vehicle.CreatedAt,
        CreatedBy = actors.CreatedBy,
        UpdatedAt = vehicle.UpdatedAt,
        UpdatedBy = actors.UpdatedBy
    };

    private static VehicleTypeOptionViewModel MapVehicleTypeOption(
        VehicleType vehicleType) => new()
        {
            Id = vehicleType.Id,
            Name = vehicleType.Name
        };

    private static IReadOnlyList<VehicleStatusOptionViewModel> BuildStatusOptions()
    {
        return Enum.GetValues<VehicleStatus>()
            .Select(status => new VehicleStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();
    }

    private static string GetStatusDisplayName(VehicleStatus status) => status switch
    {
        VehicleStatus.Available => "Sẵn sàng",
        VehicleStatus.InTransit => "Đang vận chuyển",
        VehicleStatus.Maintenance => "Đang bảo trì",
        VehicleStatus.Repairing => "Đang sửa chữa",
        VehicleStatus.Inactive => "Ngừng hoạt động",
        _ => "Không xác định"
    };

    private static string GetStatusCssClass(VehicleStatus status) => status switch
    {
        VehicleStatus.Available => "status-success",
        VehicleStatus.InTransit => "status-info",
        VehicleStatus.Maintenance => "status-warning",
        VehicleStatus.Repairing => "status-danger",
        VehicleStatus.Inactive => "status-secondary",
        _ => "status-secondary"
    };

    private static string GetRegistrationExpiryCssClass(DateTime expiryDate)
    {
        var daysRemaining = (expiryDate.Date - DateTime.Today).TotalDays;
        return daysRemaining switch
        {
            < 0 => "registration-danger",
            <= 30 => "registration-warning",
            _ => "registration-normal"
        };
    }

    private static string NormalizeVehicleCode(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();

    private static string NormalizeLicensePlate(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : LicensePlateSeparatorsRegex()
                .Replace(value.Trim().ToUpperInvariant(), string.Empty);

    private static string NormalizeLicensePlateForDisplay(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : MultipleWhitespaceRegex()
                .Replace(value.Trim().ToUpperInvariant(), " ");

    private static string? NormalizeOptionalText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string NormalizeActor(string actor)
    {
        var normalizedActor = string.IsNullOrWhiteSpace(actor) ? "system" : actor.Trim();
        return normalizedActor.Length <= 100
            ? normalizedActor
            : normalizedActor[..100];
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };

    [GeneratedRegex(@"[\s.\-]")]
    private static partial Regex LicensePlateSeparatorsRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleWhitespaceRegex();
}
