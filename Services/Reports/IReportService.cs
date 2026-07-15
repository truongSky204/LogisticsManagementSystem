using TransportLogisticsManagement.ViewModels.Reports;

namespace TransportLogisticsManagement.Services.Reports;

public interface IReportService
{
    Task<ReportViewModel> GetReportAsync(
        ReportQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<ReportFileResult> ExportExcelAsync(
        ReportQueryViewModel query,
        CancellationToken cancellationToken = default);

    Task<ReportFileResult> ExportPdfAsync(
        ReportQueryViewModel query,
        CancellationToken cancellationToken = default);
}

public sealed class ReportFileResult
{
    public bool Succeeded { get; init; }
    public byte[] Content { get; init; } = [];
    public string ContentType { get; init; } = string.Empty;
    public string FileName { get; init; } = string.Empty;
    public string? ErrorMessage { get; init; }

    public static ReportFileResult Success(
        byte[] content,
        string contentType,
        string fileName) => new()
        {
            Succeeded = true,
            Content = content,
            ContentType = contentType,
            FileName = fileName
        };

    public static ReportFileResult Failure(string errorMessage) => new()
    {
        ErrorMessage = errorMessage
    };
}
