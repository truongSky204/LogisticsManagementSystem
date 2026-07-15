using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Expenses;

public sealed class ExpenseFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Loại chi phí")]
    [EnumDataType(typeof(ExpenseType), ErrorMessage = "Loại chi phí không hợp lệ.")]
    public ExpenseType ExpenseType { get; set; } = ExpenseType.Fuel;

    [Display(Name = "Chuyến đi")]
    [Range(1, int.MaxValue, ErrorMessage = "Chuyến đi không hợp lệ.")]
    public int? TripId { get; set; }

    [Display(Name = "Phương tiện")]
    [Required(ErrorMessage = "Vui lòng chọn phương tiện.")]
    [Range(1, int.MaxValue, ErrorMessage = "Phương tiện không hợp lệ.")]
    public int? VehicleId { get; set; }

    [Display(Name = "Số tiền")]
    [Required(ErrorMessage = "Vui lòng nhập số tiền.")]
    [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ErrorMessage = "Số tiền phải lớn hơn 0.")]
    public decimal? Amount { get; set; }

    [Display(Name = "Ghi chú")]
    [StringLength(1000, ErrorMessage = "Ghi chú không được vượt quá 1.000 ký tự.")]
    public string? Notes { get; set; }

    public string? VehicleDisplayName { get; set; }
    public IReadOnlyList<ExpenseTypeOptionViewModel> ExpenseTypes { get; set; } = [];
    public IReadOnlyList<ExpenseReferenceOptionViewModel> Vehicles { get; set; } = [];
    public IReadOnlyList<ExpenseTripOptionViewModel> Trips { get; set; } = [];
}

public sealed class ExpenseTypeOptionViewModel
{
    public ExpenseType Value { get; init; }
    public required string DisplayName { get; init; }
}

public sealed class ExpenseReferenceOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
}

public sealed class ExpenseTripOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
    public int VehicleId { get; init; }
    public required string VehicleDisplayName { get; init; }
}
