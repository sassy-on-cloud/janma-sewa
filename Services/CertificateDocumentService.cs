using JanmaSewa.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QRCoder;

namespace JanmaSewa.Services;

public class CertificateDocumentService
{
    private const string Disclaimer = "DEMO CERTIFICATE — EDUCATIONAL PROJECT — NOT A LEGAL DOCUMENT";

    public byte[] GeneratePdf(Certificate certificate, string verificationUrl)
    {
        var application = certificate.BirthApplication;
        using var qrGenerator = new QRCodeGenerator();
        using var qrData = qrGenerator.CreateQrCode(verificationUrl, QRCodeGenerator.ECCLevel.Q);
        using var qrCode = new PngByteQRCode(qrData);
        var qrImage = qrCode.GetGraphic(8);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(24);
                page.PageColor(Colors.White);
                page.DefaultTextStyle(style => style.FontSize(10).FontColor(Colors.Grey.Darken4));
                page.Content().Border(3).BorderColor(Colors.Blue.Darken4).Padding(10)
                    .Border(1).BorderColor(Colors.Red.Darken2).Padding(18)
                    .Column(column =>
                    {
                        column.Spacing(10);
                        column.Item().AlignCenter().Text("JANMA SEWA").Bold().FontSize(13).FontColor(Colors.Blue.Darken4);
                        column.Item().AlignCenter().Text("BIRTH REGISTRATION CERTIFICATE").Bold().FontSize(19).FontColor(Colors.Blue.Darken4);
                        column.Item().AlignCenter().Text("Educational demonstration record").FontSize(10).FontColor(Colors.Grey.Darken2);
                        column.Item().AlignCenter().Background(Colors.Red.Lighten4).Padding(7)
                            .Text(Disclaimer).Bold().FontSize(11).FontColor(Colors.Red.Darken3);

                        column.Item().PaddingTop(4).Row(row =>
                        {
                            row.RelativeItem().Text($"Certificate number: {certificate.CertificateNumber}").Bold();
                            if (certificate.Status == CertificateStatus.Revoked)
                            {
                                row.AutoItem().Text("REVOKED").Bold().FontColor(Colors.Red.Darken2);
                            }
                        });

                        column.Item().BorderBottom(1).BorderColor(Colors.Grey.Lighten1).PaddingBottom(8)
                            .Text("The following fictional information is presented for educational demonstration only.")
                            .Italic().FontColor(Colors.Grey.Darken2);

                        AddField(column, "Child's full name", application.ChildFullName);
                        AddField(column, "Date of birth", application.DateOfBirth.ToString("d MMMM yyyy"));
                        AddField(column, "Gender", application.Gender.ToString());
                        AddField(column, "Place of birth", application.PlaceOfBirth);
                        AddField(column, "Father's name", application.FatherFullName);
                        AddField(column, "Mother's name", application.MotherFullName);
                        AddField(column, "Municipality", application.Municipality);
                        AddField(column, "Ward number", application.WardNumber.ToString());
                        AddField(
                            column,
                            "Registration date",
                            (application.SubmittedAtUtc ?? application.CreatedAtUtc).ToLocalTime().ToString("d MMMM yyyy"));
                        AddField(column, "Issuance date", certificate.IssuedAtUtc.ToLocalTime().ToString("d MMMM yyyy"));
                        AddField(column, "Issuing authority", certificate.IssuingAuthorityDesignation);

                        if (!string.IsNullOrWhiteSpace(certificate.RevocationReason))
                        {
                            column.Item().PaddingTop(5).Text($"Revocation reason: {certificate.RevocationReason}")
                                .FontColor(Colors.Red.Darken2);
                        }

                        column.Item().PaddingTop(8).Row(row =>
                        {
                            row.RelativeItem().AlignMiddle()
                                .Text("Scan the QR code to check this demonstration record's current status.")
                                .FontColor(Colors.Grey.Darken2);
                            row.ConstantItem(112).Height(112).Image(qrImage).FitArea();
                        });
                        column.Item().AlignCenter().PaddingTop(3).Text(Disclaimer).Bold().FontSize(9).FontColor(Colors.Red.Darken3);
                    });
            });
        }).GeneratePdf();
    }

    private static void AddField(ColumnDescriptor column, string label, string value)
    {
        column.Item().PaddingVertical(3).Row(row =>
        {
            row.RelativeItem(1).Text(label).SemiBold().FontColor(Colors.Grey.Darken2);
            row.RelativeItem(2).Text(value);
        });
    }
}
