namespace TransportLogisticsManagement.ViewModels.Users;

public sealed class UserIndexQueryViewModel
{
    public string? SearchTerm { get; set; }
    public string? RoleName { get; set; }
    public bool? IsActive { get; set; }
    public string SortBy { get; set; } = "fullName";
    public string SortDirection { get; set; } = "asc";
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}

public sealed class UserIndexViewModel
{
    public IReadOnlyList<UserListItemViewModel> Items { get; init; } = [];
    public IReadOnlyList<UserRoleOptionViewModel> Roles { get; init; } = [];
    public string? SearchTerm { get; init; }
    public string? RoleName { get; init; }
    public bool? IsActive { get; init; }
    public string SortBy { get; init; } = "fullName";
    public string SortDirection { get; init; } = "asc";
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public int TotalItems { get; init; }
    public int TotalPages { get; init; }

    public int FirstItemNumber => TotalItems == 0
        ? 0
        : (int)Math.Min(((long)Page - 1) * PageSize + 1, TotalItems);

    public int LastItemNumber => TotalItems == 0
        ? 0
        : (int)Math.Min((long)Page * PageSize, TotalItems);
}

public sealed class UserListItemViewModel
{
    public required string Id { get; init; }
    public required string UserName { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public string? PhoneNumber { get; init; }
    public required string RoleName { get; init; }
    public required string RoleDisplayName { get; init; }
    public bool IsActive { get; init; }
    public bool IsCurrentUser { get; init; }
    public DateTimeOffset CreatedAt { get; init; }

    public string StatusDisplayName => IsActive ? "Hoạt động" : "Ngừng hoạt động";
    public string StatusCssClass => IsActive ? "user-status-active" : "user-status-inactive";
}

public sealed class UserRoleOptionViewModel
{
    public required string Name { get; init; }
    public required string DisplayName { get; init; }
}
