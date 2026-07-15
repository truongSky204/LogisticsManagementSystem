namespace TransportLogisticsManagement.ViewModels.Customers;

public sealed class CustomerDetailsViewModel
{
    public int Id { get; init; }
    public required string CustomerCode { get; init; }
    public required string Name { get; init; }
    public required string ContactPerson { get; init; }
    public required string PhoneNumber { get; init; }
    public required string Email { get; init; }
    public required string Address { get; init; }
    public required string CustomerType { get; init; }
    public required string StatusDisplayName { get; init; }
    public required string StatusCssClass { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }
    public string? CreatedBy { get; init; }
    public string? UpdatedBy { get; init; }
}
