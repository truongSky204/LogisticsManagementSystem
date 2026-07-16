using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Customers;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Customers;

namespace TransportLogisticsManagement.Services.Customers;

public sealed partial class CustomerService(
    ICustomerRepository customerRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : ICustomerService
{
    private static readonly HashSet<string> AllowedSortColumns =
    [
        "customerCode",
        "name",
        "contactPerson",
        "phoneNumber",
        "email",
        "address",
        "customerType",
        "status"
    ];

    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    public async Task<CustomerIndexViewModel> GetIndexAsync(
        CustomerIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var customerType = NormalizeOptionalText(query.CustomerType) is { } selectedType
            ? NormalizeCustomerType(selectedType)
            : null;
        var pageSize = AllowedPageSizes.Contains(query.PageSize) ? query.PageSize : 10;
        var sortBy = AllowedSortColumns.Contains(query.SortBy)
            ? query.SortBy
            : "customerCode";
        var sortDirection = string.Equals(
            query.SortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase)
            ? "desc"
            : "asc";

        var result = await customerRepository.GetPagedAsync(
            new CustomerQuery
            {
                SearchTerm = searchTerm,
                CustomerType = customerType,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);

        var customerTypes = await customerRepository.GetCustomerTypesAsync(
            cancellationToken);

        return new CustomerIndexViewModel
        {
            Items = result.Items.Select(MapListItem).ToList(),
            CustomerTypes = customerTypes,
            SearchTerm = searchTerm,
            CustomerType = customerType,
            SortBy = sortBy,
            SortDirection = sortDirection,
            Page = result.Page,
            PageSize = result.PageSize,
            TotalItems = result.TotalItems,
            TotalPages = result.TotalPages
        };
    }

    public async Task<CustomerFormViewModel> GetCreateViewModelAsync(
        CancellationToken cancellationToken = default)
    {
        var viewModel = new CustomerFormViewModel
        {
            Status = CustomerStatus.Active
        };

        await PopulateFormOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<CustomerFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (customer is null)
        {
            return null;
        }

        var viewModel = new CustomerFormViewModel
        {
            Id = customer.Id,
            CustomerCode = customer.CustomerCode,
            Name = customer.Name,
            ContactPerson = customer.ContactPerson,
            PhoneNumber = customer.PhoneNumber,
            Email = customer.Email,
            Address = customer.Address,
            CustomerType = customer.CustomerType,
            Status = customer.Status
        };

        await PopulateFormOptionsAsync(viewModel, cancellationToken);
        return viewModel;
    }

    public async Task<CustomerDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (customer is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            customer.CreatedBy,
            customer.UpdatedBy,
            cancellationToken);
        return MapDetails(customer, actors);
    }

    public async Task PopulateFormOptionsAsync(
        CustomerFormViewModel viewModel,
        CancellationToken cancellationToken = default)
    {
        viewModel.CustomerTypeSuggestions =
            await customerRepository.GetCustomerTypesAsync(cancellationToken);
        viewModel.Statuses = BuildStatusOptions();
    }

    public async Task<CustomerOperationResult> CreateAsync(
        CustomerFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateAsync(viewModel, null, cancellationToken);
        if (errors.Count > 0)
        {
            return CustomerOperationResult.Failure(errors);
        }

        var customer = new Customer
        {
            CustomerCode = NormalizeCustomerCode(viewModel.CustomerCode),
            Name = NormalizeRequiredText(viewModel.Name),
            ContactPerson = NormalizeRequiredText(viewModel.ContactPerson),
            PhoneNumber = NormalizePhoneNumber(viewModel.PhoneNumber),
            Email = viewModel.Email.Trim(),
            Address = NormalizeRequiredText(viewModel.Address),
            CustomerType = NormalizeCustomerType(viewModel.CustomerType),
            Status = viewModel.Status,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId
        };

        await using var transaction = await customerRepository.BeginTransactionAsync(
            cancellationToken);

        await customerRepository.AddAsync(customer, cancellationToken);

        try
        {
            await customerRepository.SaveChangesAsync(cancellationToken);

            await AddAuditAsync(
                actorUserId,
                "CreateCustomer",
                customer.Id.ToString(CultureInfo.InvariantCulture),
                $"Tạo khách hàng '{customer.CustomerCode}' - '{customer.Name}'.",
                ipAddress,
                cancellationToken);
            await customerRepository.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return CustomerOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return CustomerOperationResult.Failure(
                nameof(viewModel.CustomerCode),
                "Mã khách hàng đã tồn tại.");
        }
    }

    public async Task<CustomerOperationResult> UpdateAsync(
        CustomerFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);

        if (customer is null)
        {
            return CustomerOperationResult.NotFound();
        }

        var errors = await ValidateAsync(viewModel, viewModel.Id, cancellationToken);
        if (errors.Count > 0)
        {
            return CustomerOperationResult.Failure(errors);
        }

        customer.CustomerCode = NormalizeCustomerCode(viewModel.CustomerCode);
        customer.Name = NormalizeRequiredText(viewModel.Name);
        customer.ContactPerson = NormalizeRequiredText(viewModel.ContactPerson);
        customer.PhoneNumber = NormalizePhoneNumber(viewModel.PhoneNumber);
        customer.Email = viewModel.Email.Trim();
        customer.Address = NormalizeRequiredText(viewModel.Address);
        customer.CustomerType = NormalizeCustomerType(viewModel.CustomerType);
        customer.Status = viewModel.Status;
        customer.UpdatedAt = DateTimeOffset.UtcNow;
        customer.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateCustomer",
            customer.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật khách hàng '{customer.CustomerCode}' - '{customer.Name}'.",
            ipAddress,
            cancellationToken);

        try
        {
            await customerRepository.SaveChangesAsync(cancellationToken);
            return CustomerOperationResult.Success();
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return CustomerOperationResult.Failure(
                nameof(viewModel.CustomerCode),
                "Mã khách hàng đã tồn tại.");
        }
    }

    public async Task<CustomerOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var customer = await customerRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);

        if (customer is null)
        {
            return CustomerOperationResult.NotFound();
        }

        customer.IsDeleted = true;
        customer.UpdatedAt = DateTimeOffset.UtcNow;
        customer.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "DeleteCustomer",
            customer.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm khách hàng '{customer.CustomerCode}' - '{customer.Name}'.",
            ipAddress,
            cancellationToken);

        await customerRepository.SaveChangesAsync(cancellationToken);
        return CustomerOperationResult.Success();
    }

    private async Task<Dictionary<string, string>> ValidateAsync(
        CustomerFormViewModel viewModel,
        int? excludedCustomerId,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string>();
        var customerCode = NormalizeCustomerCode(viewModel.CustomerCode);

        if (string.IsNullOrWhiteSpace(customerCode))
        {
            errors[nameof(viewModel.CustomerCode)] = "Vui lòng nhập mã khách hàng.";
        }
        else if (customerCode.Length > 30)
        {
            errors[nameof(viewModel.CustomerCode)] =
                "Mã khách hàng không được vượt quá 30 ký tự.";
        }
        else if (await customerRepository.CustomerCodeExistsAsync(
                     customerCode,
                     excludedCustomerId,
                     cancellationToken))
        {
            errors[nameof(viewModel.CustomerCode)] = "Mã khách hàng đã tồn tại.";
        }

        ValidateRequiredText(
            viewModel.Name,
            200,
            nameof(viewModel.Name),
            "Tên khách hàng",
            errors);
        ValidateRequiredText(
            viewModel.ContactPerson,
            150,
            nameof(viewModel.ContactPerson),
            "Người liên hệ",
            errors);
        ValidateRequiredText(
            viewModel.Address,
            500,
            nameof(viewModel.Address),
            "Địa chỉ",
            errors);
        ValidateRequiredText(
            viewModel.CustomerType,
            100,
            nameof(viewModel.CustomerType),
            "Loại khách hàng",
            errors);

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

        if (!Enum.IsDefined(viewModel.Status))
        {
            errors[nameof(viewModel.Status)] =
                "Trạng thái khách hàng không hợp lệ.";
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
                EntityType = nameof(Customer),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);
    }

    private static CustomerListItemViewModel MapListItem(Customer customer) => new()
    {
        Id = customer.Id,
        CustomerCode = customer.CustomerCode,
        Name = customer.Name,
        ContactPerson = customer.ContactPerson,
        PhoneNumber = customer.PhoneNumber,
        Email = customer.Email,
        Address = customer.Address,
        CustomerType = customer.CustomerType,
        Status = customer.Status,
        StatusDisplayName = GetStatusDisplayName(customer.Status),
        StatusCssClass = GetStatusCssClass(customer.Status)
    };

    private static CustomerDetailsViewModel MapDetails(
        Customer customer,
        AuditActorDisplayNames actors) => new()
    {
        Id = customer.Id,
        CustomerCode = customer.CustomerCode,
        Name = customer.Name,
        ContactPerson = customer.ContactPerson,
        PhoneNumber = customer.PhoneNumber,
        Email = customer.Email,
        Address = customer.Address,
        CustomerType = customer.CustomerType,
        StatusDisplayName = GetStatusDisplayName(customer.Status),
        StatusCssClass = GetStatusCssClass(customer.Status),
        CreatedAt = customer.CreatedAt,
        UpdatedAt = customer.UpdatedAt,
        CreatedBy = actors.CreatedBy,
        UpdatedBy = actors.UpdatedBy
    };

    private static IReadOnlyList<CustomerStatusOptionViewModel> BuildStatusOptions()
    {
        return Enum.GetValues<CustomerStatus>()
            .Select(status => new CustomerStatusOptionViewModel
            {
                Value = status,
                DisplayName = GetStatusDisplayName(status)
            })
            .ToList();
    }

    private static string GetStatusDisplayName(CustomerStatus status) => status switch
    {
        CustomerStatus.Active => "Hoạt động",
        CustomerStatus.Inactive => "Ngừng hoạt động",
        _ => "Không xác định"
    };

    private static string GetStatusCssClass(CustomerStatus status) => status switch
    {
        CustomerStatus.Active => "status-success",
        CustomerStatus.Inactive => "status-danger",
        _ => "status-secondary"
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

    private static string NormalizeCustomerCode(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : value.Trim().ToUpperInvariant();

    private static string NormalizePhoneNumber(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? string.Empty
            : PhoneSeparatorsRegex().Replace(value.Trim(), string.Empty);

    private static string NormalizeCustomerType(string? value) =>
        NormalizeRequiredText(value);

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

    [GeneratedRegex(@"[\s().\-]")]
    private static partial Regex PhoneSeparatorsRegex();

    [GeneratedRegex(@"^\+?[0-9]{8,15}$")]
    private static partial Regex NormalizedPhoneNumberRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex MultipleWhitespaceRegex();
}
