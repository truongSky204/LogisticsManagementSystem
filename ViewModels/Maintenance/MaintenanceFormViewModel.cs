using System.ComponentModel.DataAnnotations;
using TransportLogisticsManagement.Enums;

namespace TransportLogisticsManagement.ViewModels.Maintenance;

public sealed class MaintenanceFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Phương tiện")]
    [Required(ErrorMessage = "Vui lòng chọn phương tiện.")]
    [Range(1, int.MaxValue, ErrorMessage = "Phương tiện không hợp lệ.")]
    public int? VehicleId { get; set; }

    [Display(Name = "Loại bảo trì")]
    [Required(ErrorMessage = "Vui lòng nhập loại bảo trì.")]
    [StringLength(150, ErrorMessage = "Loại bảo trì không được vượt quá 150 ký tự.")]
    public string MaintenanceType { get; set; } = string.Empty;

    [Display(Name = "Ngày bảo trì")]
    [Required(ErrorMessage = "Vui lòng chọn ngày bảo trì.")]
    [DataType(DataType.Date)]
    public DateTime? MaintenanceDate { get; set; }

    [Display(Name = "Chi phí")]
    [Required(ErrorMessage = "Vui lòng nhập chi phí.")]
    [Range(
        typeof(decimal),
        "0",
        "9999999999999999.99",
        ErrorMessage = "Chi phí phải từ 0 đến 9.999.999.999.999.999,99.")]
    public decimal? Cost { get; set; }

    [Display(Name = "Trạng thái")]
    [EnumDataType(typeof(MaintenanceStatus), ErrorMessage = "Trạng thái không hợp lệ.")]
    public MaintenanceStatus Status { get; set; } = MaintenanceStatus.Scheduled;

    public bool IsEdit { get; set; }
    public bool IsVehicleLocked { get; set; }
    public IReadOnlyList<MaintenanceReferenceOptionViewModel> Vehicles { get; set; } = [];
    public IReadOnlyList<MaintenanceStatusOptionViewModel> Statuses { get; set; } = [];
}

public sealed class MaintenanceReferenceOptionViewModel
{
    public int Value { get; init; }
    public required string DisplayName { get; init; }
}

public sealed class MaintenanceStatusOptionViewModel
{
    public MaintenanceStatus Value { get; init; }
    public required string DisplayName { get; init; }
}
