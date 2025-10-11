using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CharityMain.Services
{
    public class CertificateService
    {
        public byte[] GenerateVolunteerCertificate(
            string volunteerName,
            string organizationName,
            decimal hoursCompleted,
            string opportunityTitle,
            DateTime completionDate)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0);
                    page.PageColor(Colors.White);

                    page.Content().Column(mainColumn =>
                    {
                        // Top blue band
                        mainColumn.Item().Height(12).Background(Colors.Blue.Darken2);

                        // Main content area
                        mainColumn.Item().Padding(45).Column(column =>
                        {
                            column.Spacing(0);

                            // Border frame
                            column.Item().Border(2).BorderColor(Colors.Grey.Lighten1)
                                .Padding(35).Column(contentColumn =>
                                {
                                    // Header section with certificate info
                                    contentColumn.Item().PaddingBottom(12).BorderBottom(1)
                                        .BorderColor(Colors.Grey.Lighten2)
                                        .Row(row =>
                                        {
                                            row.RelativeItem().Text("VOLUNTEER CERTIFICATE")
                                                .FontSize(10)
                                                .Bold()
                                                .FontColor(Colors.Blue.Darken2);

                                            row.RelativeItem().AlignRight().Column(rightCol =>
                                            {
                                                rightCol.Item().AlignRight()
                                                    .Text($"Certificate No. CERT-{completionDate:yyyyMMdd}-{Math.Abs(volunteerName.GetHashCode()):X6}")
                                                    .FontSize(8)
                                                    .FontColor(Colors.Grey.Medium);
                                                rightCol.Item().AlignRight()
                                                    .Text($"Issued: {completionDate:MMMM dd, yyyy}")
                                                    .FontSize(8)
                                                    .FontColor(Colors.Grey.Medium);
                                            });
                                        });

                                    // Main title
                                    contentColumn.Item().PaddingTop(20).AlignCenter()
                                        .Text("CERTIFICATE OF ACHIEVEMENT")
                                        .FontSize(30)
                                        .Bold()
                                        .FontColor(Colors.Blue.Darken3);

                                    // Subtitle
                                    contentColumn.Item().PaddingTop(6).AlignCenter()
                                        .Text("In Recognition of Outstanding Volunteer Service")
                                        .FontSize(11)
                                        .Italic()
                                        .FontColor(Colors.Grey.Darken1);

                                    // Decorative line
                                    contentColumn.Item().PaddingTop(18).PaddingBottom(18).AlignCenter()
                                        .Width(120).Height(1).Background(Colors.Blue.Medium);

                                    // Certificate body
                                    contentColumn.Item().PaddingHorizontal(50).Column(bodyColumn =>
                                    {
                                        // "This certifies that"
                                        bodyColumn.Item().AlignCenter()
                                            .Text("This is to certify that")
                                            .FontSize(12)
                                            .FontColor(Colors.Grey.Darken2);

                                        // Name
                                        bodyColumn.Item().PaddingTop(12).AlignCenter()
                                            .Column(nameCol =>
                                            {
                                                nameCol.Item().AlignCenter()
                                                    .Text(volunteerName)
                                                    .FontSize(24)
                                                    .Bold()
                                                    .FontColor(Colors.Blue.Darken3);
                                                nameCol.Item().PaddingTop(4).AlignCenter()
                                                    .Width(250).Height(2).Background(Colors.Blue.Darken2);
                                            });

                                        // Has successfully completed
                                        bodyColumn.Item().PaddingTop(14).AlignCenter()
                                            .Text("has successfully completed")
                                            .FontSize(12)
                                            .FontColor(Colors.Grey.Darken2);

                                        // Hours box
                                        bodyColumn.Item().PaddingTop(10).AlignCenter()
                                            .Width(380).Border(2).BorderColor(Colors.Blue.Lighten2)
                                            .Background(Colors.Blue.Lighten4)
                                            .Padding(10).Text($"{hoursCompleted} VOLUNTEER HOURS")
                                            .FontSize(18)
                                            .Bold()
                                            .FontColor(Colors.Blue.Darken3);

                                        // Partnership text
                                        bodyColumn.Item().PaddingTop(12).AlignCenter()
                                            .Text("in partnership with")
                                            .FontSize(11)
                                            .FontColor(Colors.Grey.Darken2);

                                        // Organization name
                                        bodyColumn.Item().PaddingTop(6).AlignCenter()
                                            .Text(organizationName)
                                            .FontSize(16)
                                            .SemiBold()
                                            .FontColor(Colors.Blue.Darken2);

                                        // Opportunity title
                                        bodyColumn.Item().PaddingTop(8).AlignCenter()
                                            .Text(opportunityTitle)
                                            .FontSize(12)
                                            .Italic()
                                            .FontColor(Colors.Grey.Darken1);
                                    });

                                    // Signature section
                                    contentColumn.Item().PaddingTop(25).PaddingHorizontal(35)
                                        .Row(sigRow =>
                                        {
                                            // Left signature
                                            sigRow.RelativeItem().Column(leftSig =>
                                            {
                                                leftSig.Item().Height(35);
                                                leftSig.Item().Width(150).Height(1)
                                                    .Background(Colors.Grey.Medium);
                                                leftSig.Item().PaddingTop(5)
                                                    .Text("Organization Director")
                                                    .FontSize(9)
                                                    .FontColor(Colors.Grey.Darken1);
                                                leftSig.Item().PaddingTop(2)
                                                    .Text(organizationName)
                                                    .FontSize(7)
                                                    .FontColor(Colors.Grey.Medium);
                                            });

                                            // Center seal
                                            sigRow.RelativeItem().AlignCenter().Column(seal =>
                                            {
                                                seal.Item().AlignCenter()
                                                    .Width(60).Height(60)
                                                    .Border(3).BorderColor(Colors.Blue.Darken2)
                                                    .Background(Colors.Blue.Lighten4)
                                                    .AlignMiddle().AlignCenter()
                                                    .Text("✓")
                                                    .FontSize(30)
                                                    .Bold()
                                                    .FontColor(Colors.Blue.Darken3);
                                                seal.Item().PaddingTop(5).AlignCenter()
                                                    .Text("VERIFIED")
                                                    .FontSize(7)
                                                    .Bold()
                                                    .FontColor(Colors.Blue.Darken2);
                                            });

                                            // Right signature
                                            sigRow.RelativeItem().AlignRight().Column(rightSig =>
                                            {
                                                rightSig.Item().Height(35);
                                                rightSig.Item().AlignRight().Width(150).Height(1)
                                                    .Background(Colors.Grey.Medium);
                                                rightSig.Item().PaddingTop(5).AlignRight()
                                                    .Text("Platform Administrator")
                                                    .FontSize(9)
                                                    .FontColor(Colors.Grey.Darken1);
                                                rightSig.Item().PaddingTop(2).AlignRight()
                                                    .Text("CharityMain")
                                                    .FontSize(7)
                                                    .FontColor(Colors.Grey.Medium);
                                            });
                                        });

                                    // Footer text
                                    contentColumn.Item().PaddingTop(18).AlignCenter()
                                        .PaddingHorizontal(50)
                                        .Text("This certificate acknowledges the recipient's commitment to community service and social impact. The volunteer hours have been verified and certified by the issuing organization.")
                                        .FontSize(8)
                                        .LineHeight(1.3f)
                                        .FontColor(Colors.Grey.Medium);
                                });
                        });

                        // Bottom blue band
                        mainColumn.Item().Height(12).Background(Colors.Blue.Darken2);
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}