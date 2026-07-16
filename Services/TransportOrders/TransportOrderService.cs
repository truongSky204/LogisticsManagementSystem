using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.TransportOrders;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.TransportOrders;

namespace TransportLogisticsManagement.Services.TransportOrders;

public sealed partial class TransportOrderService(
    ITransportOrderRepository orderRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : ITransportOrderService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    private static readonly HashSet<string> AllowedSortColumns =
    [
        "orderCode",
        "customer",
        "pickupLocation",
        "deliveryLocation",
        "vehicle",
        "driver",
        "status",
        "paymentStatus",
        "createdAt",
        "expectedDeliveryDate"
    ];

    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    public async Task<TransportOrderIndexViewModel> GetIndexAsync(
        TransportOrderIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var status = query.Status.HasValue && Enum.IsDefined(query.Status.Value)
            ? query.Status
            : null;
        var paymentStatus = query.PaymentStatus.HasValue &&
                            Enum.IsDefined(query.PaymentStatus.Value)
            ? query.PaymentStatus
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

        var result = await orderRepository.GetPagedAsync(
            new TransportOrderQuery
            {
                SearchTerm = searchTerm,
                Status = status,
                PaymentStatus = paymentStatus,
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

        return new TransportOrderIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            Statuses = BuildStatusOptions(),
            PaymentStatuses = BuildPaymentStatusOptions(),
            SearchTerm = searchTerm,
            Status = status,
            PaymentStatus = paymentStatus,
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

    public async Task<TransportOrderFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var viewModel = new TransportOrderFormViewModel
        {
            ExpectedDeliveryDate = GetVietnamToday().AddDays(1),
            Status = TransportOrderStatus.PendingConfirmation,
            PaymentStatus = PaymentStatus.Unpaid
        };

        await PopulateOptionsAsync(
            viewModel,
            null,
            null,
            null,
            TransportOrderStatus.PendingConfirmation,
            PaymentStatus.Unpaid,
            isEdit: false,
            cancellationToken);
        return viewModel;
    }

    public async Task<TransportOrderFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (order is null)
        {
            return null;
        }

        var viewModel = new TransportOrderFormViewModel
        {
            Id = order.Id,
            OrderCode = order.OrderCode,
            CustomerId = order.CustomerId,
            PickupLocation = order.PickupLocation,
            DeliveryLocation = order.DeliveryLocation,
            VehicleId = order.VehicleId,
            DriverId = order.DriverId,
            ExpectedDeliveryDate = order.ExpectedDeliveryDate,
            Status = order.Status,
            PaymentStatus = order.PaymentStatus,
            IsEdit = true
        };

        await PopulateOptionsAsync(
            viewModel,
            order.CustomerId,
            order.VehicleId,
            order.DriverId,
            order.Status,
            order.PaymentStatus,
            isEdit: true,
            cancellationToken);
        return viewModel;
    }

    public async Task<TransportOrderDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (order is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            order.CreatedBy,
            order.UpdatedBy,
            cancellationToken);
        return MapDetails(order, actors);
    }

    public async Task<bool> PopulateFormOptionsAsync(
        TransportOrderFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default)
    {
        TransportOrder? order = null;
        if (isEdit)
        {
            order = await orderRepository.GetByIdAsync(
                viewModel.Id,
                asTracking: false,
                cancellationToken);
            if (order is null)
            {
                return false;
            }
        }

        await PopulateOptionsAsync(
            viewModel,
            order?.CustomerId,
            order?.VehicleId,
            order?.DriverId,
            order?.Status ?? TransportOrderStatus.PendingConfirmation,
            order?.PaymentStatus ?? PaymentStatus.Unpaid,
            isEdit,
            cancellationToken);
        return true;
    }

    public async Task<TransportOrderOperationResult> CreateAsync(
        TransportOrderFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(
            viewModel,
            null,
            null,
            null,
            null,
            cancellationToken);

        if (viewModel.Status != TransportOrderStatus.PendingConfirmation)
        {
            errors[nameof(viewModel.Status)] =
                "Đơn mới phải ở trạng thái Chờ xác nhận.";
        }

        if (viewModel.PaymentStatus != PaymentStatus.Unpaid)
        {
            errors[nameof(viewModel.PaymentStatus)] =
                "Đơn mới phải ở trạng thái Chưa thanh toán.";
        }

        if (viewModel.ExpectedDeliveryDate.HasValue &&
            viewModel.ExpectedDeliveryDate.Value.Date < GetVietnamToday())
        {
            errors[nameof(viewModel.ExpectedDeliveryDate)] =
                "Ngày giao dự kiến không được nhỏ hơn ngày hiện tại.";
        }

        if (errors.Count > 0)
        {
            return TransportOrderOperationResult.Failure(errors);
        }

        var order = new TransportOrder
        {
            OrderCode = NormalizeOrderCode(viewModel.OrderCode),
            CustomerId = viewModel.CustomerId!.Value,
            PickupLocation = NormalizeRequiredText(viewModel.PickupLocation),
            DeliveryLocation = NormalizeRequiredText(viewModel.DeliveryLocation),
            VehicleId = viewModel.VehicleId!.Value,
            DriverId = viewModel.DriverId!.Value,
            ExpectedDeliveryDate = viewModel.ExpectedDeliveryDate!.Value.Date,
            Status = TransportOrderStatus.PendingConfirmation,
            PaymentStatus = PaymentStatus.Unpaid,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId
        };

        await using var transaction = await orderRepository.BeginTransactionAsync(
            cancellationToken);
        await orderRepository.AddAsync(order, cancellationToken);

        try
        {
            await orderRepository.SaveChangesAsync(cancellationToken);

            await AddAuditAsync(
                actorUserId,
                "CreateTransportOrder",
                order.Id.ToString(CultureInfo.InvariantCulture),
                $"Tạo đơn vận chuyển '{order.OrderCode}'.",
                ipAddress,
                cancellationToken);
            await orderRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return TransportOrderOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return TransportOrderOperationResult.Failure(
                nameof(viewModel.OrderCode),
                "Mã đơn đã tồn tại.");
        }
    }

    public async Task<TransportOrderOperationResult> UpdateAsync(
        TransportOrderFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);

        if (order is null)
        {
            return TransportOrderOperationResult.NotFound();
        }

        var errors = await ValidateAsync(
            viewModel,
            order.Id,
            order.CustomerId,
            order.VehicleId,
            order.DriverId,
            cancellationToken);

        ValidateStatusTransition(order.Status, viewModel.Status, errors);
        ValidatePaymentTransition(
            order.PaymentStatus,
            viewModel.PaymentStatus,
            errors);

        var createdDate = order.CreatedAt
            .ToOffset(VietnamOffset)
            .Date;
        if (viewModel.ExpectedDeliveryDate.HasValue &&
            viewModel.ExpectedDeliveryDate.Value.Date < createdDate)
        {
            errors[nameof(viewModel.ExpectedDeliveryDate)] =
                "Ngày giao dự kiến không được nhỏ hơn ngày tạo đơn.";
        }

        if (errors.Count > 0)
        {
            return TransportOrderOperationResult.Failure(errors);
        }

        order.OrderCode = NormalizeOrderCode(viewModel.OrderCode);
        order.CustomerId = viewModel.CustomerId!.Value;
        order.PickupLocation = NormalizeRequiredText(viewModel.PickupLocation);
        order.DeliveryLocation = NormalizeRequiredText(viewModel.DeliveryLocation);
        order.VehicleId = viewModel.VehicleId!.Value;
        order.DriverId = viewModel.DriverId!.Value;
        order.ExpectedDeliveryDate = viewModel.ExpectedDeliveryDate!.Value.Date;
        order.Status = viewModel.Status;
        order.PaymentStatus = viewModel.PaymentStatus;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        order.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateTransportOrder",
            order.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật đơn vận chuyển '{order.OrderCode}'.",
            ipAddress,
            cancellationToken);

        try
        {
            await orderRepository.SaveChangesAsync(cancellationToken);
            return TransportOrderOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return TransportOrderOperationResult.Failure(
                nameof(viewModel.OrderCode),
                "Mã đơn đã tồn tại.");
        }
    }

    public async Task<TransportOrderOperationResult> CancelAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var order = await orderRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);

        if (order is null)
        {
            return TransportOrderOperationResult.NotFound();
        }

        if (!CanCancel(order.Status))
        {
            return TransportOrderOperationResult.Failure(
                string.Empty,
                order.Status == TransportOrderStatus.Delivered
                    ? "Không thể hủy đơn đã giao."
                    : "Đơn vận chuyển đã được hủy trước đó.");
        }

        order.Status = TransportOrderStatus.Cancelled;
        order.UpdatedAt = DateTimeOffset.UtcNow;
        order.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "CancelTransportOrder",
            order.Id.ToString(CultureInfo.InvariantCulture),
            $"Hủy đơn vận chuyển '{order.OrderCode}'.",
            ipAddress,
            cancellationToken);
        await orderRepository.SaveChangesAsync(cancellationToken);
        return TransportOrderOperationResult.Success();
    }

    private async Task<Dictionary<string, string>> ValidateAsync(
        TransportOrderFormViewModel viewModel,
        int? excludedOrderId,
        int? retainedCustomerId,
        int? retainedVehicleId,
        int? retainedDriverId,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        var orderCode = NormalizeOrderCode(viewModel.OrderCode);

        if (string.IsNullOrWhiteSpace(orderCode))
        {
            errors[nameof(viewModel.OrderCode)] = "Vui lòng nhập mã đơn.";
        }
        else if (orderCode.Length > 30)
        {
            errors[nameof(viewModel.OrderCode)] =
                "Mã đơn không được vượt quá 30 ký tự.";
        }
        else if (await orderRepository.OrderCodeExistsAsync(
                     orderCode,
                     excludedOrderId,
                     cancellationToken))
        {
            errors[nameof(viewModel.OrderCode)] = "Mã đơn đã tồn tại.";
        }

        ValidateRequiredText(
            viewModel.PickupLocation,
            500,
            nameof(viewModel.PickupLocation),
            "Điểm lấy hàng",
            errors);
        ValidateRequiredText(
            viewModel.DeliveryLocation,
            500,
            nameof(viewModel.DeliveryLocation),
            "Điểm giao hàng",
            errors);

        var pickupLocation = NormalizeRequiredText(viewModel.PickupLocation);
        var deliveryLocation = NormalizeRequiredText(viewModel.DeliveryLocation);
        if (pickupLocation.Length > 0 &&
            deliveryLocation.Length > 0 &&
            string.Equals(
                pickupLocation,
                deliveryLocation,
                StringComparison.OrdinalIgnoreCase))
        {
            errors[nameof(viewModel.DeliveryLocation)] =
                "Điểm giao hàng phải khác điểm lấy hàng.";
        }

        if (!viewModel.ExpectedDeliveryDate.HasValue)
        {
            errors[nameof(viewModel.ExpectedDeliveryDate)] =
                "Vui lòng chọn ngày giao dự kiến.";
        }

        if (!Enum.IsDefined(viewModel.Status))
        {
            errors[nameof(viewModel.Status)] = "Trạng thái đơn không hợp lệ.";
        }

        if (!Enum.IsDefined(viewModel.PaymentStatus))
        {
            errors[nameof(viewModel.PaymentStatus)] =
                "Trạng thái thanh toán không hợp lệ.";
        }

        var today = GetVietnamToday();
        if (!viewModel.CustomerId.HasValue || viewModel.CustomerId.Value <= 0)
        {
            errors[nameof(viewModel.CustomerId)] = "Vui lòng chọn khách hàng.";
        }
        else if (!await orderRepository.CustomerCanBeAssignedAsync(
                     viewModel.CustomerId.Value,
                     retainedCustomerId,
                     cancellationToken))
        {
            errors[nameof(viewModel.CustomerId)] =
                "Khách hàng không tồn tại hoặc đã ngừng hoạt động.";
        }

        if (!viewModel.VehicleId.HasValue || viewModel.VehicleId.Value <= 0)
        {
            errors[nameof(viewModel.VehicleId)] = "Vui lòng chọn phương tiện.";
        }
        else if (!await orderRepository.VehicleCanBeAssignedAsync(
                     viewModel.VehicleId.Value,
                     retainedVehicleId,
                     today,
                     cancellationToken))
        {
            errors[nameof(viewModel.VehicleId)] =
                "Phương tiện không tồn tại, không sẵn sàng hoặc đã hết đăng kiểm.";
        }

        if (!viewModel.DriverId.HasValue || viewModel.DriverId.Value <= 0)
        {
            errors[nameof(viewModel.DriverId)] = "Vui lòng chọn tài xế.";
        }
        else if (!await orderRepository.DriverCanBeAssignedAsync(
                     viewModel.DriverId.Value,
                     retainedDriverId,
                     today,
                     cancellationToken))
        {
            errors[nameof(viewModel.DriverId)] =
                "Tài xế không tồn tại, không sẵn sàng hoặc đã hết hạn GPLX.";
        }

        return errors;
    }

    private async Task PopulateOptionsAsync(
        TransportOrderFormViewModel viewModel,
        int? retainedCustomerId,
        int? retainedVehicleId,
        int? retainedDriverId,
        TransportOrderStatus currentStatus,
        PaymentStatus currentPaymentStatus,
        bool isEdit,
        CancellationToken cancellationToken)
    {
        var today = GetVietnamToday();
        var customers = await orderRepository.GetCustomerReferencesAsync(
            retainedCustomerId,
            cancellationToken);
        var vehicles = await orderRepository.GetVehicleReferencesAsync(
            retainedVehicleId,
            today,
            cancellationToken);
        var drivers = await orderRepository.GetDriverReferencesAsync(
            retainedDriverId,
            today,
            cancellationToken);

        viewModel.IsEdit = isEdit;
        viewModel.Customers = customers
            .Select(customer => new TransportOrderReferenceOptionViewModel
            {
                Value = customer.Id,
                DisplayName = BuildReferenceDisplayName(
                    $"{customer.CustomerCode} - {customer.Name}",
                    customer.IsCurrentlyEligible),
                IsCurrentlyEligible = customer.IsCurrentlyEligible
            })
            .ToList();
        viewModel.Vehicles = vehicles
            .Select(vehicle => new TransportOrderReferenceOptionViewModel
            {
                Value = vehicle.Id,
                DisplayName = BuildReferenceDisplayName(
                    $"{vehicle.VehicleCode} - {vehicle.LicensePlate}",
                    vehicle.IsCurrentlyEligible),
                IsCurrentlyEligible = vehicle.IsCurrentlyEligible
            })
            .ToList();
        viewModel.Drivers = drivers
            .Select(driver => new TransportOrderReferenceOptionViewModel
            {
                Value = driver.Id,
                DisplayName = BuildReferenceDisplayName(
                    $"{driver.DriverCode} - {driver.FullName}",
                    driver.IsCurrentlyEligible),
                IsCurrentlyEligible = driver.IsCurrentlyEligible
            })
            .ToList();
        viewModel.Statuses = BuildStatusOptions(currentStatus, isEdit);
        viewModel.PaymentStatuses = BuildPaymentStatusOptions(
            currentPaymentStatus,
            isEdit);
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
                EntityType = nameof(TransportOrder),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);
    }

    private static TransportOrderListItemViewModel MapListItem(
        TransportOrder order) => new()
        {
            Id = order.Id,
            OrderCode = order.OrderCode,
            CustomerName = order.Customer.Name,
            PickupLocation = order.PickupLocation,
            DeliveryLocation = order.DeliveryLocation,
            VehicleDisplayName = $"{order.Vehicle.VehicleCode} - {order.Vehicle.LicensePlate}",
            DriverDisplayName = $"{order.Driver.DriverCode} - {order.Driver.FullName}",
            CreatedAt = order.CreatedAt,
            ExpectedDeliveryDate = order.ExpectedDeliveryDate,
            Status = order.Status,
            StatusDisplayName = GetStatusDisplayName(order.Status),
            StatusCssClass = GetStatusCssClass(order.Status),
            PaymentStatus = order.PaymentStatus,
            PaymentStatusDisplayName = GetPaymentStatusDisplayName(order.PaymentStatus),
            PaymentStatusCssClass = GetPaymentStatusCssClass(order.PaymentStatus),
            CanCancel = CanCancel(order.Status)
        };

    private static TransportOrderDetailsViewModel MapDetails(
        TransportOrder order,
        AuditActorDisplayNames actors) => new()
        {
            Id = order.Id,
            OrderCode = order.OrderCode,
            CustomerCode = order.Customer.CustomerCode,
            CustomerName = order.Customer.Name,
            PickupLocation = order.PickupLocation,
            DeliveryLocation = order.DeliveryLocation,
            VehicleDisplayName = $"{order.Vehicle.VehicleCode} - {order.Vehicle.LicensePlate}",
            DriverDisplayName = $"{order.Driver.DriverCode} - {order.Driver.FullName}",
            ExpectedDeliveryDate = order.ExpectedDeliveryDate,
            Status = order.Status,
            StatusDisplayName = GetStatusDisplayName(order.Status),
            StatusCssClass = GetStatusCssClass(order.Status),
            PaymentStatus = order.PaymentStatus,
            PaymentStatusDisplayName = GetPaymentStatusDisplayName(order.PaymentStatus),
            PaymentStatusCssClass = GetPaymentStatusCssClass(order.PaymentStatus),
            Timeline = BuildTimeline(order.Status),
            CanCancel = CanCancel(order.Status),
            CreatedAt = order.CreatedAt,
            UpdatedAt = order.UpdatedAt,
            CreatedBy = actors.CreatedBy,
            UpdatedBy = actors.UpdatedBy
        };

    private static IReadOnlyList<TransportOrderStatusOptionViewModel> BuildStatusOptions() =>
        Enum.GetValues<TransportOrderStatus>()
            .Select(status => new TransportOrderStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();

    private static IReadOnlyList<TransportOrderStatusOptionViewModel> BuildStatusOptions(
        TransportOrderStatus currentStatus,
        bool isEdit)
    {
        if (!isEdit)
        {
            return
            [
                new TransportOrderStatusOptionViewModel
                {
                    Value = TransportOrderStatus.PendingConfirmation,
                    DisplayName = GetStatusDisplayName(
                        TransportOrderStatus.PendingConfirmation)
                }
            ];
        }

        if (currentStatus == TransportOrderStatus.Cancelled)
        {
            return
            [
                new TransportOrderStatusOptionViewModel
                {
                    Value = currentStatus,
                    DisplayName = GetStatusDisplayName(currentStatus)
                }
            ];
        }

        return Enum.GetValues<TransportOrderStatus>()
            .Where(status =>
                status != TransportOrderStatus.Cancelled &&
                status >= currentStatus)
            .Select(status => new TransportOrderStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();
    }

    private static IReadOnlyList<PaymentStatusOptionViewModel> BuildPaymentStatusOptions() =>
        Enum.GetValues<PaymentStatus>()
            .Select(status => new PaymentStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetPaymentStatusDisplayName(status)
            })
            .ToList();

    private static IReadOnlyList<PaymentStatusOptionViewModel> BuildPaymentStatusOptions(
        PaymentStatus currentStatus,
        bool isEdit)
    {
        IEnumerable<PaymentStatus> statuses = isEdit
            ? Enum.GetValues<PaymentStatus>().Where(status => status >= currentStatus)
            : [PaymentStatus.Unpaid];

        return statuses
            .Select(status => new PaymentStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetPaymentStatusDisplayName(status)
            })
            .ToList();
    }

    private static IReadOnlyList<TransportOrderTimelineItemViewModel> BuildTimeline(
        TransportOrderStatus status)
    {
        var currentIndex = status switch
        {
            TransportOrderStatus.PendingConfirmation => 0,
            TransportOrderStatus.Confirmed or TransportOrderStatus.AwaitingPickup => 1,
            TransportOrderStatus.PickingUp => 2,
            TransportOrderStatus.InTransit => 3,
            TransportOrderStatus.Delivered => 4,
            _ => -1
        };

        var definitions = new[]
        {
            ("Chờ xác nhận", "bi-hourglass-split"),
            ("Đã xác nhận", "bi-check-circle"),
            ("Đang lấy hàng", "bi-box-arrow-in-down"),
            ("Đang vận chuyển", "bi-truck"),
            ("Đã giao", "bi-house-check")
        };

        return definitions
            .Select((definition, index) => new TransportOrderTimelineItemViewModel
            {
                DisplayName = definition.Item1,
                IconCssClass = definition.Item2,
                IsCompleted = currentIndex >= 0 && index < currentIndex,
                IsCurrent = index == currentIndex
            })
            .ToList();
    }

    private static void ValidateStatusTransition(
        TransportOrderStatus currentStatus,
        TransportOrderStatus requestedStatus,
        IDictionary<string, string> errors)
    {
        if (!Enum.IsDefined(requestedStatus))
        {
            return;
        }

        if (requestedStatus == TransportOrderStatus.Cancelled &&
            currentStatus != TransportOrderStatus.Cancelled)
        {
            errors[nameof(TransportOrderFormViewModel.Status)] =
                "Vui lòng sử dụng chức năng Hủy đơn.";
        }
        else if (currentStatus == TransportOrderStatus.Cancelled &&
                 requestedStatus != TransportOrderStatus.Cancelled)
        {
            errors[nameof(TransportOrderFormViewModel.Status)] =
                "Không thể khôi phục đơn đã hủy.";
        }
        else if (currentStatus != TransportOrderStatus.Cancelled &&
                 requestedStatus < currentStatus)
        {
            errors[nameof(TransportOrderFormViewModel.Status)] =
                "Không được chuyển trạng thái đơn ngược về bước trước.";
        }
    }

    private static void ValidatePaymentTransition(
        PaymentStatus currentStatus,
        PaymentStatus requestedStatus,
        IDictionary<string, string> errors)
    {
        if (Enum.IsDefined(requestedStatus) && requestedStatus < currentStatus)
        {
            errors[nameof(TransportOrderFormViewModel.PaymentStatus)] =
                "Không được chuyển trạng thái thanh toán ngược về bước trước.";
        }
    }

    private static string GetStatusDisplayName(TransportOrderStatus status) =>
        status switch
        {
            TransportOrderStatus.PendingConfirmation => "Chờ xác nhận",
            TransportOrderStatus.Confirmed => "Đã xác nhận",
            TransportOrderStatus.AwaitingPickup => "Chờ lấy hàng",
            TransportOrderStatus.PickingUp => "Đang lấy hàng",
            TransportOrderStatus.InTransit => "Đang vận chuyển",
            TransportOrderStatus.Delivered => "Đã giao",
            TransportOrderStatus.Cancelled => "Đã hủy",
            _ => "Không xác định"
        };

    private static string GetStatusCssClass(TransportOrderStatus status) =>
        status switch
        {
            TransportOrderStatus.PendingConfirmation => "order-status-warning",
            TransportOrderStatus.Confirmed => "order-status-primary",
            TransportOrderStatus.AwaitingPickup => "order-status-secondary",
            TransportOrderStatus.PickingUp => "order-status-info",
            TransportOrderStatus.InTransit => "order-status-info",
            TransportOrderStatus.Delivered => "order-status-success",
            TransportOrderStatus.Cancelled => "order-status-danger",
            _ => "order-status-secondary"
        };

    private static string GetPaymentStatusDisplayName(PaymentStatus status) =>
        status switch
        {
            PaymentStatus.Unpaid => "Chưa thanh toán",
            PaymentStatus.PartiallyPaid => "Thanh toán một phần",
            PaymentStatus.Paid => "Đã thanh toán",
            _ => "Không xác định"
        };

    private static string GetPaymentStatusCssClass(PaymentStatus status) =>
        status switch
        {
            PaymentStatus.Unpaid => "payment-status-danger",
            PaymentStatus.PartiallyPaid => "payment-status-warning",
            PaymentStatus.Paid => "payment-status-success",
            _ => "payment-status-secondary"
        };

    private static bool CanCancel(TransportOrderStatus status) =>
        status is not TransportOrderStatus.Delivered and
            not TransportOrderStatus.Cancelled;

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

    private static string BuildReferenceDisplayName(
        string displayName,
        bool isCurrentlyEligible) =>
        isCurrentlyEligible
            ? displayName
            : $"{displayName} (hiện không sẵn sàng)";

    private static DateTime GetVietnamToday() =>
        DateTimeOffset.UtcNow.ToOffset(VietnamOffset).Date;

    private static DateTimeOffset ToUtcStartOfDay(DateTime date) =>
        new DateTimeOffset(date.Date, VietnamOffset).ToUniversalTime();

    private static string NormalizeOrderCode(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();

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
