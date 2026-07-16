using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Payments;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Payments;

namespace TransportLogisticsManagement.Services.Payments;

public sealed class PaymentService(
    IPaymentRepository paymentRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : IPaymentService
{
    private const decimal MaximumDatabaseAmount = 9_999_999_999_999_999.99m;
    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    private static readonly HashSet<string> AllowedSortColumns =
    [
        "order",
        "customer",
        "amount",
        "paymentDate",
        "status"
    ];

    public async Task<PaymentIndexViewModel> GetIndexAsync(
        PaymentIndexQueryViewModel query,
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
            : "paymentDate";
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

        var result = await paymentRepository.GetPagedAsync(
            new PaymentQuery
            {
                SearchTerm = searchTerm,
                CustomerId = query.CustomerId is > 0 ? query.CustomerId : null,
                Status = status,
                DateFrom = dateFrom,
                DateTo = dateTo,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);
        var customers = await paymentRepository.GetCustomerReferencesAsync(
            cancellationToken);

        return new PaymentIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            Customers = MapReferenceOptions(customers),
            Statuses = BuildStatusOptions(),
            SearchTerm = searchTerm,
            CustomerId = query.CustomerId is > 0 ? query.CustomerId : null,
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

    public async Task<PaymentFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var viewModel = new PaymentFormViewModel
        {
            PaymentDate = GetVietnamToday(),
            Status = PaymentStatus.Unpaid
        };
        await PopulateOptionsAsync(
            viewModel,
            null,
            PaymentStatus.Unpaid,
            isEdit: false,
            cancellationToken);
        return viewModel;
    }

    public async Task<PaymentFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (payment is null)
        {
            return null;
        }

        var viewModel = new PaymentFormViewModel
        {
            Id = payment.Id,
            TransportOrderId = payment.TransportOrderId,
            CustomerId = payment.CustomerId,
            CustomerDisplayName =
                $"{payment.Customer.CustomerCode} - {payment.Customer.Name}",
            Amount = payment.Amount,
            PaymentDate = payment.PaymentDate,
            Status = payment.Status,
            IsEdit = true,
            IsOrderLocked = payment.Status != PaymentStatus.Unpaid
        };
        await PopulateOptionsAsync(
            viewModel,
            payment.Id,
            payment.Status,
            isEdit: true,
            cancellationToken);
        return viewModel;
    }

    public async Task<PaymentDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);
        if (payment is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            payment.CreatedBy,
            payment.UpdatedBy,
            cancellationToken);
        return MapDetails(payment, actors);
    }

    public async Task<bool> PopulateFormOptionsAsync(
        PaymentFormViewModel viewModel,
        bool isEdit,
        CancellationToken cancellationToken = default)
    {
        Payment? payment = null;
        if (isEdit)
        {
            payment = await paymentRepository.GetByIdAsync(
                viewModel.Id,
                asTracking: false,
                cancellationToken);
            if (payment is null)
            {
                return false;
            }

            viewModel.IsEdit = true;
            viewModel.IsOrderLocked = payment.Status != PaymentStatus.Unpaid;
            if (viewModel.IsOrderLocked)
            {
                viewModel.TransportOrderId = payment.TransportOrderId;
                viewModel.CustomerId = payment.CustomerId;
            }
        }

        await PopulateOptionsAsync(
            viewModel,
            payment?.Id,
            payment?.Status ?? PaymentStatus.Unpaid,
            isEdit,
            cancellationToken);
        return true;
    }

    public async Task<PaymentOperationResult> CreateAsync(
        PaymentFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = ValidateFields(viewModel);
        TransportOrder? order = null;
        if (viewModel.TransportOrderId is > 0)
        {
            order = await paymentRepository.GetOrderByIdAsync(
                viewModel.TransportOrderId.Value,
                asTracking: true,
                cancellationToken);
            await ValidateOrderAsync(
                viewModel,
                order,
                null,
                isOrderLocked: false,
                null,
                errors,
                cancellationToken);
        }

        if (order is not null && viewModel.Status < order.PaymentStatus)
        {
            errors[nameof(viewModel.Status)] =
                "Trạng thái thanh toán không được thấp hơn trạng thái hiện tại của đơn.";
        }

        if (errors.Count > 0 || order is null)
        {
            return PaymentOperationResult.Failure(errors);
        }

        var now = DateTimeOffset.UtcNow;
        var payment = new Payment
        {
            TransportOrderId = order.Id,
            CustomerId = order.CustomerId,
            Amount = RoundAmount(viewModel.Amount!.Value),
            PaymentDate = viewModel.PaymentDate!.Value.Date,
            Status = viewModel.Status,
            CreatedAt = now,
            CreatedBy = actorUserId
        };

        await using var transaction = await paymentRepository.BeginTransactionAsync(
            cancellationToken);
        SetOrderPaymentStatus(order, payment.Status, now, actorUserId);
        await paymentRepository.AddAsync(payment, cancellationToken);

        try
        {
            await paymentRepository.SaveChangesAsync(cancellationToken);
            await AddAuditAsync(
                actorUserId,
                "CreatePayment",
                payment.Id.ToString(CultureInfo.InvariantCulture),
                $"Tạo thanh toán cho đơn '{order.OrderCode}' trị giá {payment.Amount:N0} đồng.",
                ipAddress,
                cancellationToken);
            await paymentRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return PaymentOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            errors[string.Empty] = "Đơn vận chuyển đã có hồ sơ thanh toán.";
            return PaymentOperationResult.Failure(errors);
        }
    }

    public async Task<PaymentOperationResult> UpdateAsync(
        PaymentFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);
        if (payment is null)
        {
            return PaymentOperationResult.NotFound();
        }

        var errors = ValidateFields(viewModel);
        TransportOrder? selectedOrder = null;
        if (viewModel.TransportOrderId is > 0)
        {
            selectedOrder = viewModel.TransportOrderId.Value == payment.TransportOrderId
                ? payment.TransportOrder
                : await paymentRepository.GetOrderByIdAsync(
                    viewModel.TransportOrderId.Value,
                    asTracking: true,
                    cancellationToken);
            await ValidateOrderAsync(
                viewModel,
                selectedOrder,
                payment.Id,
                payment.Status != PaymentStatus.Unpaid,
                payment.TransportOrderId,
                errors,
                cancellationToken);
        }

        if (Enum.IsDefined(viewModel.Status) && viewModel.Status < payment.Status)
        {
            errors[nameof(viewModel.Status)] =
                "Không được chuyển trạng thái thanh toán ngược về bước trước.";
        }
        else if (selectedOrder is not null &&
                 viewModel.Status < selectedOrder.PaymentStatus)
        {
            errors[nameof(viewModel.Status)] =
                "Trạng thái thanh toán không được thấp hơn trạng thái hiện tại của đơn.";
        }

        if (errors.Count > 0 || selectedOrder is null)
        {
            return PaymentOperationResult.Failure(errors);
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await paymentRepository.BeginTransactionAsync(
            cancellationToken);

        if (payment.TransportOrderId != selectedOrder.Id)
        {
            SetOrderPaymentStatus(
                payment.TransportOrder,
                PaymentStatus.Unpaid,
                now,
                actorUserId);
        }

        SetOrderPaymentStatus(selectedOrder, viewModel.Status, now, actorUserId);
        payment.TransportOrderId = selectedOrder.Id;
        payment.CustomerId = selectedOrder.CustomerId;
        payment.Amount = RoundAmount(viewModel.Amount!.Value);
        payment.PaymentDate = viewModel.PaymentDate!.Value.Date;
        payment.Status = viewModel.Status;
        payment.UpdatedAt = now;
        payment.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdatePayment",
            payment.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật thanh toán cho đơn '{selectedOrder.OrderCode}'.",
            ipAddress,
            cancellationToken);

        try
        {
            await paymentRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return PaymentOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            errors[string.Empty] = "Đơn vận chuyển đã có hồ sơ thanh toán.";
            return PaymentOperationResult.Failure(errors);
        }
    }

    public async Task<PaymentOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var payment = await paymentRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);
        if (payment is null)
        {
            return PaymentOperationResult.NotFound();
        }

        var now = DateTimeOffset.UtcNow;
        await using var transaction = await paymentRepository.BeginTransactionAsync(
            cancellationToken);
        payment.IsDeleted = true;
        payment.UpdatedAt = now;
        payment.UpdatedBy = actorUserId;
        SetOrderPaymentStatus(
            payment.TransportOrder,
            PaymentStatus.Unpaid,
            now,
            actorUserId);

        await AddAuditAsync(
            actorUserId,
            "DeletePayment",
            payment.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm thanh toán của đơn '{payment.TransportOrder.OrderCode}'.",
            ipAddress,
            cancellationToken);
        await paymentRepository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return PaymentOperationResult.Success();
    }

    private async Task ValidateOrderAsync(
        PaymentFormViewModel viewModel,
        TransportOrder? order,
        int? excludedPaymentId,
        bool isOrderLocked,
        int? currentOrderId,
        IDictionary<string, string> errors,
        CancellationToken cancellationToken)
    {
        if (order is null)
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Đơn vận chuyển không tồn tại hoặc đã bị xóa.";
            return;
        }

        if (isOrderLocked && currentOrderId != order.Id)
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Không thể đổi đơn sau khi thanh toán đã được ghi nhận.";
        }
        else if (order.Status == TransportOrderStatus.Cancelled &&
                 currentOrderId != order.Id)
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Không thể tạo thanh toán cho đơn đã hủy.";
        }
        else if (await paymentRepository.HasOtherPaymentAsync(
                     order.Id,
                     excludedPaymentId,
                     cancellationToken))
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Đơn vận chuyển đã có hồ sơ thanh toán.";
        }

        if (viewModel.CustomerId.HasValue &&
            viewModel.CustomerId.Value != order.CustomerId)
        {
            errors[nameof(viewModel.CustomerId)] =
                "Khách hàng không khớp với đơn vận chuyển.";
        }
    }

    private static Dictionary<string, string> ValidateFields(
        PaymentFormViewModel viewModel)
    {
        var errors = new Dictionary<string, string>();
        if (viewModel.TransportOrderId is null or <= 0)
        {
            errors[nameof(viewModel.TransportOrderId)] =
                "Vui lòng chọn đơn vận chuyển.";
        }

        if (viewModel.CustomerId is null or <= 0)
        {
            errors[nameof(viewModel.CustomerId)] =
                "Đơn vận chuyển chưa có khách hàng hợp lệ.";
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

        if (!viewModel.PaymentDate.HasValue)
        {
            errors[nameof(viewModel.PaymentDate)] =
                "Vui lòng chọn ngày thanh toán.";
        }

        if (!Enum.IsDefined(viewModel.Status))
        {
            errors[nameof(viewModel.Status)] = "Trạng thái không hợp lệ.";
        }

        return errors;
    }

    private async Task PopulateOptionsAsync(
        PaymentFormViewModel viewModel,
        int? retainedPaymentId,
        PaymentStatus currentStatus,
        bool isEdit,
        CancellationToken cancellationToken)
    {
        var orders = await paymentRepository.GetOrderReferencesAsync(
            retainedPaymentId,
            cancellationToken);
        viewModel.Orders = orders.Select(order => new PaymentOrderOptionViewModel
        {
            Value = order.Id,
            DisplayName = $"{order.OrderCode} - {order.CustomerDisplayName}",
            CustomerId = order.CustomerId,
            CustomerDisplayName = order.CustomerDisplayName,
            CurrentPaymentStatus = order.CurrentPaymentStatus
        }).ToList();
        viewModel.Statuses = BuildStatusOptions(currentStatus, isEdit);

        if (viewModel.TransportOrderId.HasValue)
        {
            var selectedOrder = orders.FirstOrDefault(
                order => order.Id == viewModel.TransportOrderId.Value);
            if (selectedOrder is not null)
            {
                viewModel.CustomerDisplayName = selectedOrder.CustomerDisplayName;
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
                EntityType = nameof(Payment),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);

    private static PaymentListItemViewModel MapListItem(Payment payment) => new()
    {
        Id = payment.Id,
        OrderCode = payment.TransportOrder.OrderCode,
        CustomerDisplayName =
            $"{payment.Customer.CustomerCode} - {payment.Customer.Name}",
        Amount = payment.Amount,
        PaymentDate = payment.PaymentDate,
        Status = payment.Status,
        StatusDisplayName = GetStatusDisplayName(payment.Status),
        StatusCssClass = GetStatusCssClass(payment.Status)
    };

    private static PaymentDetailsViewModel MapDetails(
        Payment payment,
        AuditActorDisplayNames actors) => new()
    {
        Id = payment.Id,
        OrderCode = payment.TransportOrder.OrderCode,
        CustomerCode = payment.Customer.CustomerCode,
        CustomerName = payment.Customer.Name,
        Amount = payment.Amount,
        PaymentDate = payment.PaymentDate,
        Status = payment.Status,
        StatusDisplayName = GetStatusDisplayName(payment.Status),
        StatusCssClass = GetStatusCssClass(payment.Status),
        CreatedAt = payment.CreatedAt,
        UpdatedAt = payment.UpdatedAt,
        CreatedBy = actors.CreatedBy,
        UpdatedBy = actors.UpdatedBy
    };

    private static IReadOnlyList<PaymentReferenceOptionViewModel> MapReferenceOptions(
        IEnumerable<PaymentReference> references) =>
        references.Select(reference => new PaymentReferenceOptionViewModel
        {
            Value = reference.Id,
            DisplayName = reference.DisplayName
        }).ToList();

    private static IReadOnlyList<PaymentStatusOptionViewModel> BuildStatusOptions() =>
        Enum.GetValues<PaymentStatus>()
            .Select(status => new PaymentStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();

    private static IReadOnlyList<PaymentStatusOptionViewModel> BuildStatusOptions(
        PaymentStatus currentStatus,
        bool isEdit)
    {
        var statuses = isEdit
            ? Enum.GetValues<PaymentStatus>().Where(status => status >= currentStatus)
            : Enum.GetValues<PaymentStatus>();

        return statuses.Select(status => new PaymentStatusOptionViewModel
        {
            Value = status,
            DisplayName = GetStatusDisplayName(status)
        }).ToList();
    }

    private static string GetStatusDisplayName(PaymentStatus status) => status switch
    {
        PaymentStatus.Unpaid => "Chưa thanh toán",
        PaymentStatus.PartiallyPaid => "Thanh toán một phần",
        PaymentStatus.Paid => "Đã thanh toán",
        _ => "Không xác định"
    };

    private static string GetStatusCssClass(PaymentStatus status) => status switch
    {
        PaymentStatus.Unpaid => "payment-record-status-danger",
        PaymentStatus.PartiallyPaid => "payment-record-status-warning",
        PaymentStatus.Paid => "payment-record-status-success",
        _ => "payment-record-status-secondary"
    };

    private static void SetOrderPaymentStatus(
        TransportOrder order,
        PaymentStatus status,
        DateTimeOffset now,
        string actorUserId)
    {
        order.PaymentStatus = status;
        order.UpdatedAt = now;
        order.UpdatedBy = actorUserId;
    }

    private static decimal RoundAmount(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    private static DateTime GetVietnamToday() =>
        DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).Date;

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
