using System.ComponentModel.DataAnnotations;

namespace TransportLogisticsManagement.ViewModels.Reports;

public sealed class ReportQueryViewModel
{
    [Display(Name = "Từ ngày")]
    [DataType(DataType.Date)]
    public DateTime? DateFrom { get; set; }

    [Display(Name = "Đến ngày")]
    [DataType(DataType.Date)]
    public DateTime? DateTo { get; set; }
}
