using System.Globalization;
using DormHub.Application.Billing;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace DormHub.Infrastructure.Pdf;

/// <summary>
/// Builds the PDF receipt with QuestPDF (dotnet add package QuestPDF).
/// Vietnamese text needs a Unicode font: copy NotoSans-Regular.ttf and NotoSans-Bold.ttf into a "Fonts" folder
/// and mark them "Copy to output directory" in the project file.
/// </summary>
public class ReceiptPdfGenerator : IReceiptPdfGenerator
{
    private static readonly string FontName;

    static ReceiptPdfGenerator()
    {
        QuestPDF.Settings.License = LicenseType.Community;   // free for students and small teams

        FontName = "Arial";
        foreach (var file in new[] { "NotoSans-Regular.ttf", "NotoSans-Bold.ttf" })
        {
            var path = Path.Combine(AppContext.BaseDirectory, "Fonts", file);
            if (!File.Exists(path)) continue;
            using var stream = File.OpenRead(path);
            FontManager.RegisterFont(stream);
            FontName = "Noto Sans";
        }
    }

    public byte[] Generate(ReceiptModel m)
    {
        var document = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A5);
                page.Margin(28);
                page.DefaultTextStyle(x => x.FontFamily(FontName).FontSize(10));

                page.Header().Column(col =>
                {
                    col.Item().AlignCenter().Text("BIÊN LAI THU TIỀN ĐIỆN – NƯỚC").Bold().FontSize(14);
                    col.Item().AlignCenter().Text($"Phòng {m.RoomNumber}  ·  Kỳ {m.BillingMonth}");
                });

                page.Content().PaddingVertical(10).Column(col =>
                {
                    col.Spacing(4);
                    col.Item().Text($"Tiền điện: {Vnd(m.ElectricAmount)}");
                    col.Item().Text($"Tiền nước: {Vnd(m.WaterAmount)}");
                    col.Item().Text($"Phí phạt trễ hạn: {Vnd(m.PenaltyAmount)}");
                    col.Item().Text($"Tổng cộng: {Vnd(m.TotalAmount)}").Bold();
                    col.Item().Text($"Hạn thanh toán: {m.DueDate:dd/MM/yyyy}");

                    col.Item().PaddingTop(8).Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            c.RelativeColumn(3);
                            c.ConstantColumn(36);
                            c.RelativeColumn(2);
                            c.RelativeColumn(2);
                            c.RelativeColumn(2);
                        });

                        table.Header(h =>
                        {
                            h.Cell().Element(HeaderCell).Text("Sinh viên");
                            h.Cell().Element(HeaderCell).Text("Ngày");
                            h.Cell().Element(HeaderCell).AlignRight().Text("Phải nộp");
                            h.Cell().Element(HeaderCell).AlignRight().Text("Phạt");
                            h.Cell().Element(HeaderCell).AlignRight().Text("Đã nộp");
                        });

                        foreach (var line in m.Lines)
                        {
                            table.Cell().Element(BodyCell).Text(line.StudentName);
                            table.Cell().Element(BodyCell).Text(line.DaysStayed.ToString(CultureInfo.InvariantCulture));
                            table.Cell().Element(BodyCell).AlignRight().Text(Vnd(line.ShareAmount));
                            table.Cell().Element(BodyCell).AlignRight().Text(Vnd(line.PenaltyAmount));
                            table.Cell().Element(BodyCell).AlignRight().Text(Vnd(line.PaidAmount));
                        }
                    });
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span($"Số biên lai: {string.Join(", ", m.ReceiptNumbers)}  ·  Xuất lúc {m.GeneratedAt:dd/MM/yyyy HH:mm} (UTC)").FontSize(8);
                });
            });
        });

        return document.GeneratePdf();
    }

    private static IContainer HeaderCell(IContainer container) =>
        container.Background(Colors.Grey.Lighten3).Padding(4).DefaultTextStyle(x => x.Bold());

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Padding(4);

    // Format without culture data: the Alpine runtime image uses invariant globalization.
    private static string Vnd(decimal value) =>
        value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.') + " đ";
}
