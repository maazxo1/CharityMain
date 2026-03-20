<div align="center">

<img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
<img src="https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
<img src="https://img.shields.io/badge/Entity_Framework-Core_8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
<img src="https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white" />
<img src="https://img.shields.io/badge/Stripe-008CDD?style=for-the-badge&logo=stripe&logoColor=white" />
<img src="https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white" />

<br/><br/>

# CharityMain — NGO Volunteer & Donation Platform

**A full-stack web platform connecting NGOs, volunteers, and donors to create meaningful community impact.**

[Report a Bug](https://github.com/maazxo1/Charity-1/issues) · [Request a Feature](https://github.com/maazxo1/Charity-1/issues)

</div>

---

## Table of Contents

- [About the Project](#about-the-project)
- [Screenshots](#screenshots)
- [Features](#features)
- [Tech Stack](#tech-stack)
- [Prerequisites](#prerequisites)
- [Getting Started](#getting-started)
- [Configuration](#configuration)
- [User Roles & Credentials](#user-roles--credentials)
- [Project Structure](#project-structure)
- [Database Schema](#database-schema)
- [Contributing](#contributing)

---

## About the Project

CharityMain is a modern, role-based web application built with **ASP.NET Core 8 MVC** that bridges the gap between non-profit organizations, volunteers, and donors. The platform provides four dedicated portals — each tailored to its user type:

- **NGOs** post volunteer opportunities and run fundraising campaigns
- **Volunteers** browse opportunities, track their hours, and follow campaigns
- **Donors** discover verified campaigns and make secure Stripe-powered donations
- **Admins** oversee the entire ecosystem — approving NGOs, managing users, and exporting reports

The platform enforces a proper approval workflow: NGO accounts must be reviewed and approved by an admin before their portal is unlocked. All four dashboards feature a consistent, professional design with circular progress indicators, real-time stats, and responsive layouts.

---

## Screenshots

### Landing Page
![Landing Page](screenshots/landing.png)

### Login & Register
![Login Page](screenshots/login.png)

### Admin Dashboard
![Admin Dashboard](screenshots/admin-dashboard.png)

### NGO Dashboard
![NGO Dashboard](screenshots/ngo-dashboard.png)

### Volunteer Dashboard
![Volunteer Dashboard](screenshots/volunteer-dashboard.png)

### Donor Dashboard
![Donor Dashboard](screenshots/donor-dashboard.png)

---

## Features

### Admin Portal
- **User Management** — View all registered users, toggle active/inactive status, delete accounts
- **NGO Approval Workflow** — Review pending NGO registrations, approve or reject with one click
- **Platform Analytics** — Interactive Chart.js charts showing user registrations, NGO approvals, and role distribution
- **Report & Export** — Export full user, NGO, and opportunity reports to Excel (`.xlsx`) and PDF
- **Opportunities Overview** — View and manage all opportunities across every NGO
- **System Settings** — Configure SMTP email, platform name, lockout policy, and security settings

### NGO Portal
- **Opportunity Management** — Create, edit, delete, and change status of volunteer opportunities
- **Application Review** — Accept or reject volunteer applications per opportunity
- **Volunteer Hours Verification** — View and verify hours logged by approved volunteers
- **Campaign Management** — Launch fundraising campaigns with goals, deadlines, and cover images
- **Public Profile** — Branded organization page visible to all volunteers and donors
- **Analytics Dashboard** — Charts showing monthly application trends and volunteer engagement

### Volunteer Portal
- **Opportunity Browser** — Search and filter active opportunities by keyword, category, and location
- **Application Tracker** — Apply to opportunities and monitor application status (Pending / Approved / Rejected)
- **Hours Logger** — Log volunteer hours per approved opportunity; awaits NGO verification
- **Impact Score** — Gamified metric based on total hours and approvals
- **Campaign Browser** — Browse and support active fundraising campaigns from any NGO

### Donor Portal
- **Campaign Discovery** — Browse verified, active campaigns with progress bars and days remaining
- **Stripe Donations** — Secure card payments powered by Stripe.NET
- **Donation History** — Full record of all past contributions
- **Profile Settings** — Manage contact info, notification preferences, and privacy settings

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8.0 MVC |
| ORM | Entity Framework Core 8 |
| Authentication | ASP.NET Core Identity |
| Database | SQLite (development) / SQL Server (production) |
| Frontend | Bootstrap 5.3, Chart.js 4.4, Font Awesome 6.4 |
| Payments | Stripe.NET |
| PDF Generation | iText7 |
| Excel Export | ClosedXML |
| Email | SMTP (configurable) |

---

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Git](https://git-scm.com/)
- [Visual Studio 2022](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/)

---

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/maazxo1/Charity-1.git
cd Charity-1
```

### 2. Restore dependencies

```bash
cd CharityMain
dotnet restore
```

### 3. Apply database migrations

```bash
dotnet ef database update
```

This creates `ngo_volunteer.db` and seeds the initial admin account, roles, and default system settings automatically.

### 4. Run the application

```bash
dotnet run
```

Navigate to:

```
http://localhost:5210
```

---

## Configuration

All configuration lives in `appsettings.json`.

### Database

Default (SQLite — no setup required):

```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=ngo_volunteer.db"
}
```

To use **SQL Server**, replace the connection string and swap `UseSqlite` → `UseSqlServer` in `Program.cs`:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_SERVER;Database=CharityMain;Trusted_Connection=True;"
}
```

### Stripe (optional)

Required only for the Donor donation flow:

```json
"Stripe": {
  "SecretKey": "sk_test_...",
  "PublishableKey": "pk_test_..."
}
```

Without Stripe keys the rest of the app runs fully — only the payment step will fail.

### Email (optional)

```json
"EmailSettings": {
  "SmtpServer": "smtp.gmail.com",
  "SmtpPort": "587",
  "SenderEmail": "your@email.com",
  "SenderPassword": "your_app_password",
  "SenderName": "CharityMain"
}
```

Used for password reset emails. The app runs without it — reset emails simply won't send.

---

## User Roles & Credentials

### Default Admin Account

Seeded automatically on first run:

```
Email:    admin12@gmail.com
Password: admin12
```

### All Roles

| Role | Portal Access | How to Obtain |
|---|---|---|
| **Admin** | Full platform management, user/NGO control, reports | Seeded automatically on first run |
| **NGO** | Opportunities, campaigns, applications, analytics | Register → select NGO → wait for admin approval |
| **Volunteer** | Browse opportunities, apply, log hours, view campaigns | Register → select Volunteer (instant access) |
| **Donor** | Browse campaigns, donate, view history | Register → select Donor (instant access) |

> **NGO Approval:** After registering as an NGO, log in to see a pending approval banner. The admin must approve the account before the full NGO portal is accessible.

---

## Project Structure

```
Charity-1/
├── screenshots/                        # UI screenshots for README
├── CharityMain/
│   ├── Controllers/
│   │   ├── AccountController.cs        # Login, register, password reset
│   │   ├── AdminController.cs          # Admin portal — users, NGOs, reports
│   │   ├── NGOController.cs            # NGO portal — opportunities, campaigns
│   │   ├── VolunteerController.cs      # Volunteer portal — browse, apply, hours
│   │   ├── DonorController.cs          # Donor portal — campaigns, donations
│   │   └── HomeController.cs           # Public landing, about, contact
│   ├── Models/
│   │   ├── Entities/                   # EF Core entity classes
│   │   └── ViewModels/                 # View-specific models & DTOs
│   ├── Views/
│   │   ├── Account/                    # Login, Register
│   │   ├── Admin/                      # Dashboard, Users, NGOs, Reports
│   │   ├── NGO/                        # Dashboard, Opportunities, Campaigns
│   │   ├── Volunteer/                  # Dashboard, Browse, Applications, Hours
│   │   ├── Donor/                      # Dashboard, Campaigns, Donations
│   │   ├── Home/                       # Landing, About, Contact
│   │   └── Shared/
│   │       ├── _Layout.cshtml          # Root layout
│   │       └── _Header.cshtml          # Sticky top nav with user menu
│   ├── wwwroot/
│   │   ├── css/
│   │   │   ├── ui-clean.css            # Professional UI override layer (loads last)
│   │   │   ├── global-consistency.css  # Design tokens & cross-page consistency
│   │   │   └── landing-page.css        # Public landing page styles
│   │   └── js/
│   │       └── ngo-management.js       # NGO dashboard JS (charts, modals)
│   ├── Data/
│   │   └── ApplicationDbContext.cs     # EF Core DbContext + seeding
│   ├── Services/                       # Email, PDF report services
│   ├── Program.cs                      # App bootstrap, DI, seeding
│   ├── appsettings.json
│   └── CharityMain.csproj
└── README.md
```

---

## Database Schema

```
ApplicationUser    — ASP.NET Identity user extended with profile, address, privacy flags
NGO                — Organization profile linked to a user; requires admin approval
Opportunity        — Volunteer position posted by an NGO (Active / Closed / Completed / Cancelled)
Application        — Volunteer application to an opportunity (Pending / Approved / Rejected / Withdrawn)
VolunteerHour      — Hours logged by a volunteer for an approved application; verified by NGO
Campaign           — Fundraising campaign created by an NGO with a goal amount and deadline
Donation           — Individual Stripe donation linked to a campaign and donor
SystemSettings     — Platform-wide settings (SMTP, lockout policy, maintenance mode)
```

---

## Contributing

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/your-feature`
3. Commit your changes: `git commit -m "feat: your feature description"`
4. Push to the branch: `git push origin feature/your-feature`
5. Open a Pull Request

---

<div align="center">

Built to make volunteering and charitable giving easier for everyone.

**[Back to top](#charitymain--ngo-volunteer--donation-platform)**

</div>
