using System.ComponentModel.DataAnnotations;

namespace TransportLogisticsManagement.ViewModels.Trips;

public sealed class TripFormViewModel
{
    [Display(Name = "Mã chuyến")]
    [Required(ErrorMessage = "Vui lòng nhập mã chuyến.")]
    [StringLength(30, ErrorMessage = "Mã chuyến không được vượt quá 30 ký tự.")]
    public string TripCode { get; set; } = string.Empty;

    [Display(Name = "Đơn vận chuyển")]
    [Required(ErrorMessage = "Vui lòng chọn đơn vận chuyển.")]
    [Range(1, int.MaxValue, ErrorMessage = "Đơn vận chuyển không hợp lệ.")]
    public int? TransportOrderId { get; set; }

    [Display(Name = "Phương tiện")]
    [Required(ErrorMessage = "Đơn vận chuyển chưa có phương tiện hợp lệ.")]
    [Range(1, int.MaxValue, ErrorMessage = "Phương tiện không hợp lệ.")]
    public int? VehicleId { get; set; }

    [Display(Name = "Tài xế")]
    [Required(ErrorMessage = "Đơn vận chuyển chưa có tài xế hợp lệ.")]
    [Range(1, int.MaxValue, ErrorMessage = "Tài xế không hợp lệ.")]
    public int? DriverId { get; set; }

    [Display(Name = "Tuyến đường")]
    [Required(ErrorMessage = "Vui lòng chọn tuyến đường.")]
    [Range(1, int.MaxValue, ErrorMessage = "Tuyến đường không hợp lệ.")]
    public int? TransportRouteId { get; set; }

    public string? VehicleDisplayName { get; set; }
    public string? DriverDisplayName { get; set; }
    public IReadOnlyList<TripOrderOptionViewModel> Orders { get; set; } = [];
    public IReadOnlyList<TripRouteOptionViewModel> Routes { get; set; } = [];
}

public sealed class TripOrderOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
    public int VehicleId { get; init; }
    public required string VehicleDisplayName { get; init; }
    public int DriverId { get; init; }
    public required string DriverDisplayName { get; init; }
}

public sealed class TripRouteOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
}
