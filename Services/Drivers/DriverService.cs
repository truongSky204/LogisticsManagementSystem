using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Drivers;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Drivers;

namespace TransportLogisticsManagement.Services.Drivers;

public sealed partial class DriverService(
    IDriverRepository driverRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : IDriverService
{
    private static readonly HashSet<string> AllowedSortColumns =
    [
        "driverCode",
        "fullName",
        "phoneNumber",
        "email",
        "drivingLicenseNumber",
        "licenseClass",
        "licenseExpiryDate",
        "status"
    ];

    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    public async Task<DriverIndexViewModel> GetIndexAsync(
        DriverIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var licenseClass = NormalizeOptionalText(query.LicenseClass) is { } selectedClass
            ? NormalizeLicenseClass(selectedClass)
            : null;
        var status = query.Status.HasValue && Enum.IsDefined(query.Status.Value)
            ? query.Status
            : null;
        var pageSize = AllowedPageSizes.Contains(query.PageSize) ? query.PageSize : 10;
        var sortBy = AllowedSortColumns.Contains(query.SortBy)
            ? query.SortBy
            : "driverCode";
        var sortDirection = string.Equals(
            query.SortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase)
            ? "desc"
            : "asc";

        var result = await driverRepository.GetPagedAsync(
            new DriverQuery
            {
                SearchTerm = searchTerm,
                NormalizedPhoneSearchTerm = searchTerm is null
                    ? null
                    : NormalizePhoneNumber(searchTerm),
                Status = status,
                LicenseClass = licenseClass,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);

        var licenseClasses = await driverRepository.GetLicenseClassesAsync(
            cancellationToken);

        return new DriverIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            Statuses = BuildStatusOptions(),
            LicenseClasses = licenseClasses,
            SearchTerm = searchTerm,
            Status = status,
            LicenseClass = licenseClass,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalItems = result.TotalItems,
            TotalPages = result.TotalPages
        };
    }

    public async Task<DriverFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.Today;
        var viewModel = new DriverFormViewModel
        {
            LicenseIssueDate = today,
            LicenseExpiryDate = today.AddYears(5),
            Status = DriverStatus.Available
        };

        await PopulateFormOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<DriverFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var driver = await driverRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (driver is null)
        {
            return null;
        }

        var viewModel = new DriverFormViewModel
        {
            Id = driver.Id,
            DriverCode = driver.DriverCode,
            FullName = driver.FullName,
            DateOfBirth = driver.DateOfBirth,
            Gender = driver.Gender,
            CitizenIdentificationNumber = driver.CitizenIdentificationNumber,
            Address = driver.Address,
            PhoneNumber = driver.PhoneNumber,
            Email = driver.Email,
            DrivingLicenseNumber = driver.DrivingLicenseNumber,
            LicenseClass = driver.LicenseClass,
            LicenseIssueDate = driver.LicenseIssueDate,
            LicenseExpiryDate = driver.LicenseExpiryDate,
            Status = driver.Status
        };

        await PopulateFormOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<DriverDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var driver = await driverRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (driver is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            driver.CreatedBy,
            driver.UpdatedBy,
            cancellationToken);
        return MapDetails(driver, actors);
    }

    public async Task PopulateFormOptionsAsync(
        DriverFormViewModel viewModel,
        CancellationToken cancellationToken = default)
    {
        viewModel.GenderOptions = BuildGenderOptions();
        viewModel.Statuses = BuildStatusOptions();
        viewModel.LicenseClassSuggestions =
            await driverRepository.GetLicenseClassesAsync(cancellationToken);
    }

    public async Task<DriverOperationResult> CreateAsync(
        DriverFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(viewModel, null, cancellationToken);
        if (errors.Count > 0)
        {
            return DriverOperationResult.Failure(errors);
        }

        var now = DateTimeOffset.UtcNow;
        var driver = new Driver
        {
            DriverCode = NormalizeDriverCode(viewModel.DriverCode),
            FullName = viewModel.FullName.Trim(),
            DateOfBirth = viewModel.DateOfBirth!.Value.Date,
            Gender = viewModel.Gender!.Value,
            CitizenIdentificationNumber =
                viewModel.CitizenIdentificationNumber.Trim(),
            Address = viewModel.Address.Trim(),
            PhoneNumber = NormalizePhoneNumber(viewModel.PhoneNumber),
            Email = viewModel.Email.Trim(),
            DrivingLicenseNumber = NormalizeDrivingLicenseForDisplay(
                viewModel.DrivingLicenseNumber),
            NormalizedDrivingLicenseNumber = NormalizeDrivingLicense(
                viewModel.DrivingLicenseNumber),
            LicenseClass = NormalizeLicenseClass(viewModel.LicenseClass),
            LicenseIssueDate = viewModel.LicenseIssueDate!.Value.Date,
            LicenseExpiryDate = viewModel.LicenseExpiryDate!.Value.Date,
            Status = viewModel.Status,
            CreatedAt = now,
            CreatedBy = actorUserId
        };

        await using var transaction = await driverRepository.BeginTransactionAsync(
            cancellationToken);

        await driverRepository.AddAsync(driver, cancellationToken);

        try
        {
            await driverRepository.SaveChangesAsync(cancellationToken);

            await AddAuditAsync(
                actorUserId,
                "CreateDriver",
                driver.Id.ToString(CultureInfo.InvariantCulture),
                $"Tạo tài xế '{driver.DriverCode}' - '{driver.FullName}'.",
                ipAddress,
                cancellationToken);
            await driverRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return DriverOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return DriverOperationResult.Failure(
                string.Empty,
                "Mã tài xế hoặc số GPLX đã tồn tại.");
        }
    }

    public async Task<DriverOperationResult> UpdateAsync(
        DriverFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var driver = await driverRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);

        if (driver is null)
        {
            return DriverOperationResult.NotFound();
        }

        var errors = await ValidateAsync(viewModel, viewModel.Id, cancellationToken);
        if (errors.Count > 0)
        {
            return DriverOperationResult.Failure(errors);
        }

        driver.DriverCode = NormalizeDriverCode(viewModel.DriverCode);
        driver.FullName = viewModel.FullName.Trim();
        driver.DateOfBirth = viewModel.DateOfBirth!.Value.Date;
        driver.Gender = viewModel.Gender!.Value;
        driver.CitizenIdentificationNumber =
            viewModel.CitizenIdentificationNumber.Trim();
        driver.Address = viewModel.Address.Trim();
        driver.PhoneNumber = NormalizePhoneNumber(viewModel.PhoneNumber);
        driver.Email = viewModel.Email.Trim();
        driver.DrivingLicenseNumber = NormalizeDrivingLicenseForDisplay(
            viewModel.DrivingLicenseNumber);
        driver.NormalizedDrivingLicenseNumber = NormalizeDrivingLicense(
            viewModel.DrivingLicenseNumber);
        driver.LicenseClass = NormalizeLicenseClass(viewModel.LicenseClass);
        driver.LicenseIssueDate = viewModel.LicenseIssueDate!.Value.Date;
        driver.LicenseExpiryDate = viewModel.LicenseExpiryDate!.Value.Date;
        driver.Status = viewModel.Status;
        driver.UpdatedAt = DateTimeOffset.UtcNow;
        driver.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateDriver",
            driver.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật tài xế '{driver.DriverCode}' - '{driver.FullName}'.",
            ipAddress,
            cancellationToken);

        try
        {
            await driverRepository.SaveChangesAsync(cancellationToken);
            return DriverOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return DriverOperationResult.Failure(
                string.Empty,
                "Mã tài xế hoặc số GPLX đã tồn tại.");
        }
    }

    public async Task<DriverOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var driver = await driverRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);

        if (driver is null)
        {
            return DriverOperationResult.NotFound();
        }

        if (driver.Status == DriverStatus.InTransit)
        {
            return DriverOperationResult.Failure(
                string.Empty,
                "Không thể xóa tài xế đang chạy.");
        }

        driver.IsDeleted = true;
        driver.UpdatedAt = DateTimeOffset.UtcNow;
        driver.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "DeleteDriver",
            driver.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm tài xế '{driver.DriverCode}' - '{driver.FullName}'.",
            ipAddress,
            cancellationToken);

        await driverRepository.SaveChangesAsync(cancellationToken);
        return DriverOperationResult.Success();
    }

    private async Task<Dictionary<string, string>> ValidateAsync(
        DriverFormViewModel viewModel,
        int? excludedDriverId,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        var driverCode = NormalizeDriverCode(viewModel.DriverCode);
        var normalizedDrivingLicense = NormalizeDrivingLicense(
            viewModel.DrivingLicenseNumber);

        if (string.IsNullOrWhiteSpace(driverCode))
        {
            errors[nameof(viewModel.DriverCode)] = "Vui lòng nhập mã tài xế.";
        }
        else if (driverCode.Length > 30)
        {
            errors[nameof(viewModel.DriverCode)] =
                "Mã tài xế không được vượt quá 30 ký tự.";
        }
        else if (await driverRepository.DriverCodeExistsAsync(
                     driverCode,
                     excludedDriverId,
                     cancellationToken))
        {
            errors[nameof(viewModel.DriverCode)] = "Mã tài xế đã tồn tại.";
        }

        if (string.IsNullOrWhiteSpace(viewModel.FullName) ||
            viewModel.FullName.Trim().Length > 150)
        {
            errors[nameof(viewModel.FullName)] =
                "Họ và tên là bắt buộc và không được vượt quá 150 ký tự.";
        }

        if (!viewModel.DateOfBirth.HasValue)
        {
            errors[nameof(viewModel.DateOfBirth)] = "Vui lòng chọn ngày sinh.";
        }
        else if (viewModel.DateOfBirth.Value.Date > DateTime.Today)
        {
            errors[nameof(viewModel.DateOfBirth)] =
                "Ngày sinh không được lớn hơn ngày hiện tại.";
        }

        if (!viewModel.Gender.HasValue || !Enum.IsDefined(viewModel.Gender.Value))
        {
            errors[nameof(viewModel.Gender)] = "Giới tính không hợp lệ.";
        }

        if (string.IsNullOrWhiteSpace(viewModel.CitizenIdentificationNumber) ||
            viewModel.CitizenIdentificationNumber.Trim().Length > 20)
        {
            errors[nameof(viewModel.CitizenIdentificationNumber)] =
                "Số CCCD là bắt buộc và không được vượt quá 20 ký tự.";
        }

        if (string.IsNullOrWhiteSpace(viewModel.Address) ||
            viewModel.Address.Trim().Length > 500)
        {
            errors[nameof(viewModel.Address)] =
                "Địa chỉ là bắt buộc và không được vượt quá 500 ký tự.";
        }

        var phoneNumber = viewModel.PhoneNumber?.Trim() ?? string.Empty;
        var normalizedPhoneNumber = NormalizePhoneNumber(phoneNumber);
        if (phoneNumber.Length == 0 ||
            phoneNumber.Length > 20 ||
            !new PhoneAttribute().IsValid(phoneNumber) ||
            !NormalizedPhoneNumberRegex().IsMatch(normalizedPhoneNumber))
        {
            errors[nameof(viewModel.PhoneNumber)] =
                "Số điện thoại phải có từ 8 đến 15 chữ số và đúng định dạng.";
        }

        var email = viewModel.Email?.Trim() ?? string.Empty;
        if (email.Length == 0 ||
            email.Length > 256 ||
            !new EmailAddressAttribute().IsValid(email))
        {
            errors[nameof(viewModel.Email)] =
                "Email không đúng định dạng hoặc vượt quá 256 ký tự.";
        }

        if (string.IsNullOrWhiteSpace(normalizedDrivingLicense))
        {
            errors[nameof(viewModel.DrivingLicenseNumber)] =
                "Vui lòng nhập số GPLX hợp lệ.";
        }
        else if ((viewModel.DrivingLicenseNumber?.Trim().Length ?? 0) > 30)
        {
            errors[nameof(viewModel.DrivingLicenseNumber)] =
                "Số GPLX không được vượt quá 30 ký tự.";
        }
        else if (await driverRepository.DrivingLicenseExistsAsync(
                     normalizedDrivingLicense,
                     excludedDriverId,
                     cancellationToken))
        {
            errors[nameof(viewModel.DrivingLicenseNumber)] = "Số GPLX đã tồn tại.";
        }

        var licenseClass = NormalizeLicenseClass(viewModel.LicenseClass);
        if (string.IsNullOrWhiteSpace(licenseClass) || licenseClass.Length > 20)
        {
            errors[nameof(viewModel.LicenseClass)] =
                "Hạng GPLX là bắt buộc và không được vượt quá 20 ký tự.";
        }

        if (!viewModel.LicenseIssueDate.HasValue)
        {
            errors[nameof(viewModel.LicenseIssueDate)] =
                "Vui lòng chọn ngày cấp GPLX.";
        }

        if (!viewModel.LicenseExpiryDate.HasValue)
        {
            errors[nameof(viewModel.LicenseExpiryDate)] =
                "Vui lòng chọn ngày hết hạn GPLX.";
        }

        if (viewModel.LicenseIssueDate.HasValue &&
            viewModel.LicenseExpiryDate.HasValue &&
            viewModel.LicenseIssueDate.Value.Date >
            viewModel.LicenseExpiryDate.Value.Date)
        {
            errors[nameof(viewModel.LicenseExpiryDate)] =
                "Ngày cấp GPLX không được lớn hơn ngày hết hạn GPLX.";
        }

        if (!Enum.IsDefined(viewModel.Status))
        {
            errors[nameof(viewModel.Status)] = "Trạng thái tài xế không hợp lệ.";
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
                EntityType = nameof(Driver),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);
    }

    private static DriverListItemViewModel MapListItem(Driver driver) => new()
    {
        Id = driver.Id,
        DriverCode = driver.DriverCode,
        FullName = driver.FullName,
        PhoneNumber = driver.PhoneNumber,
        Email = driver.Email,
        DrivingLicenseNumber = driver.DrivingLicenseNumber,
        LicenseClass = driver.LicenseClass,
        LicenseExpiryDate = driver.LicenseExpiryDate,
        AssignedVehicleDisplayName = "Chưa phân công",
        StatusDisplayName = GetStatusDisplayName(driver.Status),
        StatusCssClass = GetStatusCssClass(driver.Status),
        LicenseExpiryCssClass = GetLicenseExpiryCssClass(driver.LicenseExpiryDate)
    };

    private static DriverDetailsViewModel MapDetails(
        Driver driver,
        AuditActorDisplayNames actors) => new()
    {
        Id = driver.Id,
        DriverCode = driver.DriverCode,
        FullName = driver.FullName,
        DateOfBirth = driver.DateOfBirth,
        GenderDisplayName = GetGenderDisplayName(driver.Gender),
        CitizenIdentificationNumber = driver.CitizenIdentificationNumber,
        Address = driver.Address,
        PhoneNumber = driver.PhoneNumber,
        Email = driver.Email,
        DrivingLicenseNumber = driver.DrivingLicenseNumber,
        LicenseClass = driver.LicenseClass,
        LicenseIssueDate = driver.LicenseIssueDate,
        LicenseExpiryDate = driver.LicenseExpiryDate,
        LicenseExpiryCssClass = GetLicenseExpiryCssClass(driver.LicenseExpiryDate),
        AssignedVehicleDisplayName = "Chưa phân công",
        StatusDisplayName = GetStatusDisplayName(driver.Status),
        StatusCssClass = GetStatusCssClass(driver.Status),
        CreatedAt = driver.CreatedAt,
        UpdatedAt = driver.UpdatedAt,
        CreatedBy = actors.CreatedBy,
        UpdatedBy = actors.UpdatedBy
    };

    private static IReadOnlyList<DriverGenderOptionViewModel> BuildGenderOptions()
    {
        return Enum.GetValues<DriverGender>()
            .Select(gender => new DriverGenderOptionViewModel
            {
                Value = gender,
                DisplayName = GetGenderDisplayName(gender)
            })
            .ToList();
    }

    private static IReadOnlyList<DriverStatusOptionViewModel> BuildStatusOptions()
    {
        return Enum.GetValues<DriverStatus>()
            .Select(status => new DriverStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();
    }

    private static string GetGenderDisplayName(DriverGender gender) => gender switch
    {
        DriverGender.Male => "Nam",
        DriverGender.Female => "Nữ",
        DriverGender.Other => "Khác",
        _ => "Không xác định"
    };

    private static string GetStatusDisplayName(DriverStatus status) => status switch
    {
        DriverStatus.Available => "Sẵn sàng",
        DriverStatus.InTransit => "Đang chạy",
        DriverStatus.OnLeave => "Nghỉ phép",
        DriverStatus.Resigned => "Nghỉ việc",
        _ => "Không xác định"
    };

    private static string GetStatusCssClass(DriverStatus status) => status switch
    {
        DriverStatus.Available => "status-success",
        DriverStatus.InTransit => "status-info",
        DriverStatus.OnLeave => "status-warning",
        DriverStatus.Resigned => "status-secondary",
        _ => "status-secondary"
    };

    private static string GetLicenseExpiryCssClass(DateTime expiryDate)
    {
        var daysRemaining = (expiryDate.Date - DateTime.Today).TotalDays;
        return daysRemaining switch
        {
            < 0 => "expiry-danger",
            <= 30 => "expiry-warning",
            _ => "expiry-normal"
        };
    }

    private static string NormalizeDriverCode(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();

    private static string NormalizePhoneNumber(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : PhoneSeparatorsRegex().Replace(value.Trim(), string.Empty);

    private static string NormalizeDrivingLicense(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : DrivingLicenseSeparatorsRegex()
                .Replace(value.Trim().ToUpperInvariant(), string.Empty);

    private static string NormalizeDrivingLicenseForDisplay(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : MultipleWhitespaceRegex()
                .Replace(value.Trim().ToUpperInvariant(), " ");

    private static string NormalizeLicenseClass(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : MultipleWhitespaceRegex()
                .Replace(value.Trim().ToUpperInvariant(), " ");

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

    [GeneratedRegex(@"[\s().\-]")]
    private static partial Regex PhoneSeparatorsRegex();

    [GeneratedRegex(@"^\+?[0-9]{8,15}$")]
    private static partial Regex NormalizedPhoneNumberRegex();

    [GeneratedRegex(@"[\s.\-]")]
    private static partial Regex DrivingLicenseSeparatorsRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleWhitespaceRegex();
}
