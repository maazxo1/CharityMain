<p align="center"><img src=".github/assets/logo.svg" width="96" alt="CharityMain logo"></p>
<h1 align="center">CharityMain</h1>
<p align="center">One place for NGOs that need hands, volunteers who have time, and donors who want to see where the money went.</p>

![The CharityMain landing page](screenshots/landing.png)

Small charities often run on a spreadsheet of volunteers, a chat group and a bank transfer screenshot. CharityMain puts those three things behind one login, then gives each kind of person only the part they need.

It also asks for proof. An NGO can't publish anything until an admin approves it, and a volunteer's hours don't count until the NGO confirms them.

## <img src=".github/assets/people.svg" width="22" align="center" alt=""> Four kinds of account

**Volunteers** search opportunities, apply, and log their hours. Confirmed hours feed an impact score (two points an hour, ten per accepted application, up to 1,000) and can be downloaded as a PDF certificate.

**NGOs** post opportunities, choose between applicants, confirm hours and run fundraising campaigns with a goal and a deadline.

**Donors** give to a campaign by card through Stripe, then get receipts and a PDF report of what their donations supported.

**Admins** approve NGOs, manage accounts, and export users, NGOs and opportunities to Excel or PDF.

## <img src=".github/assets/look.svg" width="22" align="center" alt=""> A look around

| Admin | NGO |
|---|---|
| ![Admin dashboard](screenshots/admin-dashboard.png) | ![NGO dashboard](screenshots/ngo-dashboard.png) |
| **Volunteer** | **Donor** |
| ![Volunteer dashboard](screenshots/volunteer-dashboard.png) | ![Donor dashboard](screenshots/donor-dashboard.png) |

## <img src=".github/assets/how.svg" width="22" align="center" alt=""> What it is built with

ASP.NET Core 8 MVC with Razor views and Bootstrap. Entity Framework Core talks to SQL Server, and ASP.NET Identity handles accounts and roles. Stripe takes payments, QuestPDF and iText write the PDFs, ClosedXML writes the spreadsheets, and Chart.js draws the dashboards.

## <img src=".github/assets/start.svg" width="22" align="center" alt=""> Run it locally

You need the .NET 8 SDK, the EF tools (`dotnet tool install -g dotnet-ef`) and SQL Server. The free Express edition is fine.

```powershell
git clone https://github.com/maazxo1/CharityMain.git
cd CharityMain/CharityMain

$env:ConnectionStrings__DefaultConnection = "Server=localhost\SQLEXPRESS;Database=NGOVolunteerDB;Trusted_Connection=True;TrustServerCertificate=True"

dotnet ef database update
dotnet run
```

The database starts empty, so add the four roles once before anyone registers:

```sql
INSERT INTO AspNetRoles (Id, Name, NormalizedName)
VALUES (NEWID(), 'Admin', 'ADMIN'), (NEWID(), 'NGO', 'NGO'),
       (NEWID(), 'Volunteer', 'VOLUNTEER'), (NEWID(), 'Donor', 'DONOR');
```

Then open http://localhost:5210 and register. To make that first account an admin:

```sql
INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id FROM AspNetUsers u, AspNetRoles r
WHERE u.Email = 'you@example.com' AND r.Name = 'Admin';

DELETE ur FROM AspNetUserRoles ur
JOIN AspNetUsers u ON u.Id = ur.UserId JOIN AspNetRoles r ON r.Id = ur.RoleId
WHERE u.Email = 'you@example.com' AND r.Name <> 'Admin';
```

## <img src=".github/assets/config.svg" width="22" align="center" alt=""> Payments and email

Both are optional. Without them the rest of the app still works, but donations stop at the payment step and password reset emails don't go out.

Set them as environment variables so your keys stay out of git:

| Variable | Value |
|---|---|
| `Stripe__SecretKey`, `Stripe__PublishableKey` | Your Stripe test keys |
| `EmailSettings__SmtpServer`, `EmailSettings__SmtpPort` | For Gmail, `smtp.gmail.com` and `587` |
| `EmailSettings__SenderEmail`, `EmailSettings__SenderPassword` | The sending account and its app password |

## <img src=".github/assets/map.svg" width="22" align="center" alt=""> Finding your way around

| Folder | What is in it |
|---|---|
| `CharityMain/Controllers` | One controller per portal, plus accounts and the public pages |
| `CharityMain/Services` | Certificates and PDF reports |
| `CharityMain/Data`, `CharityMain/Migrations` | The database context and its history |
| `CharityMain/Views`, `CharityMain/wwwroot` | Pages, styles and scripts |

Donors can mark a gift as recurring and the choice is saved, but only the first payment is charged for now.
