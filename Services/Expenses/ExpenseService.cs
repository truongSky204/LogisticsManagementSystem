using System.Globalization;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Expenses;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Expenses;

namespace TransportLogisticsManagement.Services.Expenses;

public sealed class ExpenseService(
    IExpenseRepository expenseRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : IExpenseService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private const decimal MaximumDatabaseAmount = 9_999_999_999_999_999.99m;
    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    private static readonly HashSet<string> AllowedSortColumns =
    [
        "expenseType",
        "trip",
        "vehicle",
        "amount",
        "createdAt"
    ];

    public async Task<ExpenseIndexViewModel> GetIndexAsync(
        ExpenseIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var expenseType = query.ExpenseType.HasValue &&
                          Enum.IsDefined(query.ExpenseType.Value)
            ? query.ExpenseType
            : null;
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

        var result = await expenseRepository.GetPagedAsync(
            new ExpenseQuery
            {
                SearchTerm = searchTerm,
                ExpenseType = expenseType,
                VehicleId = query.VehicleId is > 0 ? query.VehicleId : null,
                TripId = query.TripId is > 0 ? query.TripId : null,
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
        var vehicles = await expenseRepository.GetVehicleReferencesAsync(
            cancellationToken);
        var trips = await expenseRepository.GetTripReferencesAsync(cancellationToken);

        return new ExpenseIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            ExpenseTypes = BuildExpenseTypeOptions(),
            Vehicles = MapReferenceOptions(vehicles),
            Trips = MapTripOptions(trips),
            SearchTerm = searchTerm,
            ExpenseType = expenseType,
            VehicleId = query.VehicleId is > 0 ? query.VehicleId : null,
            TripId = query.TripId is > 0 ? query.TripId : null,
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

    public async Task<ExpenseFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var viewModel = new ExpenseFormViewModel();
        await PopulateOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<ExpenseFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var expense = await expenseRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (expense is null)
        {
            return null;
        }

        var viewModel = new ExpenseFormViewModel
        {
            Id = expense.Id,
            ExpenseType = expense.ExpenseType,
            TripId = expense.TripId,
            VehicleId = expense.VehicleId,
            VehicleDisplayName =
                $"{expense.Vehicle.VehicleCode} - {expense.Vehicle.LicensePlate}",
            Amount = expense.Amount,
            Notes = expense.Notes
        };
        await PopulateOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<ExpenseDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var expense = await expenseRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (expense is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            expense.CreatedBy,
            expense.UpdatedBy,
            cancellationToken);
        return MapDetails(expense, actors);
    }

    public async Task<bool> PopulateFormOptionsAsync(
        ExpenseFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default)
    {
        if (isEdit && await expenseRepository.GetByIdAsync(
                viewModel.Id,
                asTracking: false,
                cancellationToken) is null)
        {
            return false;
        }

        await PopulateOptionsAsync(viewModel, cancellationToken);
        return true;
    }

    public async Task<ExpenseOperationResult> CreateAsync(
        ExpenseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(viewModel, cancellationToken);
        if (errors.Count > 0)
        {
            return ExpenseOperationResult.Failure(errors);
        }

        var expense = new Expense
        {
            ExpenseType = viewModel.ExpenseType,
            TripId = viewModel.TripId,
            VehicleId = viewModel.VehicleId!.Value,
            Amount = RoundAmount(viewModel.Amount!.Value),
            Notes = NormalizeOptionalText(viewModel.Notes),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId
        };

        await using var transaction = await expenseRepository.BeginTransactionAsync(
            cancellationToken);
        await expenseRepository.AddAsync(expense, cancellationToken);
        await expenseRepository.SaveChangesAsync(cancellationToken);

        await AddAuditAsync(
            actorUserId,
            "CreateExpense",
            expense.Id.ToString(CultureInfo.InvariantCulture),
            $"Tạo chi phí {GetExpenseTypeDisplayName(expense.ExpenseType)} trị giá {expense.Amount:N0} đồng.",
            ipAddress,
            cancellationToken);
        await expenseRepository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return ExpenseOperationResult.Success();
    }

    public async Task<ExpenseOperationResult> UpdateAsync(
        ExpenseFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var expense = await expenseRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);
        if (expense is null)
        {
            return ExpenseOperationResult.NotFound();
        }

        var errors = await ValidateAsync(viewModel, cancellationToken);
        if (errors.Count > 0)
        {
            return ExpenseOperationResult.Failure(errors);
        }

        expense.ExpenseType = viewModel.ExpenseType;
        expense.TripId = viewModel.TripId;
        expense.VehicleId = viewModel.VehicleId!.Value;
        expense.Amount = RoundAmount(viewModel.Amount!.Value);
        expense.Notes = NormalizeOptionalText(viewModel.Notes);
        expense.UpdatedAt = DateTimeOffset.UtcNow;
        expense.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateExpense",
            expense.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật chi phí #{expense.Id}.",
            ipAddress,
            cancellationToken);
        await expenseRepository.SaveChangesAsync(cancellationToken);
        return ExpenseOperationResult.Success();
    }

    public async Task<ExpenseOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var expense = await expenseRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);
        if (expense is null)
        {
            return ExpenseOperationResult.NotFound();
        }

        expense.IsDeleted = true;
        expense.UpdatedAt = DateTimeOffset.UtcNow;
        expense.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "DeleteExpense",
            expense.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm chi phí #{expense.Id}.",
            ipAddress,
            cancellationToken);
        await expenseRepository.SaveChangesAsync(cancellationToken);
        return ExpenseOperationResult.Success();
    }

    private async Task<Dictionary<string, string>> ValidateAsync(
        ExpenseFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        if (!Enum.IsDefined(viewModel.ExpenseType))
        {
            errors[nameof(viewModel.ExpenseType)] = "Loại chi phí không hợp lệ.";
        }

        if (viewModel.VehicleId is null or <= 0)
        {
            errors[nameof(viewModel.VehicleId)] = "Vui lòng chọn phương tiện.";
        }
        else if (!await expenseRepository.VehicleExistsAsync(
                     viewModel.VehicleId.Value,
                     cancellationToken))
        {
            errors[nameof(viewModel.VehicleId)] =
                "Phương tiện không tồn tại hoặc đã bị xóa.";
        }

        if (viewModel.TripId.HasValue)
        {
            var trip = await expenseRepository.GetTripReferenceAsync(
                viewModel.TripId.Value,
                cancellationToken);
            if (trip is null)
            {
                errors[nameof(viewModel.TripId)] =
                    "Chuyến đi không tồn tại hoặc đã bị xóa.";
            }
            else if (viewModel.VehicleId != trip.VehicleId)
            {
                errors[nameof(viewModel.VehicleId)] =
                    "Phương tiện phải trùng với xe được phân công cho chuyến.";
            }
        }

        if (viewModel.Amount is null or <= 0 or > MaximumDatabaseAmount)
        {
            errors[nameof(viewModel.Amount)] = "Số tiền phải lớn hơn 0.";
        }
        else if (RoundAmount(viewModel.Amount.Value) <= 0)
        {
            errors[nameof(viewModel.Amount)] =
                "Số tiền phải lớn hơn 0 sau khi làm tròn.";
        }

        if (viewModel.Notes?.Trim().Length > 1000)
        {
            errors[nameof(viewModel.Notes)] =
                "Ghi chú không được vượt quá 1.000 ký tự.";
        }

        return errors;
    }

    private async Task PopulateOptionsAsync(
        ExpenseFormViewModel viewModel,
        CancellationToken cancellationToken)
    {
        var vehicles = await expenseRepository.GetVehicleReferencesAsync(
            cancellationToken);
        var trips = await expenseRepository.GetTripReferencesAsync(cancellationToken);
        viewModel.ExpenseTypes = BuildExpenseTypeOptions();
        viewModel.Vehicles = MapReferenceOptions(vehicles);
        viewModel.Trips = MapTripOptions(trips);

        if (viewModel.TripId.HasValue)
        {
            var trip = trips.FirstOrDefault(item => item.Id == viewModel.TripId.Value);
            if (trip is not null)
            {
                viewModel.VehicleDisplayName = trip.VehicleDisplayName;
            }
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
                EntityType = nameof(Expense),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

    private static ExpenseListItemViewModel MapListItem(Expense expense) => new()
    {
        Id = expense.Id,
        ExpenseType = expense.ExpenseType,
        ExpenseTypeDisplayName = GetExpenseTypeDisplayName(expense.ExpenseType),
        ExpenseTypeCssClass = GetExpenseTypeCssClass(expense.ExpenseType),
        TripCode = expense.Trip?.TripCode,
        VehicleDisplayName =
            $"{expense.Vehicle.VehicleCode} - {expense.Vehicle.LicensePlate}",
        Amount = expense.Amount,
        Notes = expense.Notes,
        CreatedAt = expense.CreatedAt
    };

    private static ExpenseDetailsViewModel MapDetails(
        Expense expense,
        AuditActorDisplayNames actors) => new()
    {
        Id = expense.Id,
        ExpenseType = expense.ExpenseType,
        ExpenseTypeDisplayName = GetExpenseTypeDisplayName(expense.ExpenseType),
        ExpenseTypeCssClass = GetExpenseTypeCssClass(expense.ExpenseType),
        TripCode = expense.Trip?.TripCode,
        VehicleDisplayName =
            $"{expense.Vehicle.VehicleCode} - {expense.Vehicle.LicensePlate}",
        Amount = expense.Amount,
        Notes = expense.Notes,
        CreatedAt = expense.CreatedAt,
        UpdatedAt = expense.UpdatedAt,
        CreatedBy = actors.CreatedBy,
        UpdatedBy = actors.UpdatedBy
    };

    private static IReadOnlyList<ExpenseTypeOptionViewModel> BuildExpenseTypeOptions() =>
        Enum.GetValues<ExpenseType>()
            .Select(type => new ExpenseTypeOptionViewModel
            {
                Value = type,
                DisplayName = GetExpenseTypeDisplayName(type)
            })
            .ToList();

    private static IReadOnlyList<ExpenseReferenceOptionViewModel> MapReferenceOptions(
        IEnumerable<ExpenseReference> references) =>
        references.Select(reference => new ExpenseReferenceOptionViewModel
        {
            Value = reference.Id,
            DisplayName = reference.DisplayName
        }).ToList();

    private static IReadOnlyList<ExpenseTripOptionViewModel> MapTripOptions(
        IEnumerable<ExpenseTripReference> trips) =>
        trips.Select(trip => new ExpenseTripOptionViewModel
        {
            Value = trip.Id,
            DisplayName = $"{trip.TripCode} · {trip.VehicleDisplayName}",
            VehicleId = trip.VehicleId,
            VehicleDisplayName = trip.VehicleDisplayName
        }).ToList();

    private static string GetExpenseTypeDisplayName(ExpenseType type) => type switch
    {
        ExpenseType.Fuel => "Nhiên liệu",
        ExpenseType.Maintenance => "Bảo trì",
        ExpenseType.Toll => "Cầu đường",
        ExpenseType.Other => "Khác",
        _ => "Không xác định"
    };

    private static string GetExpenseTypeCssClass(ExpenseType type) => type switch
    {
        ExpenseType.Fuel => "expense-type-info",
        ExpenseType.Maintenance => "expense-type-warning",
        ExpenseType.Toll => "expense-type-primary",
        ExpenseType.Other => "expense-type-secondary",
        _ => "expense-type-secondary"
    };

    private static decimal RoundAmount(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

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
