using System.ComponentModel.DataAnnotations;

namespace TransportLogisticsManagement.ViewModels.Routes;

public sealed class TransportRouteFormViewModel : IValidatableObject
{
    public int Id { get; set; }

    [Display(Name = "Điểm đi")]
    [Required(ErrorMessage = "Vui lòng nhập điểm đi.")]
    [StringLength(200, ErrorMessage = "Điểm đi không được vượt quá 200 ký tự.")]
    public string Origin { get; set; } = string.Empty;

    [Display(Name = "Điểm đến")]
    [Required(ErrorMessage = "Vui lòng nhập điểm đến.")]
    [StringLength(200, ErrorMessage = "Điểm đến không được vượt quá 200 ký tự.")]
    public string Destination { get; set; } = string.Empty;

    [Display(Name = "Khoảng cách (km)")]
    [Required(ErrorMessage = "Vui lòng nhập khoảng cách.")]
    [Range(
        typeof(decimal),
        "0.01",
        "1000000",
        ErrorMessage = "Khoảng cách phải lớn hơn 0 và không vượt quá 1.000.000 km.")]
    public decimal? DistanceKilometers { get; set; }

    [Display(Name = "Thời gian dự kiến (giờ)")]
    [Required(ErrorMessage = "Vui lòng nhập thời gian dự kiến.")]
    [Range(
        typeof(decimal),
        "0.01",
        "10000",
        ErrorMessage = "Thời gian phải lớn hơn 0 và không vượt quá 10.000 giờ.")]
    public decimal? EstimatedDurationHours { get; set; }

    [Display(Name = "Chi phí dự kiến (VNĐ)")]
    [Required(ErrorMessage = "Vui lòng nhập chi phí dự kiến.")]
    [Range(
        typeof(decimal),
        "0",
        "1000000000000000",
        ErrorMessage = "Chi phí phải từ 0 đến 1.000.000.000.000.000 VNĐ.")]
    public decimal? EstimatedCost { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!string.IsNullOrWhiteSpace(Origin) &&
            !string.IsNullOrWhiteSpace(Destination) &&
            string.Equals(
                Origin.Trim(),
                Destination.Trim(),
                StringComparison.OrdinalIgnoreCase))
        {
            yield return new ValidationResult(
                "Điểm đến phải khác điểm đi.",
                [nameof(Destination)]);
        }
    }
}
