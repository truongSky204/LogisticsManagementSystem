using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using TransportLogisticsManagement.Enums;
using TransportLogisticsManagement.Repositories.Reports;
using TransportLogisticsManagement.ViewModels.Reports;

namespace TransportLogisticsManagement.Services.Reports;

public sealed class ReportService(IReportRepository reportRepository) : IReportService
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);

    static ReportService()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Task<ReportViewModel> GetReportAsync(
        ReportQueryViewModel query,
        CancellationToken cancellationToken = default) =>
        BuildReportAsync(query, cancellationToken);

    public async Task<ReportFileResult> ExportExcelAsync(
        ReportQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(query, cancellationToken);
        if (!string.IsNullOrWhiteSpace(report.DateRangeError))
        {
            return ReportFileResult.Failure(report.DateRangeError);
        }

        using var workbook = new XLWorkbook();
        BuildSummaryWorksheet(workbook, report);
        BuildPerformanceWorksheet(workbook, report);
        BuildDebtWorksheet(workbook, report);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return ReportFileResult.Success(
            stream.ToArray(),
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            BuildFileName("xlsx", report));
    }

    public async Task<ReportFileResult> ExportPdfAsync(
        ReportQueryViewModel query,
        CancellationToken cancellationToken = default)
    {
        var report = await BuildReportAsync(query, cancellationToken);
        if (!string.IsNullOrWhiteSpace(report.DateRangeError))
        {
            return ReportFileResult.Failure(report.DateRangeError);
        }

        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(28);
                page.DefaultTextStyle(text => text.FontSize(9));
                page.Header().Column(column =>
                {
                    column.Item().Text("HỆ THỐNG QUẢN LÝ VẬN TẢI VÀ LOGISTICS")
                        .FontColor(Colors.Blue.Darken2)
                        .SemiBold();
                    column.Item().Text("BÁO CÁO TỔNG HỢP")
                        .FontSize(19)
                        .Bold();
                    column.Item().Text(
                        $"Kỳ báo cáo: {report.DateFrom:dd/MM/yyyy} - {report.DateTo:dd/MM/yyyy}")
                        .FontColor(Colors.Grey.Darken1);
                });
                page.Content().PaddingVertical(14).Column(column =>
                {
                    column.Spacing(12);
                    column.Item().Element(container => BuildPdfSummary(container, report));
                    column.Item().Element(container => BuildPdfFinancialTable(container, report));
                    column.Item().Element(container => BuildPdfPerformanceTable(
                        container,
                        "Hiệu suất phương tiện",
                        report.VehiclePerformance));
                    column.Item().Element(container => BuildPdfPerformanceTable(
                        container,
                        "Hiệu suất tài xế",
                        report.DriverPerformance));
                    column.Item().Element(container => BuildPdfDebtTable(container, report));
                });
                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Trang ");
                    text.CurrentPageNumber();
                    text.Span(" / ");
                    text.TotalPages();
                });
            });
        });

        return ReportFileResult.Success(
            document.GeneratePdf(),
            "application/pdf",
            BuildFileName("pdf", report));
    }

    private async Task<ReportViewModel> BuildReportAsync(
        ReportQueryViewModel query,
        CancellationToken cancellationToken)
    {
        var today = DateTimeOffset.UtcNow.ToOffset(VietnamOffset).Date;
        var dateTo = query.DateTo?.Date ?? today;
        var dateFrom = query.DateFrom?.Date ??
                       new DateTime(dateTo.Year, dateTo.Month, 1).AddMonths(-5);

        if (dateFrom > dateTo)
        {
            return new ReportViewModel
            {
                DateFrom = dateFrom,
                DateTo = dateTo,
                GeneratedAt = DateTimeOffset.UtcNow,
                DateRangeError = "Ngày bắt đầu không được lớn hơn ngày kết thúc."
            };
        }

        var utcFrom = ToUtcStartOfDay(dateFrom);
        var utcToExclusive = ToUtcStartOfDay(dateTo.AddDays(1));
        var snapshot = await reportRepository.GetSnapshotAsync(
            dateFrom,
            dateTo,
            utcFrom,
            utcToExclusive,
            cancellationToken);

        var revenuePayments = snapshot.Payments
            .Where(payment => payment.Status != PaymentStatus.Unpaid)
            .ToList();
        var costs = BuildCostEntries(snapshot);
        var activeOrders = snapshot.Orders
            .Where(order => order.Status != TransportOrderStatus.Cancelled)
            .ToList();
        var outstandingOrders = activeOrders
            .Where(order => order.PaymentStatus != PaymentStatus.Paid)
            .ToList();
        var vehiclePerformance = BuildVehiclePerformance(snapshot.Trips);
        var driverPerformance = BuildDriverPerformance(snapshot.Trips);

        return new ReportViewModel
        {
            DateFrom = dateFrom,
            DateTo = dateTo,
            GeneratedAt = DateTimeOffset.UtcNow,
            TotalRevenue = revenuePayments.Sum(payment => payment.Amount),
            TotalOperatingCost = costs.Sum(cost => cost.Amount),
            CompletedTripCount = snapshot.Trips.Count(
                trip => trip.Status == TripStatus.Completed),
            PerformingDriverCount = snapshot.Trips
                .Where(trip => trip.Status == TripStatus.Completed)
                .Select(trip => trip.DriverId)
                .Distinct()
                .Count(),
            OutstandingOrderCount = outstandingOrders.Count,
            FinancialTrend = BuildFinancialTrend(
                dateFrom,
                dateTo,
                revenuePayments,
                costs),
            ExpenseBreakdown = BuildExpenseBreakdown(snapshot),
            VehiclePerformance = vehiclePerformance,
            DriverPerformance = driverPerformance,
            PaymentStatusBreakdown = BuildPaymentStatusBreakdown(activeOrders),
            CustomerDebts = BuildCustomerDebts(
                outstandingOrders,
                snapshot.Payments)
        };
    }

    private static IReadOnlyList<CostEntry> BuildCostEntries(
        ReportDataSnapshot snapshot)
    {
        var entries = new List<CostEntry>(
            snapshot.Expenses.Count +
            snapshot.FuelTransactions.Count +
            snapshot.MaintenanceRecords.Count);
        entries.AddRange(snapshot.Expenses.Select(expense => new CostEntry(
            expense.RecordedAt.ToOffset(VietnamOffset).Date,
            expense.Amount)));
        entries.AddRange(snapshot.FuelTransactions.Select(transaction => new CostEntry(
            transaction.RecordedAt.ToOffset(VietnamOffset).Date,
            transaction.Amount)));
        entries.AddRange(snapshot.MaintenanceRecords.Select(record => new CostEntry(
            record.MaintenanceDate.Date,
            record.Amount)));
        return entries;
    }

    private static IReadOnlyList<ReportFinancialPointViewModel> BuildFinancialTrend(
        DateTime dateFrom,
        DateTime dateTo,
        IReadOnlyCollection<ReportPaymentRecord> revenuePayments,
        IReadOnlyCollection<CostEntry> costs)
    {
        var revenueByMonth = revenuePayments
            .GroupBy(payment => GetMonthKey(payment.PaymentDate))
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));
        var costsByMonth = costs
            .GroupBy(cost => GetMonthKey(cost.Date))
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));
        var firstMonth = new DateTime(dateFrom.Year, dateFrom.Month, 1);
        var lastMonth = new DateTime(dateTo.Year, dateTo.Month, 1);
        var points = new List<ReportFinancialPointViewModel>();

        for (var month = firstMonth; month <= lastMonth; month = month.AddMonths(1))
        {
            var key = GetMonthKey(month);
            points.Add(new ReportFinancialPointViewModel
            {
                Label = $"T{month.Month:D2}/{month.Year}",
                Revenue = revenueByMonth.GetValueOrDefault(key),
                Cost = costsByMonth.GetValueOrDefault(key)
            });
        }

        return points;
    }

    private static IReadOnlyList<ReportChartPointViewModel> BuildExpenseBreakdown(
        ReportDataSnapshot snapshot) =>
    [
        new()
        {
            Label = "Chi phí ghi nhận",
            Value = snapshot.Expenses.Sum(expense => expense.Amount)
        },
        new()
        {
            Label = "Giao dịch nhiên liệu",
            Value = snapshot.FuelTransactions.Sum(transaction => transaction.Amount)
        },
        new()
        {
            Label = "Hồ sơ bảo trì",
            Value = snapshot.MaintenanceRecords.Sum(record => record.Amount)
        }
    ];

    private static IReadOnlyList<ReportPerformanceItemViewModel> BuildVehiclePerformance(
        IEnumerable<ReportTripRecord> trips) =>
        trips.GroupBy(trip => new
            {
                trip.VehicleId,
                trip.VehicleCode,
                trip.LicensePlate
            })
            .Select(group => MapPerformance(
                group.Key.VehicleCode,
                group.Key.LicensePlate,
                group))
            .OrderByDescending(item => item.CompletedTripCount)
            .ThenByDescending(item => item.DistanceKilometers)
            .ThenBy(item => item.Code)
            .Take(10)
            .ToList();

    private static IReadOnlyList<ReportPerformanceItemViewModel> BuildDriverPerformance(
        IEnumerable<ReportTripRecord> trips) =>
        trips.GroupBy(trip => new
            {
                trip.DriverId,
                trip.DriverCode,
                trip.DriverName
            })
            .Select(group => MapPerformance(
                group.Key.DriverCode,
                group.Key.DriverName,
                group))
            .OrderByDescending(item => item.CompletedTripCount)
            .ThenByDescending(item => item.DistanceKilometers)
            .ThenBy(item => item.Code)
            .Take(10)
            .ToList();

    private static ReportPerformanceItemViewModel MapPerformance(
        string code,
        string name,
        IEnumerable<ReportTripRecord> trips)
    {
        var tripList = trips.ToList();
        var completedCount = tripList.Count(trip => trip.Status == TripStatus.Completed);
        return new ReportPerformanceItemViewModel
        {
            Code = code,
            Name = name,
            TripCount = tripList.Count,
            CompletedTripCount = completedCount,
            CompletionRate = tripList.Count == 0
                ? 0
                : Math.Round(completedCount * 100m / tripList.Count, 1),
            DistanceKilometers = tripList
                .Where(trip => trip.Status != TripStatus.Cancelled)
                .Sum(trip => trip.DistanceKilometers)
        };
    }

    private static IReadOnlyList<ReportChartPointViewModel> BuildPaymentStatusBreakdown(
        IReadOnlyCollection<ReportOrderRecord> orders) =>
    [
        new()
        {
            Label = "Chưa thanh toán",
            Value = orders.Count(order => order.PaymentStatus == PaymentStatus.Unpaid)
        },
        new()
        {
            Label = "Thanh toán một phần",
            Value = orders.Count(order => order.PaymentStatus == PaymentStatus.PartiallyPaid)
        },
        new()
        {
            Label = "Đã thanh toán",
            Value = orders.Count(order => order.PaymentStatus == PaymentStatus.Paid)
        }
    ];

    private static IReadOnlyList<ReportDebtItemViewModel> BuildCustomerDebts(
        IEnumerable<ReportOrderRecord> outstandingOrders,
        IEnumerable<ReportPaymentRecord> payments)
    {
        var recordedPaymentsByOrder = payments
            .Where(payment => payment.Status != PaymentStatus.Unpaid)
            .GroupBy(payment => payment.TransportOrderId)
            .ToDictionary(group => group.Key, group => group.Sum(item => item.Amount));

        return outstandingOrders
            .GroupBy(order => new
            {
                order.CustomerId,
                order.CustomerCode,
                order.CustomerName
            })
            .Select(group => new ReportDebtItemViewModel
            {
                CustomerCode = group.Key.CustomerCode,
                CustomerName = group.Key.CustomerName,
                UnpaidOrderCount = group.Count(
                    order => order.PaymentStatus == PaymentStatus.Unpaid),
                PartiallyPaidOrderCount = group.Count(
                    order => order.PaymentStatus == PaymentStatus.PartiallyPaid),
                RecordedPaymentAmount = group.Sum(order =>
                    recordedPaymentsByOrder.GetValueOrDefault(order.TransportOrderId))
            })
            .OrderByDescending(item => item.OutstandingOrderCount)
            .ThenBy(item => item.CustomerCode)
            .ToList();
    }

    private static void BuildSummaryWorksheet(XLWorkbook workbook, ReportViewModel report)
    {
        var sheet = workbook.Worksheets.Add("Tổng quan");
        sheet.Cell("A1").Value = "BÁO CÁO TỔNG HỢP VẬN TẢI VÀ LOGISTICS";
        sheet.Range("A1:D1").Merge().Style
            .Font.SetBold()
            .Font.SetFontSize(16)
            .Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#183153"));
        sheet.Cell("A2").Value = "Kỳ báo cáo";
        sheet.Cell("B2").Value = $"{report.DateFrom:dd/MM/yyyy} - {report.DateTo:dd/MM/yyyy}";
        sheet.Cell("A4").Value = "Chỉ tiêu";
        sheet.Cell("B4").Value = "Giá trị";
        WriteMetric(sheet, 5, "Doanh thu", report.TotalRevenue, isCurrency: true);
        WriteMetric(sheet, 6, "Chi phí vận hành", report.TotalOperatingCost, isCurrency: true);
        WriteMetric(sheet, 7, "Kết quả thuần", report.NetResult, isCurrency: true);
        WriteMetric(sheet, 8, "Chuyến hoàn thành", report.CompletedTripCount);
        WriteMetric(sheet, 9, "Tài xế có chuyến hoàn thành", report.PerformingDriverCount);
        WriteMetric(sheet, 10, "Đơn còn công nợ", report.OutstandingOrderCount);

        sheet.Cell("A12").Value = "Tháng";
        sheet.Cell("B12").Value = "Doanh thu";
        sheet.Cell("C12").Value = "Chi phí";
        sheet.Cell("D12").Value = "Kết quả thuần";
        StyleExcelHeader(sheet.Range("A12:D12"));
        var row = 13;
        foreach (var point in report.FinancialTrend)
        {
            sheet.Cell(row, 1).Value = point.Label;
            sheet.Cell(row, 2).Value = point.Revenue;
            sheet.Cell(row, 3).Value = point.Cost;
            sheet.Cell(row, 4).Value = point.Revenue - point.Cost;
            sheet.Range(row, 2, row, 4).Style.NumberFormat.Format = "#,##0 \"VNĐ\"";
            row++;
        }

        row += 1;
        sheet.Cell(row, 1).Value = "Nguồn chi phí";
        sheet.Cell(row, 2).Value = "Giá trị";
        StyleExcelHeader(sheet.Range(row, 1, row, 2));
        foreach (var point in report.ExpenseBreakdown)
        {
            row++;
            sheet.Cell(row, 1).Value = point.Label;
            sheet.Cell(row, 2).Value = point.Value;
            sheet.Cell(row, 2).Style.NumberFormat.Format = "#,##0 \"VNĐ\"";
        }

        sheet.SheetView.FreezeRows(2);
        sheet.Columns().AdjustToContents();
        sheet.Column(1).Width = Math.Max(sheet.Column(1).Width, 24);
    }

    private static void BuildPerformanceWorksheet(
        XLWorkbook workbook,
        ReportViewModel report)
    {
        var sheet = workbook.Worksheets.Add("Hiệu suất");
        var row = WritePerformanceSection(
            sheet,
            1,
            "HIỆU SUẤT PHƯƠNG TIỆN",
            report.VehiclePerformance);
        WritePerformanceSection(
            sheet,
            row + 2,
            "HIỆU SUẤT TÀI XẾ",
            report.DriverPerformance);
        sheet.Columns().AdjustToContents();
    }

    private static int WritePerformanceSection(
        IXLWorksheet sheet,
        int startRow,
        string title,
        IReadOnlyList<ReportPerformanceItemViewModel> items)
    {
        sheet.Cell(startRow, 1).Value = title;
        sheet.Range(startRow, 1, startRow, 6).Merge().Style
            .Font.SetBold()
            .Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#183153"));
        var headerRow = startRow + 1;
        var headers = new[]
        {
            "Mã", "Tên / Biển số", "Số chuyến", "Hoàn thành", "Tỷ lệ", "Quãng đường (km)"
        };
        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(headerRow, column + 1).Value = headers[column];
        }

        StyleExcelHeader(sheet.Range(headerRow, 1, headerRow, headers.Length));
        var row = headerRow;
        foreach (var item in items)
        {
            row++;
            sheet.Cell(row, 1).Value = item.Code;
            sheet.Cell(row, 2).Value = item.Name;
            sheet.Cell(row, 3).Value = item.TripCount;
            sheet.Cell(row, 4).Value = item.CompletedTripCount;
            sheet.Cell(row, 5).Value = item.CompletionRate / 100m;
            sheet.Cell(row, 5).Style.NumberFormat.Format = "0.0%";
            sheet.Cell(row, 6).Value = item.DistanceKilometers;
            sheet.Cell(row, 6).Style.NumberFormat.Format = "#,##0.##";
        }

        return row;
    }

    private static void BuildDebtWorksheet(XLWorkbook workbook, ReportViewModel report)
    {
        var sheet = workbook.Worksheets.Add("Công nợ");
        sheet.Cell("A1").Value = "THEO DÕI CÔNG NỢ KHÁCH HÀNG";
        sheet.Range("A1:E1").Merge().Style
            .Font.SetBold()
            .Font.SetFontColor(XLColor.White)
            .Fill.SetBackgroundColor(XLColor.FromHtml("#183153"));
        var headers = new[]
        {
            "Mã khách hàng", "Khách hàng", "Chưa thanh toán", "Thanh toán một phần", "Đã ghi nhận"
        };
        for (var column = 0; column < headers.Length; column++)
        {
            sheet.Cell(2, column + 1).Value = headers[column];
        }

        StyleExcelHeader(sheet.Range(2, 1, 2, headers.Length));
        var row = 2;
        foreach (var debt in report.CustomerDebts)
        {
            row++;
            sheet.Cell(row, 1).Value = debt.CustomerCode;
            sheet.Cell(row, 2).Value = debt.CustomerName;
            sheet.Cell(row, 3).Value = debt.UnpaidOrderCount;
            sheet.Cell(row, 4).Value = debt.PartiallyPaidOrderCount;
            sheet.Cell(row, 5).Value = debt.RecordedPaymentAmount;
            sheet.Cell(row, 5).Style.NumberFormat.Format = "#,##0 \"VNĐ\"";
        }

        sheet.Columns().AdjustToContents();
    }

    private static void WriteMetric(
        IXLWorksheet sheet,
        int row,
        string label,
        decimal value,
        bool isCurrency = false)
    {
        sheet.Cell(row, 1).Value = label;
        sheet.Cell(row, 2).Value = value;
        if (isCurrency)
        {
            sheet.Cell(row, 2).Style.NumberFormat.Format = "#,##0 \"VNĐ\"";
        }
    }

    private static void StyleExcelHeader(IXLRange range)
    {
        range.Style.Font.SetBold();
        range.Style.Fill.SetBackgroundColor(XLColor.FromHtml("#DCE8F8"));
        range.Style.Border.BottomBorder = XLBorderStyleValues.Thin;
    }

    private static void BuildPdfSummary(IContainer container, ReportViewModel report)
    {
        container.Column(column =>
        {
            column.Item().Text("Tổng quan").FontSize(13).SemiBold();
            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });
                AddPdfMetric(table, "Doanh thu", FormatCurrency(report.TotalRevenue));
                AddPdfMetric(table, "Chi phí", FormatCurrency(report.TotalOperatingCost));
                AddPdfMetric(table, "Kết quả thuần", FormatCurrency(report.NetResult));
                AddPdfMetric(table, "Chuyến hoàn thành", report.CompletedTripCount.ToString());
                AddPdfMetric(table, "Tài xế hiệu suất", report.PerformingDriverCount.ToString());
                AddPdfMetric(table, "Đơn còn công nợ", report.OutstandingOrderCount.ToString());
            });
        });
    }

    private static void AddPdfMetric(TableDescriptor table, string label, string value)
    {
        table.Cell().Element(PdfMetricCell).Column(column =>
        {
            column.Item().Text(label).FontColor(Colors.Grey.Darken1);
            column.Item().Text(value).FontSize(11).SemiBold();
        });
    }

    private static void BuildPdfFinancialTable(
        IContainer container,
        ReportViewModel report)
    {
        container.Column(column =>
        {
            column.Item().Text("Doanh thu và chi phí theo tháng")
                .FontSize(13)
                .SemiBold();
            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });
                AddPdfHeader(table, "Tháng", "Doanh thu", "Chi phí", "Kết quả thuần");
                foreach (var point in report.FinancialTrend)
                {
                    AddPdfRow(
                        table,
                        point.Label,
                        FormatCurrency(point.Revenue),
                        FormatCurrency(point.Cost),
                        FormatCurrency(point.Revenue - point.Cost));
                }
            });
        });
    }

    private static void BuildPdfPerformanceTable(
        IContainer container,
        string title,
        IReadOnlyList<ReportPerformanceItemViewModel> items)
    {
        container.Column(column =>
        {
            column.Item().Text(title).FontSize(13).SemiBold();
            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(1.1f);
                    columns.RelativeColumn(2.2f);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });
                AddPdfHeader(table, "Mã", "Tên / Biển số", "Chuyến", "Hoàn thành", "Tỷ lệ");
                foreach (var item in items)
                {
                    AddPdfRow(
                        table,
                        item.Code,
                        item.Name,
                        item.TripCount.ToString(),
                        item.CompletedTripCount.ToString(),
                        $"{item.CompletionRate:N1}%");
                }
            });
        });
    }

    private static void BuildPdfDebtTable(IContainer container, ReportViewModel report)
    {
        container.Column(column =>
        {
            column.Item().Text("Công nợ khách hàng").FontSize(13).SemiBold();
            column.Item().Text(
                    "Công nợ được thể hiện theo số đơn vì đơn vận chuyển chưa có tổng giá trị.")
                .FontSize(8)
                .FontColor(Colors.Grey.Darken1);
            column.Item().PaddingTop(5).Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn();
                    columns.RelativeColumn(2.2f);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn(1.4f);
                });
                AddPdfHeader(
                    table,
                    "Mã KH",
                    "Khách hàng",
                    "Chưa TT",
                    "Một phần",
                    "Đã ghi nhận");
                foreach (var debt in report.CustomerDebts)
                {
                    AddPdfRow(
                        table,
                        debt.CustomerCode,
                        debt.CustomerName,
                        debt.UnpaidOrderCount.ToString(),
                        debt.PartiallyPaidOrderCount.ToString(),
                        FormatCurrency(debt.RecordedPaymentAmount));
                }
            });
        });
    }

    private static void AddPdfHeader(TableDescriptor table, params string[] values)
    {
        foreach (var value in values)
        {
            table.Cell().Element(PdfHeaderCell).Text(value).SemiBold();
        }
    }

    private static void AddPdfRow(TableDescriptor table, params string[] values)
    {
        foreach (var value in values)
        {
            table.Cell().Element(PdfBodyCell).Text(value);
        }
    }

    private static IContainer PdfHeaderCell(IContainer container) =>
        container.Background(Colors.Blue.Lighten4).Padding(5);

    private static IContainer PdfBodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(5);

    private static IContainer PdfMetricCell(IContainer container) =>
        container.Border(1).BorderColor(Colors.Grey.Lighten2).Padding(7);

    private static string BuildFileName(string extension, ReportViewModel report) =>
        $"bao-cao-{report.DateFrom:yyyyMMdd}-{report.DateTo:yyyyMMdd}.{extension}";

    private static string FormatCurrency(decimal value) => $"{value:N0} VNĐ";

    private static int GetMonthKey(DateTime date) => date.Year * 100 + date.Month;

    private static DateTimeOffset ToUtcStartOfDay(DateTime date) =>
        new DateTimeOffset(date.Date, VietnamOffset).ToUniversalTime();

    private sealed record CostEntry(DateTime Date, decimal Amount);
}
