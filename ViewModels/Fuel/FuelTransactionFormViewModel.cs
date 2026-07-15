using System.ComponentModel.DataAnnotations;

namespace TransportLogisticsManagement.ViewModels.Fuel;

public sealed class FuelTransactionFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Phương tiện")]
    [Required(ErrorMessage = "Vui lòng chọn phương tiện.")]
    [Range(1, int.MaxValue, ErrorMessage = "Phương tiện không hợp lệ.")]
    public int? VehicleId { get; set; }

    [Display(Name = "Tài xế")]
    [Required(ErrorMessage = "Vui lòng chọn tài xế.")]
    [Range(1, int.MaxValue, ErrorMessage = "Tài xế không hợp lệ.")]
    public int? DriverId { get; set; }

    [Display(Name = "Số lít")]
    [Required(ErrorMessage = "Vui lòng nhập số lít.")]
    [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ErrorMessage = "Số lít phải lớn hơn 0.")]
    public decimal? Liters { get; set; }

    [Display(Name = "Đơn giá")]
    [Required(ErrorMessage = "Vui lòng nhập đơn giá.")]
    [Range(
        typeof(decimal),
        "0.01",
        "9999999999999999.99",
        ErrorMessage = "Đơn giá phải lớn hơn 0.")]
    public decimal? UnitPrice { get; set; }

    public decimal CalculatedTotal
    {
        get
        {
            try
            {
                return Math.Round(
                    Liters.GetValueOrDefault() * UnitPrice.GetValueOrDefault(),
                    2,
                    MidpointRounding.AwayFromZero);
            }
            catch (OverflowException)
            {
                return 0;
            }
        }
    }

    public IReadOnlyList<FuelReferenceOptionViewModel> Vehicles { get; set; } = [];
    public IReadOnlyList<FuelReferenceOptionViewModel> Drivers { get; set; } = [];
}

public sealed class FuelReferenceOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
}
