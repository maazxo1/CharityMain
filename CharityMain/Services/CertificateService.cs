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
                    page.Margin(50);
                    page.PageColor(Colors.White);

                    page.Content().Column(column =>
                    {
                        column.Spacing(20);

                        // Header
                        column.Item().AlignCenter().Text("CERTIFICATE OF APPRECIATION")
                            .FontSize(32)
                            .Bold()
                            .FontColor(Colors.Blue.Darken2);

                        column.Item().PaddingVertical(20).LineHorizontal(2)
                            .LineColor(Colors.Blue.Lighten2);

                        // Body
                        column.Item().PaddingVertical(30).Column(bodyColumn =>
                        {
                            bodyColumn.Spacing(15);

                            bodyColumn.Item().AlignCenter().Text("This is to certify that")
                                .FontSize(16);

                            bodyColumn.Item().AlignCenter().Text(volunteerName)
                                .FontSize(28)
                                .Bold()
                                .FontColor(Colors.Blue.Darken1);

                            bodyColumn.Item().AlignCenter().Text("has successfully completed")
                                .FontSize(16);

                            bodyColumn.Item().AlignCenter().Text($"{hoursCompleted} volunteer hours")
                                .FontSize(24)
                                .Bold();

                            bodyColumn.Item().AlignCenter().Text($"with {organizationName}")
                                .FontSize(16);

                            bodyColumn.Item().AlignCenter().Text($"for the initiative: {opportunityTitle}")
                                .FontSize(14)
                                .Italic();

                            bodyColumn.Item().PaddingTop(20).AlignCenter()
                                .Text($"Date: {completionDate:MMMM dd, yyyy}")
                                .FontSize(14);
                        });

                        // Footer
                        column.Item().PaddingTop(40).Row(row =>
                        {
                            row.RelativeItem().Column(signColumn =>
                            {
                                signColumn.Item().LineHorizontal(1).LineColor(Colors.Grey.Medium);
                                signColumn.Item().PaddingTop(5).AlignCenter()
                                    .Text("Organization Representative")
                                    .FontSize(12);
                            });

                            row.RelativeItem();

                            row.RelativeItem().Column(signColumn =>
                            {
                                signColumn.Item().LineHorizontal(1).LineColor(Colors.Grey.Medium);
                                signColumn.Item().PaddingTop(5).AlignCenter()
                                    .Text("Platform Administrator")
                                    .FontSize(12);
                            });
                        });

                        // Watermark
                        column.Item().PaddingTop(20).AlignCenter()
                            .Text("CharityMain Volunteer Management System")
                            .FontSize(10)
                            .FontColor(Colors.Grey.Medium);
                    });
                });
            });

            return document.GeneratePdf();
        }
    }
}