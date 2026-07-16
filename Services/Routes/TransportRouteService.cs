using System.Globalization;
using System.Text.RegularExpressions;
using TransportLogisticsManagement.Entities;
using TransportLogisticsManagement.Repositories.AuditLogs;
using TransportLogisticsManagement.Repositories.Routes;
using TransportLogisticsManagement.Services.AuditActors;
using TransportLogisticsManagement.ViewModels.Routes;

namespace TransportLogisticsManagement.Services.Routes;

public sealed partial class TransportRouteService(
    ITransportRouteRepository routeRepository,
    IAuditLogRepository auditLogRepository,
    IAuditActorService auditActorService) : ITransportRouteService
{
    private static readonly HashSet<string> AllowedSortColumns =
    [
        "origin",
        "destination",
        "distance",
        "duration",
        "cost"
    ];

    private static readonly int[] AllowedPageSizes = [10, 20, 50];

    public async Task<TransportRouteIndexViewModel> GetIndexAsync(
        TransportRouteIndexQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var searchTerm = NormalizeOptionalText(query.SearchTerm);
        var pageSize = AllowedPageSizes.Contains(query.PageSize) ? query.PageSize : 10;
        var sortBy = AllowedSortColumns.Contains(query.SortBy)
            ? query.SortBy
            : "origin";
        var sortDirection = string.Equals(
            query.SortDirection,
            "desc",
            StringComparison.OrdinalIgnoreCase)
            ? "desc"
            : "asc";

        var result = await routeRepository.GetPagedAsync(
            new TransportRouteQuery
            {
                SearchTerm = searchTerm,
                SortBy = sortBy,
                SortDescending = sortDirection == "desc",
                Page = Math.Max(query.Page, 1),
                PageSize = pageSize
            },
            cancellationToken);

        return new TransportRouteIndexViewModel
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

    public TransportRouteFormViewModel GetCreateViewModel() => new()
    {
        EstimatedDurationHours = 1,
        EstimatedCost = 0
    };

    public async Task<TransportRouteFormViewModel?> GetEditViewModelAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var route = await routeRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        return route is null
            ? null
            : new TransportRouteFormViewModel
            {
                Id = route.Id,
                Origin = route.Origin,
                Destination = route.Destination,
                DistanceKilometers = route.DistanceKilometers,
                EstimatedDurationHours = route.EstimatedDurationMinutes / 60m,
                EstimatedCost = route.EstimatedCost
            };
    }

    public async Task<TransportRouteDetailsViewModel?> GetDetailsAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        var route = await routeRepository.GetByIdAsync(
            id,
            asTracking: false,
            cancellationToken);

        if (route is null)
        {
            return null;
        }

        var actors = await auditActorService.ResolveAsync(
            route.CreatedBy,
            route.UpdatedBy,
            cancellationToken);
        return MapDetails(route, actors);
    }

    public async Task<TransportRouteOperationResult> CreateAsync(
        TransportRouteFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var errors = Validate(viewModel);
        if (errors.Count > 0)
        {
            return TransportRouteOperationResult.Failure(errors);
        }

        var route = new TransportRoute
        {
            Origin = NormalizeRequiredText(viewModel.Origin),
            Destination = NormalizeRequiredText(viewModel.Destination),
            DistanceKilometers = viewModel.DistanceKilometers!.Value,
            EstimatedDurationMinutes = ConvertHoursToMinutes(
                viewModel.EstimatedDurationHours!.Value),
            EstimatedCost = viewModel.EstimatedCost!.Value,
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = actorUserId
        };

        await using var transaction = await routeRepository.BeginTransactionAsync(
            cancellationToken);

        await routeRepository.AddAsync(route, cancellationToken);
        await routeRepository.SaveChangesAsync(cancellationToken);

        await AddAuditAsync(
            actorUserId,
            "CreateRoute",
            route.Id.ToString(CultureInfo.InvariantCulture),
            $"Tạo tuyến đường '{route.Origin}' đến '{route.Destination}'.",
            ipAddress,
            cancellationToken);
        await routeRepository.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return TransportRouteOperationResult.Success();
    }

    public async Task<TransportRouteOperationResult> UpdateAsync(
        TransportRouteFormViewModel viewModel,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var route = await routeRepository.GetByIdAsync(
            viewModel.Id,
            asTracking: true,
            cancellationToken);

        if (route is null)
        {
            return TransportRouteOperationResult.NotFound();
        }

        var errors = Validate(viewModel);
        if (errors.Count > 0)
        {
            return TransportRouteOperationResult.Failure(errors);
        }

        route.Origin = NormalizeRequiredText(viewModel.Origin);
        route.Destination = NormalizeRequiredText(viewModel.Destination);
        route.DistanceKilometers = viewModel.DistanceKilometers!.Value;
        route.EstimatedDurationMinutes = ConvertHoursToMinutes(
            viewModel.EstimatedDurationHours!.Value);
        route.EstimatedCost = viewModel.EstimatedCost!.Value;
        route.UpdatedAt = DateTimeOffset.UtcNow;
        route.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "UpdateRoute",
            route.Id.ToString(CultureInfo.InvariantCulture),
            $"Cập nhật tuyến đường '{route.Origin}' đến '{route.Destination}'.",
            ipAddress,
            cancellationToken);

        await routeRepository.SaveChangesAsync(cancellationToken);
        return TransportRouteOperationResult.Success();
    }

    public async Task<TransportRouteOperationResult> SoftDeleteAsync(
        int id,
        string actorUserId,
        string? ipAddress,
        CancellationToken cancellationToken = default)
    {
        var route = await routeRepository.GetByIdAsync(
            id,
            asTracking: true,
            cancellationToken);

        if (route is null)
        {
            return TransportRouteOperationResult.NotFound();
        }

        route.IsDeleted = true;
        route.UpdatedAt = DateTimeOffset.UtcNow;
        route.UpdatedBy = actorUserId;

        await AddAuditAsync(
            actorUserId,
            "DeleteRoute",
            route.Id.ToString(CultureInfo.InvariantCulture),
            $"Xóa mềm tuyến đường '{route.Origin}' đến '{route.Destination}'.",
            ipAddress,
            cancellationToken);

        await routeRepository.SaveChangesAsync(cancellationToken);
        return TransportRouteOperationResult.Success();
    }

    private static Dictionary<string, string> Validate(
        TransportRouteFormViewModel viewModel)
    {
        var errors = new Dictionary<string, string>();
        var origin = NormalizeRequiredText(viewModel.Origin);
        var destination = NormalizeRequiredText(viewModel.Destination);

        ValidateLocation(
            origin,
            nameof(viewModel.Origin),
            "Điểm đi",
            errors);
        ValidateLocation(
            destination,
            nameof(viewModel.Destination),
            "Điểm đến",
            errors);

        if (origin.Length > 0 &&
            destination.Length > 0 &&
            string.Equals(origin, destination, StringComparison.OrdinalIgnoreCase))
        {
            errors[nameof(viewModel.Destination)] = "Điểm đến phải khác điểm đi.";
        }

        if (viewModel.DistanceKilometers is null or <= 0 or > 1_000_000)
        {
            errors[nameof(viewModel.DistanceKilometers)] =
                "Khoảng cách phải lớn hơn 0 và không vượt quá 1.000.000 km.";
        }

        if (viewModel.EstimatedDurationHours is null or <= 0 or > 10_000)
        {
            errors[nameof(viewModel.EstimatedDurationHours)] =
                "Thời gian phải lớn hơn 0 và không vượt quá 10.000 giờ.";
        }
        else if (ConvertHoursToMinutes(viewModel.EstimatedDurationHours.Value) <= 0)
        {
            errors[nameof(viewModel.EstimatedDurationHours)] =
                "Thời gian phải tương đương ít nhất 1 phút.";
        }

        if (viewModel.EstimatedCost is null or < 0 or > 1_000_000_000_000_000)
        {
            errors[nameof(viewModel.EstimatedCost)] =
                "Chi phí phải từ 0 đến 1.000.000.000.000.000 VNĐ.";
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
                EntityType = nameof(TransportRoute),
                EntityId = entityId,
                Details = details,
                IpAddress = NormalizeIpAddress(ipAddress),
                CreatedAt = DateTimeOffset.UtcNow
            },
            cancellationToken);
    }

    private static TransportRouteListItemViewModel MapListItem(
        TransportRoute route) => new()
        {
            Id = route.Id,
            Origin = route.Origin,
            Destination = route.Destination,
            DistanceKilometers = route.DistanceKilometers,
            EstimatedDurationMinutes = route.EstimatedDurationMinutes,
            EstimatedDurationDisplay = FormatDuration(
                route.EstimatedDurationMinutes),
            EstimatedCost = route.EstimatedCost
        };

    private static TransportRouteDetailsViewModel MapDetails(
        TransportRoute route,
        AuditActorDisplayNames actors) => new()
        {
            Id = route.Id,
            Origin = route.Origin,
            Destination = route.Destination,
            DistanceKilometers = route.DistanceKilometers,
            EstimatedDurationMinutes = route.EstimatedDurationMinutes,
            EstimatedDurationDisplay = FormatDuration(
                route.EstimatedDurationMinutes),
            EstimatedCost = route.EstimatedCost,
            CreatedAt = route.CreatedAt,
            UpdatedAt = route.UpdatedAt,
            CreatedBy = actors.CreatedBy,
            UpdatedBy = actors.UpdatedBy
        };

    private static void ValidateLocation(
        string value,
        string key,
        string displayName,
        IDictionary<string, string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[key] = $"Vui lòng nhập {displayName.ToLowerInvariant()}.";
        }
        else if (value.Length > 200)
        {
            errors[key] = $"{displayName} không được vượt quá 200 ký tự.";
        }
    }

    private static int ConvertHoursToMinutes(decimal hours)
    {
        var minutes = decimal.Round(
            hours * 60m,
            0,
            MidpointRounding.AwayFromZero);
        return decimal.ToInt32(minutes);
    }

    private static string FormatDuration(int totalMinutes)
    {
        var days = totalMinutes / (24 * 60);
        var hours = totalMinutes % (24 * 60) / 60;
        var minutes = totalMinutes % 60;
        var parts = new List<string>(3);

        if (days > 0)
        {
            parts.Add($"{days} ngày");
        }

        if (hours > 0)
        {
            parts.Add($"{hours} giờ");
        }

        if (minutes > 0 || parts.Count == 0)
        {
            parts.Add($"{minutes} phút");
        }

        return string.Join(' ', parts);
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
