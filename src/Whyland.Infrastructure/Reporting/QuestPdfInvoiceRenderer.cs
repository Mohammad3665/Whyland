using System.Globalization;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using Whyland.Application.Common.Abstractions.Reporting;
using Whyland.Application.Common.Reporting;
using Whyland.Shared.Text;

namespace Whyland.Infrastructure.Reporting;

/// <summary>Renders an invoice snapshot with QuestPDF.</summary>
public sealed class QuestPdfInvoiceRenderer : IInvoiceRenderer
{
    /// <summary>The font family the document paints with; both weights are embedded in this assembly.</summary>
    private const string FontFamily = "Vazirmatn";

    private const string Primary = "#ff5a1f";
    private const string Ink = "#111827";
    private const string Muted = "#6b7280";
    private const string Line = "#e5e7eb";
    private const string Panel = "#f8f9fa";

    /// <summary>Jalali month names, indexed from Farvardin.</summary>
    private static readonly string[] PersianMonths =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
    ];

    private static readonly PersianCalendar Persian = new();

    /// <summary>Sets the license and registers the embedded Persian font once per process. QuestPDF refuses to generate a document until a license mode is chosen, and the font manager is process-wide.</summary>
    static QuestPdfInvoiceRenderer() => FontRegistry.EnsureRegistered();

    /// <summary>Renders the invoice to a PDF file.</summary>
    /// <param name="document">The invoice snapshot to render.</param>
    /// <param name="cancellationToken">A token to cancel the rendering.</param>
    /// <returns>The PDF bytes.</returns>
    public Task<byte[]> RenderPdfAsync(InvoiceDocument document, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var pdf = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(1.6f, Unit.Centimetre);
                page.DefaultTextStyle(x => x.FontFamily(FontFamily).FontSize(9.5f).FontColor(Ink).LineHeight(1.5f));
                page.ContentFromRightToLeft();

                page.Header().Element(x => ComposeHeader(x, document));
                page.Content().PaddingVertical(14).Element(x => ComposeBody(x, document));
                page.Footer().Element(x => ComposeFooter(x, document));
            });
        }).GeneratePdf();

        return Task.FromResult(pdf);
    }

    #region Page sections

    /// <summary>Paints the brand, the document title and the invoice identity.</summary>
    /// <param name="container">The header slot.</param>
    /// <param name="invoice">The invoice being rendered.</param>
    private static void ComposeHeader(IContainer container, InvoiceDocument invoice)
    {
        container.Column(column =>
        {
            column.Item().Row(row =>
            {
                row.RelativeItem().Column(title =>
                {
                    title.Item().Text("فاکتور فروش دوره").FontSize(17).SemiBold();
                    title.Item().PaddingTop(3).Text(invoice.BrandName).FontSize(10).FontColor(Primary);
                });

                row.ConstantItem(190).Column(identity =>
                {
                    identity.Item().AlignLeft().ContentFromLeftToRight()
                        .Text(invoice.InvoiceNumber).FontSize(11).SemiBold();

                    identity.Item().PaddingTop(3).AlignLeft()
                        .Text($"تاریخ صدور: {Jalali(invoice.InvoiceDate)}").FontSize(9).FontColor(Muted);

                    identity.Item().PaddingTop(3).AlignLeft()
                        .Text($"وضعیت: {StatusLabel(invoice.PaymentStatus)}").FontSize(9).FontColor(Muted);
                });
            });

            // The rule closes the header and matches the orange accent of the site.
            column.Item().PaddingTop(12).Height(2).Background(Primary);
        });
    }

    /// <summary>Paints the parties, the line table and the totals.</summary>
    /// <param name="container">The content slot.</param>
    /// <param name="invoice">The invoice being rendered.</param>
    private static void ComposeBody(IContainer container, InvoiceDocument invoice)
    {
        container.Column(column =>
        {
            column.Spacing(14);

            column.Item().Row(row =>
            {
                row.RelativeItem().Element(x => PartyCard(x, "اطلاعات مشتری",
                [
                    ("نام و نام خانوادگی", OrDash(invoice.CustomerName)),
                    ("شماره تماس", OrDash(invoice.CustomerPhone)),
                    ("ایمیل", OrDash(invoice.CustomerEmail)),
                ]));

                row.ConstantItem(14);

                row.RelativeItem().Element(x => PartyCard(x, "اطلاعات سفارش",
                [
                    ("شماره سفارش", invoice.OrderId.ToString("N")[..8]),
                    ("روش پرداخت", invoice.PaymentMethod is int method ? GatewayLabel(method) : "—"),
                    ("شماره پیگیری", OrDash(invoice.TrackingNumber)),
                ]));
            });

            column.Item().Element(x => ComposeItems(x, invoice));
            column.Item().AlignLeft().Width(250).Element(x => ComposeTotals(x, invoice));
        });
    }

    /// <summary>Paints one labelled box of invoice facts.</summary>
    /// <param name="container">The box slot.</param>
    /// <param name="title">The box heading.</param>
    /// <param name="rows">Label/value pairs, in display order.</param>
    private static void PartyCard(IContainer container, string title, (string Label, string Value)[] rows)
    {
        container.Border(1).BorderColor(Line).Padding(11).Column(column =>
        {
            column.Spacing(6);
            column.Item().Text(title).FontSize(10).SemiBold();

            foreach (var (label, value) in rows)
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Text(label).FontColor(Muted);
                    row.ConstantItem(150).AlignLeft().Text(value).SemiBold();
                });
            }
        });
    }

    /// <summary>Paints the invoiced lines, keeping the stored prices untouched.</summary>
    /// <param name="container">The table slot.</param>
    /// <param name="invoice">The invoice being rendered.</param>
    private static void ComposeItems(IContainer container, InvoiceDocument invoice)
    {
        container.Column(column =>
        {
            column.Spacing(6);
            column.Item().Text("آیتم‌های فاکتور").FontSize(10).SemiBold();

            column.Item().Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(4);
                    columns.RelativeColumn(1);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                    columns.RelativeColumn(2);
                });

                table.Header(header =>
                {
                    header.Cell().Element(HeaderCell).Text("نام دوره");
                    header.Cell().Element(HeaderCell).AlignCenter().Text("تعداد");
                    header.Cell().Element(HeaderCell).AlignCenter().Text("قیمت واحد");
                    header.Cell().Element(HeaderCell).AlignCenter().Text("تخفیف");
                    header.Cell().Element(HeaderCell).AlignCenter().Text("قیمت کل");
                });

                foreach (var line in invoice.Items)
                {
                    table.Cell().Element(BodyCell).Text(line.ProductName);
                    table.Cell().Element(BodyCell).AlignCenter().Text(Count(line.Quantity));
                    table.Cell().Element(BodyCell).AlignCenter().Text(Toman(line.UnitPrice));
                    table.Cell().Element(BodyCell).AlignCenter().Text(Toman(line.Discount));
                    table.Cell().Element(BodyCell).AlignCenter().Text(Toman(line.TotalPrice)).SemiBold();
                }
            });
        });
    }

    /// <summary>Paints the money summary, ending with the payable amount.</summary>
    /// <param name="container">The totals slot.</param>
    /// <param name="invoice">The invoice being rendered.</param>
    private static void ComposeTotals(IContainer container, InvoiceDocument invoice)
    {
        container.Column(column =>
        {
            column.Spacing(5);

            TotalRow(column, "جمع کل دوره‌ها", Toman(invoice.Subtotal));

            if (invoice.Discount > 0)
                TotalRow(column, "تخفیف", $"−{Toman(invoice.Discount)}");

            if (invoice.CouponDiscount > 0)
            {
                var label = string.IsNullOrWhiteSpace(invoice.CouponCode)
                    ? "تخفیف کوپن"
                    : $"کد تخفیف ({invoice.CouponCode})";

                TotalRow(column, label, $"−{Toman(invoice.CouponDiscount)}");
            }

            if (invoice.Tax > 0)
                TotalRow(column, "مالیات", Toman(invoice.Tax));

            column.Item().PaddingTop(4).BorderTop(1).BorderColor(Line).PaddingTop(7).Row(row =>
            {
                row.RelativeItem().Text("مبلغ نهایی").FontSize(11).SemiBold();
                row.ConstantItem(140).AlignLeft().Text(Toman(invoice.FinalAmount)).FontSize(11).SemiBold();
            });
        });
    }

    /// <summary>Appends one label/amount pair to the totals block.</summary>
    /// <param name="column">The totals column.</param>
    /// <param name="label">The row label.</param>
    /// <param name="amount">The already formatted amount.</param>
    private static void TotalRow(ColumnDescriptor column, string label, string amount)
    {
        column.Item().Row(row =>
        {
            row.RelativeItem().Text(label).FontColor(Muted);
            row.ConstantItem(140).AlignLeft().Text(amount);
        });
    }

    /// <summary>Paints the footer note and the page number.</summary>
    /// <param name="container">The footer slot.</param>
    /// <param name="invoice">The invoice being rendered.</param>
    private static void ComposeFooter(IContainer container, InvoiceDocument invoice)
    {
        container.BorderTop(1).BorderColor(Line).PaddingTop(6).Row(row =>
        {
            row.RelativeItem().Text($"این فاکتور به‌صورت خودکار توسط {invoice.BrandName} صادر شده است.")
                .FontSize(8).FontColor(Muted);

            row.ConstantItem(80).AlignLeft().Text(text =>
            {
                text.DefaultTextStyle(x => x.FontSize(8).FontColor(Muted));
                text.CurrentPageNumber();
                text.Span(" / ");
                text.TotalPages();
            });
        });
    }

    #endregion

    #region Cell styles and formatting

    /// <summary>The grey header row of the line table.</summary>
    /// <param name="container">The header cell.</param>
    /// <returns>The container composing the header row.</returns>
    private static IContainer HeaderCell(IContainer container) =>
        container.Background(Panel).PaddingVertical(7).PaddingHorizontal(6);

    /// <summary>One body cell, separated from the next row by a hairline.</summary>
    /// <param name="container">The body cell.</param>
    /// <returns>The container composing one body cell.</returns>
    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Line).PaddingVertical(7).PaddingHorizontal(6);

    /// <summary>Formats an amount with a thousands separator and Persian digits, e.g. <c>۲۹,۰۰۰ تومان</c>.</summary>
    /// <param name="amount">Amount in tomans.</param>
    /// <returns>The amount written with Persian digits and a thousands separator.</returns>
    private static string Toman(decimal amount) =>
        $"{Digits.ToPersian(decimal.Truncate(amount).ToString("N0", CultureInfo.InvariantCulture))} تومان";

    /// <summary>Formats a plain count with Persian digits.</summary>
    /// <param name="value">Any whole number.</param>
    /// <returns>The count written with Persian digits.</returns>
    private static string Count(int value) =>
        Digits.ToPersian(value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Formats a UTC instant as a Jalali date, e.g. <c>۱۲ شهریور ۱۴۰۴</c>.</summary>
    /// <param name="value">The instant as stored (UTC).</param>
    /// <returns>The instant written as a Jalali date.</returns>
    private static string Jalali(DateTime value)
    {
        var utc = DateTime.SpecifyKind(value, DateTimeKind.Utc);
        var year = Digits.ToPersian(Persian.GetYear(utc).ToString(CultureInfo.InvariantCulture));
        var day = Digits.ToPersian(Persian.GetDayOfMonth(utc).ToString(CultureInfo.InvariantCulture));

        return $"{day} {PersianMonths[Persian.GetMonth(utc) - 1]} {year}";
    }

    /// <summary>Substitutes a dash for a snapshot value the invoice does not have.</summary>
    /// <param name="value">The stored text, when there is one.</param>
    /// <returns>The value, or a dash when the snapshot has none.</returns>
    private static string OrDash(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "—" : value;

    /// <summary>Persian label of the gateway a payment went through.</summary>
    /// <param name="method">The stored <see cref="PaymentMethod"/> value.</param>
    /// <returns>The Persian label of the gateway.</returns>
    private static string GatewayLabel(int method) => (PaymentMethod)method switch
    {
        PaymentMethod.ZarinPal => "زرین‌پال",
        PaymentMethod.SnappPay => "اسنپ‌پی",
        _ => "درگاه بانکی",
    };

    /// <summary>Invoice wording of a payment state.</summary>
    /// <param name="status">The stored <see cref="PaymentStatus"/> value.</param>
    /// <returns>The invoice wording of the payment state.</returns>
    private static string StatusLabel(int status) => (PaymentStatus)status switch
    {
        PaymentStatus.Successful => "پرداخت شده",
        PaymentStatus.Failed => "ناموفق",
        PaymentStatus.Cancelled => "لغو شده",
        _ => "در انتظار پرداخت",
    };

    #endregion

    /// <summary>Registers the license mode and the embedded Vazirmatn weights once for the whole process.</summary>
    private static class FontRegistry
    {
        private static readonly object Gate = new();
        private static bool _registered;

        /// <summary>Registers the fonts on first use; later calls return immediately.</summary>
        /// <exception cref="InvalidOperationException">Thrown when the operation is not valid in the current state.</exception>
        public static void EnsureRegistered()
        {
            lock (Gate)
            {
                if (_registered)
                    return;

                QuestPDF.Settings.License = LicenseType.Community;

                var assembly = typeof(QuestPdfInvoiceRenderer).Assembly;

                foreach (var name in new[]
                {
                    "Whyland.Infrastructure.Reporting.Fonts.Vazirmatn-Regular.ttf",
                    "Whyland.Infrastructure.Reporting.Fonts.Vazirmatn-Bold.ttf",
                })
                {
                    using var stream = assembly.GetManifestResourceStream(name)
                        ?? throw new InvalidOperationException($"The embedded invoice font '{name}' is missing.");

                    FontManager.RegisterFontFromStream(stream);
                }

                _registered = true;
            }
        }
    }
}
