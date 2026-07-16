using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Trips;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Trips;

namespace TransportLogisticsManagement.Services.Trips;

public sealed class TripService(
    ITripRepository tripRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : ITripService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    private static readonly HashSet<string> AllowedSortColumns =
    [
        "tripCode",
        "order",
        "vehicle",
        "driver",
        "route",
        "status",
        "startedAt",
        "endedAt",
        "createdAt"
    ];

    public async Task<TripIndexViewModel> GetIndexAsync(
        TripIndexQueryViewModel query,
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

        var result = await tripRepository.GetPagedAsync(
            new TripQuery
            {
                SearchTerm = searchTerm,
                Status = status,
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

        return new TripIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            Statuses = BuildStatusOptions(),
            SearchTerm = searchTerm,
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

    public async Task<TripFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var viewModel = new TripFormViewModel();
        await PopulateFormOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task PopulateFormOptionsAsync(
        TripFormViewModel viewModel,
        CancellationToken cancellationToken = default)
    {
        var orders = await tripRepository.GetEligibleOrderReferencesAsync(
            GetVietnamToday(),
            cancellationToken);
        var routes = await tripRepository.GetRouteReferencesAsync(cancellationToken);

        viewModel.Orders = orders
            .Select(order => new TripOrderOptionViewModel
            {
                Value = order.Id,
                DisplayName = $"{order.OrderCode} - {order.CustomerName}",
                VehicleId = order.VehicleId,
                VehicleDisplayName = order.VehicleDisplayName,
                DriverId = order.DriverId,
                DriverDisplayName = order.DriverDisplayName
            })
            .ToList();
        viewModel.Routes = routes
            .Select(route => new TripRouteOptionViewModel
            {
                Value = route.Id,
                DisplayName = $"{route.Origin} → {route.Destination} · " +
                    $"{route.DistanceKilometers:N2} km"
            })
            .ToList();

        if (!viewModel.TransportOrderId.HasValue)
        {
            return;
        }

        var selectedOrder = orders.FirstOrDefault(
            order => order.Id == viewModel.TransportOrderId.Value);
        if (selectedOrder is not null)
        {
            viewModel.VehicleId = selectedOrder.VehicleId;
            viewModel.VehicleDisplayName = selectedOrder.VehicleDisplayName;
            viewModel.DriverId = selectedOrder.DriverId;
            viewModel.DriverDisplayName = selectedOrder.DriverDisplayName;
            return;
        }

        var assignment = await tripRepository.GetOrderAssignmentAsync(
            viewModel.TransportOrderId.Value,
            cancellationToken);
        if (assignment is not null)
        {
            viewModel.VehicleDisplayName = assignment.VehicleDisplayName;
            viewModel.DriverDisplayName = assignment.DriverDisplayName;
        }
    }

    public async Task<TripDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var trip = await tripRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (trip is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            trip.CreatedBy,
            trip.UpdatedBy,
            cancellationToken);
        return MapDetails(trip, actors);
    }

    public async Task<TripOperationResult> CreateAsync(
        TripFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = new Dictionary<string, string>();
        var tripCode = NormalizeTripCode(viewModel.TripCode);
        ValidateTripCode(tripCode, errors);

        if (errors.Count == 0 &&
            await tripRepository.TripCodeExistsAsync(tripCode, cancellationToken))
        {
            errors[nameof(viewModel.TripCode)] = "Mã chuyến đã tồn tại.";
        }

        TripOrderAssignment? assignment = null;
        if (!viewModel.TransportOrderId.HasValue ||
            viewModel.TransportOrderId.Value <= 0)
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Vui lòng chọn đơn vận chuyển.";
        }
        else
        {
            assignment = await tripRepository.GetOrderAssignmentAsync(
                viewModel.TransportOrderId.Value,
                cancellationToken);
            ValidateAssignment(viewModel, assignment, errors);
        }

        if (!viewModel.TransportRouteId.HasValue ||
            viewModel.TransportRouteId.Value <= 0)
        {
            errors[nameof(viewModel.TransportRouteId)] =
                "Vui lòng chọn tuyến đường.";
        }
        else if (!await tripRepository.RouteExistsAsync(
                     viewModel.TransportRouteId.Value,
                     cancellationToken))
        {
            errors[nameof(viewModel.TransportRouteId)] =
                "Tuyến đường không tồn tại hoặc đã ngừng sử dụng.";
        }

        if (errors.Count > 0 || assignment is null)
        {
            return TripOperationResult.Failure(errors);
        }

        var trip = new Trip
        {
            TripCode = tripCode,
            TransportOrderId = assignment.Id,
            VehicleId = assignment.VehicleId,
            DriverId = assignment.DriverId,
            TransportRouteId = viewModel.TransportRouteId!.Value,
            Status = TripStatus.NotStarted,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId
        };

        await using var transaction = await tripRepository.BeginTransactionAsync(
            cancellationToken);
        await tripRepository.AddAsync(trip, cancellationToken);

        try
        {
            await tripRepository.SaveChangesAsync(cancellationToken);
            await AddAuditAsync(
                actorUserId,
                "CreateTrip",
                trip.Id.ToString(CultureInfo.InvariantCulture),
                $"Tạo chuyến '{trip.TripCode}' cho đơn '{assignment.OrderCode}'.",
                ipAddress,
                cancellationToken);
            await tripRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return TripOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return TripOperationResult.Failure(
                string.Empty,
                "Mã chuyến, đơn vận chuyển, phương tiện hoặc tài xế đã được sử dụng bởi chuyến khác.");
        }
    }

    public async Task<TripOperationResult> UpdateStatusAsync(
        int id,
        TripStatus requestedStatus,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var trip = await tripRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);
        if (trip is null)
        {
            return TripOperationResult.NotFound();
        }

        var transitionError = GetTransitionError(trip.Status, requestedStatus);
        if (transitionError is not null)
        {
            return TripOperationResult.Failure(string.Empty, transitionError);
        }

        if (requestedStatus == TripStatus.InProgress)
        {
            var startError = await GetStartErrorAsync(trip, cancellationToken);
            if (startError is not null)
            {
                return TripOperationResult.Failure(string.Empty, startError);
            }
        }
        else if (requestedStatus == TripStatus.Completed &&
                 trip.TransportOrder.Status == TransportOrderStatus.Cancelled)
        {
            return TripOperationResult.Failure(
                string.Empty,
                "Đơn vận chuyển đã bị hủy. Vui lòng hủy chuyến để giải phóng nguồn lực.");
        }

        var previousStatus = trip.Status;
        var now = DateTimeOffset.UtcNow;
        ApplyStatusChange(trip, requestedStatus, now, actorUserId);

        await using var transaction = await tripRepository.BeginTransactionAsync(
            cancellationToken);
        await AddAuditAsync(
            actorUserId,
            "UpdateTripStatus",
            trip.Id.ToString(CultureInfo.InvariantCulture),
            $"Chuyển trạng thái chuyến '{trip.TripCode}' từ " +
            $"'{GetStatusDisplayName(previousStatus)}' sang " +
            $"'{GetStatusDisplayName(requestedStatus)}'.",
            ipAddress,
            cancellationToken);

        try
        {
            await tripRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return TripOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return TripOperationResult.Failure(
                string.Empty,
                "Phương tiện hoặc tài xế vừa được phân công cho chuyến khác.");
        }
    }

    private async Task<string?> GetStartErrorAsync(
        Trip trip,
        CancellationToken cancellationToken)
    {
        if (trip.TransportOrder.VehicleId != trip.VehicleId ||
            trip.TransportOrder.DriverId != trip.DriverId)
        {
            return "Phân công phương tiện hoặc tài xế của đơn đã thay đổi. Vui lòng tạo chuyến mới.";
        }

        if (trip.TransportOrder.Status is TransportOrderStatus.Delivered or
            TransportOrderStatus.Cancelled)
        {
            return "Không thể bắt đầu chuyến cho đơn đã giao hoặc đã hủy.";
        }

        if (trip.Vehicle.Status != VehicleStatus.Available)
        {
            return "Phương tiện hiện không sẵn sàng để bắt đầu chuyến.";
        }

        if (trip.Vehicle.RegistrationExpiryDate < GetVietnamToday())
        {
            return "Phương tiện đã hết hạn đăng kiểm.";
        }

        if (trip.Driver.Status != DriverStatus.Available)
        {
            return "Tài xế hiện không sẵn sàng để bắt đầu chuyến.";
        }

        if (trip.Driver.LicenseExpiryDate < GetVietnamToday())
        {
            return "Giấy phép lái xe của tài xế đã hết hạn.";
        }

        if (await tripRepository.HasVehicleConflictAsync(
                trip.VehicleId,
                trip.Id,
                cancellationToken))
        {
            return "Phương tiện đang được sử dụng ở chuyến khác.";
        }

        if (await tripRepository.HasDriverConflictAsync(
                trip.DriverId,
                trip.Id,
                cancellationToken))
        {
            return "Tài xế đang được phân công ở chuyến khác.";
        }

        return null;
    }

    private static void ApplyStatusChange(
        Trip trip,
        TripStatus requestedStatus,
        DateTimeOffset now,
        string actorUserId)
    {
        trip.Status = requestedStatus;
        trip.UpdatedAt = now;
        trip.UpdatedBy = actorUserId;

        if (requestedStatus == TripStatus.InProgress)
        {
            trip.StartedAt = now;
            SetVehicleStatus(trip.Vehicle, VehicleStatus.InTransit, now, actorUserId);
            SetDriverStatus(trip.Driver, DriverStatus.InTransit, now, actorUserId);
            SetOrderStatus(
                trip.TransportOrder,
                TransportOrderStatus.InTransit,
                now,
                actorUserId);
            return;
        }

        if (requestedStatus == TripStatus.Completed)
        {
            trip.EndedAt = now;
            ReleaseResources(trip, now, actorUserId);
            SetOrderStatus(
                trip.TransportOrder,
                TransportOrderStatus.Delivered,
                now,
                actorUserId);
            return;
        }

        if (requestedStatus == TripStatus.Cancelled &&
            trip.StartedAt.HasValue)
        {
            trip.EndedAt = now;
            ReleaseResources(trip, now, actorUserId);
        }
    }

    private static void ReleaseResources(
        Trip trip,
        DateTimeOffset now,
        string actorUserId)
    {
        if (trip.Vehicle.Status == VehicleStatus.InTransit)
        {
            SetVehicleStatus(trip.Vehicle, VehicleStatus.Available, now, actorUserId);
        }

        if (trip.Driver.Status == DriverStatus.InTransit)
        {
            SetDriverStatus(trip.Driver, DriverStatus.Available, now, actorUserId);
        }
    }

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

    private static void SetDriverStatus(
        Driver driver,
        DriverStatus status,
        DateTimeOffset now,
        string actorUserId)
    {
        driver.Status = status;
        driver.UpdatedAt = now;
        driver.UpdatedBy = actorUserId;
    }

    private static void SetOrderStatus(
        TransportOrder order,
        TransportOrderStatus status,
        DateTimeOffset now,
        string actorUserId)
    {
        order.Status = status;
        order.UpdatedAt = now;
        order.UpdatedBy = actorUserId;
    }

    private static string? GetTransitionError(
        TripStatus currentStatus,
        TripStatus requestedStatus)
    {
        if (!Enum.IsDefined(requestedStatus))
        {
            return "Trạng thái chuyến không hợp lệ.";
        }

        var isAllowed = (currentStatus, requestedStatus) switch
        {
            (TripStatus.NotStarted, TripStatus.InProgress) => true,
            (TripStatus.NotStarted, TripStatus.Cancelled) => true,
            (TripStatus.InProgress, TripStatus.Completed) => true,
            (TripStatus.InProgress, TripStatus.Cancelled) => true,
            _ => false
        };

        return isAllowed
            ? null
            : "Không thể chuyển chuyến sang trạng thái đã chọn.";
    }

    private static void ValidateAssignment(
        TripFormViewModel viewModel,
        TripOrderAssignment? assignment,
        IDictionary<string, string> errors)
    {
        if (assignment is null)
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Đơn vận chuyển không tồn tại hoặc đã bị xóa.";
            return;
        }

        if (assignment.OrderStatus is not (
                TransportOrderStatus.Confirmed or
                TransportOrderStatus.AwaitingPickup or
                TransportOrderStatus.PickingUp or
                TransportOrderStatus.InTransit))
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Đơn vận chuyển chưa sẵn sàng để tạo chuyến.";
        }
        else if (assignment.HasOrderTripConflict)
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Đơn vận chuyển đã có chuyến chưa bị hủy.";
        }

        if (viewModel.VehicleId.HasValue &&
            viewModel.VehicleId.Value != assignment.VehicleId)
        {
            errors[nameof(viewModel.VehicleId)] =
                "Phương tiện không khớp với phân công của đơn vận chuyển.";
        }
        else if (assignment.VehicleStatus != VehicleStatus.Available)
        {
            errors[nameof(viewModel.VehicleId)] =
                "Phương tiện của đơn hiện không sẵn sàng.";
        }
        else if (assignment.RegistrationExpiryDate < GetVietnamToday())
        {
            errors[nameof(viewModel.VehicleId)] =
                "Phương tiện của đơn đã hết hạn đăng kiểm.";
        }
        else if (assignment.HasVehicleConflict)
        {
            errors[nameof(viewModel.VehicleId)] =
                "Phương tiện đang được sử dụng ở chuyến khác.";
        }

        if (viewModel.DriverId.HasValue &&
            viewModel.DriverId.Value != assignment.DriverId)
        {
            errors[nameof(viewModel.DriverId)] =
                "Tài xế không khớp với phân công của đơn vận chuyển.";
        }
        else if (assignment.DriverStatus != DriverStatus.Available)
        {
            errors[nameof(viewModel.DriverId)] =
                "Tài xế của đơn hiện không sẵn sàng.";
        }
        else if (assignment.LicenseExpiryDate < GetVietnamToday())
        {
            errors[nameof(viewModel.DriverId)] =
                "Giấy phép lái xe của tài xế đã hết hạn.";
        }
        else if (assignment.HasDriverConflict)
        {
            errors[nameof(viewModel.DriverId)] =
                "Tài xế đang được phân công ở chuyến khác.";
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
                EntityType = nameof(Trip),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

    private static TripListItemViewModel MapListItem(Trip trip) => new()
    {
        Id = trip.Id,
        TripCode = trip.TripCode,
        OrderCode = trip.TransportOrder.OrderCode,
        CustomerName = trip.TransportOrder.Customer.Name,
        VehicleDisplayName = $"{trip.Vehicle.VehicleCode} - {trip.Vehicle.LicensePlate}",
        DriverDisplayName = $"{trip.Driver.DriverCode} - {trip.Driver.FullName}",
        RouteDisplayName = $"{trip.TransportRoute.Origin} → {trip.TransportRoute.Destination}",
        Status = trip.Status,
        StatusDisplayName = GetStatusDisplayName(trip.Status),
        StatusCssClass = GetStatusCssClass(trip.Status),
        CreatedAt = trip.CreatedAt,
        StartedAt = trip.StartedAt,
        EndedAt = trip.EndedAt,
        CanStart = trip.Status == TripStatus.NotStarted,
        CanComplete = trip.Status == TripStatus.InProgress,
        CanCancel = trip.Status is TripStatus.NotStarted or TripStatus.InProgress
    };

    private static TripDetailsViewModel MapDetails(
        Trip trip,
        AuditActorDisplayNames actors) => new()
    {
        Id = trip.Id,
        TripCode = trip.TripCode,
        OrderCode = trip.TransportOrder.OrderCode,
        CustomerName = trip.TransportOrder.Customer.Name,
        PickupLocation = trip.TransportOrder.PickupLocation,
        DeliveryLocation = trip.TransportOrder.DeliveryLocation,
        VehicleDisplayName = $"{trip.Vehicle.VehicleCode} - {trip.Vehicle.LicensePlate}",
        DriverDisplayName = $"{trip.Driver.DriverCode} - {trip.Driver.FullName}",
        RouteDisplayName = $"{trip.TransportRoute.Origin} → {trip.TransportRoute.Destination}",
        RouteDistanceKilometers = trip.TransportRoute.DistanceKilometers,
        EstimatedDurationMinutes = trip.TransportRoute.EstimatedDurationMinutes,
        Status = trip.Status,
        StatusDisplayName = GetStatusDisplayName(trip.Status),
        StatusCssClass = GetStatusCssClass(trip.Status),
        CreatedAt = trip.CreatedAt,
        StartedAt = trip.StartedAt,
        EndedAt = trip.EndedAt,
        UpdatedAt = trip.UpdatedAt,
        CreatedBy = actors.CreatedBy,
        UpdatedBy = actors.UpdatedBy,
        CanStart = trip.Status == TripStatus.NotStarted,
        CanComplete = trip.Status == TripStatus.InProgress,
        CanCancel = trip.Status is TripStatus.NotStarted or TripStatus.InProgress,
        Timeline = BuildTimeline(trip.Status)
    };

    private static IReadOnlyList<TripTimelineItemViewModel> BuildTimeline(
        TripStatus status)
    {
        var currentIndex = status switch
        {
            TripStatus.NotStarted => 0,
            TripStatus.InProgress => 1,
            TripStatus.Completed => 2,
            _ => -1
        };

        var definitions = new[]
        {
            ("Chưa bắt đầu", "bi-calendar-check"),
            ("Đang chạy", "bi-truck"),
            ("Hoàn thành", "bi-check-circle")
        };

        return definitions
            .Select((definition, index) => new TripTimelineItemViewModel
            {
                DisplayName = definition.Item1,
                IconCssClass = definition.Item2,
                IsCompleted = currentIndex >= 0 && index < currentIndex,
                IsCurrent = index == currentIndex
            })
            .ToList();
    }

    private static IReadOnlyList<TripStatusOptionViewModel> BuildStatusOptions() =>
        Enum.GetValues<TripStatus>()
            .Select(status => new TripStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();

    private static string GetStatusDisplayName(TripStatus status) => status switch
    {
        TripStatus.NotStarted => "Chưa bắt đầu",
        TripStatus.InProgress => "Đang chạy",
        TripStatus.Completed => "Hoàn thành",
        TripStatus.Cancelled => "Đã hủy",
        _ => "Không xác định"
    };

    private static string GetStatusCssClass(TripStatus status) => status switch
    {
        TripStatus.NotStarted => "trip-status-warning",
        TripStatus.InProgress => "trip-status-info",
        TripStatus.Completed => "trip-status-success",
        TripStatus.Cancelled => "trip-status-danger",
        _ => "trip-status-secondary"
    };

    private static void ValidateTripCode(
        string tripCode,
        IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(tripCode))
        {
            errors[nameof(TripFormViewModel.TripCode)] =
                "Vui lòng nhập mã chuyến.";
        }
        else if (tripCode.Length > 30)
        {
            errors[nameof(TripFormViewModel.TripCode)] =
                "Mã chuyến không được vượt quá 30 ký tự.";
        }
    }

    private static DateTime GetVietnamToday() =>
        DateTimeOffset.UtcNow.ToOffset(VietnamOffset).Date;

    private static DateTimeOffset ToUtcStartOfDay(DateTime date) =>
        new DateTimeOffset(date.Date, VietnamOffset).ToUniversalTime();

    private static string NormalizeTripCode(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();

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
}
