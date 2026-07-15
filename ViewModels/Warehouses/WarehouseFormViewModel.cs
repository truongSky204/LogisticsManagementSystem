using System.ComponentModel.DataAnnotations;

namespace TransportLogisticsManagement.ViewModels.Warehouses;

public sealed class WarehouseFormViewModel
{
    public int Id { get; set; }

    [Display(Name = "Tên kho")]
    [Required(ErrorMessage = "Vui lòng nhập tên kho.")]
    [StringLength(200, ErrorMessage = "Tên kho không được vượt quá 200 ký tự.")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Địa chỉ")]
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ.")]
    [StringLength(500, ErrorMessage = "Địa chỉ không được vượt quá 500 ký tự.")]
    public string Address { get; set; } = string.Empty;

    [Display(Name = "Sức chứa")]
    [Required(ErrorMessage = "Vui lòng nhập sức chứa.")]
    [Range(
        typeof(decimal),
        "0.01",
        "1000000000000000",
        ErrorMessage = "Sức chứa phải lớn hơn 0 và không vượt quá 1.000.000.000.000.000.")]
    public decimal? Capacity { get; set; }

    [Display(Name = "Người quản lý")]
    [Required(ErrorMessage = "Vui lòng nhập người quản lý.")]
    [StringLength(150, ErrorMessage = "Người quản lý không được vượt quá 150 ký tự.")]
    public string ManagerName { get; set; } = string.Empty;
}
