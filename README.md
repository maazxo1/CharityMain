<div align="center">

<img src="https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
<img src="https://img.shields.io/badge/ASP.NET_Core-MVC-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
<img src="https://img.shields.io/badge/Entity_Framework-Core_8-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" />
<img src="https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white" />
<img src="https://img.shields.io/badge/Chart.js-4.4-FF6384?style=for-the-badge&logo=chartdotjs&logoColor=white" />
<img src="https://img.shields.io/badge/SQLite-003B57?style=for-the-badge&logo=sqlite&logoColor=white" />

<br/><br/>

# CharityMain — NGO Volunteer Management System

**A full-stack web platform connecting NGOs, volunteers, and donors to create meaningful community impact.**

[Live Demo](#) · [Report a Bug](https://github.com/maazxo1/Charity-1/issues) · [Request a Feature](https://github.com/maazxo1/Charity-1/issues)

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
- [Running the Application](#running-the-application)
- [User Roles](#user-roles)
- [Project Structure](#project-structure)
- [License](#license)

---

## About the Project

CharityMain is a modern, role-based web application built with ASP.NET Core MVC that bridges the gap between non-profit organizations, volunteers, and donors. The platform provides dedicated portals for each user type — enabling NGOs to post volunteer opportunities and fundraising campaigns, volunteers to find and track their contributions, donors to discover causes and manage their giving, and administrators to oversee the entire ecosystem.

**Core mission:** Make volunteering and charitable giving as seamless and transparent as possible.

---

## Screenshots

### Landing Page
![Landing Page](screenshots/landing.png)

### Admin Dashboard
![Admin Dashboard](screenshots/admin-dashboard.png)

### NGO Dashboard
![NGO Dashboard](screenshots/ngo-dashboard.png)

### Volunteer Dashboard
![Volunteer Dashboard](screenshots/volunteer-dashboard.png)

### Donor Dashboard
![Donor Dashboard](screenshots/donor-dashboard.png)

### Login & Register
![Login Page](screenshots/login.png)

---

## Features

### Admin Portal
- **User Management** — View, manage, and assign roles to all registered users
- **NGO Approval Workflow** — Review and approve/reject NGO registration applications
- **Platform Analytics** — Interactive bar and donut charts showing user distribution and NGO status
- **Report Generation** — Export data to Excel (`.xlsx`) and PDF formats
- **System Settings** — Configure email notifications and security policies

### NGO Portal
- **Opportunity Management** — Create, edit, and close volunteer opportunities
- **Campaign Management** — Launch and manage fundraising campaigns with goals and deadlines
- **Volunteer Hours Tracking** — Log and verify hours contributed by volunteers
- **Public Profile** — Branded organization profile visible to volunteers and donors
- **Performance Reports** — Analytics on applications, engagement, and campaign progress

### Volunteer Portal
- **Opportunity Browser** — Search and filter volunteer opportunities by location, category, and date
- **Application Tracker** — Apply to opportunities and track application status in real time
- **Hours Dashboard** — View total contributed hours and impact score
- **Campaign Browser** — Discover and support active fundraising campaigns
- **Profile Management** — Manage skills, interests, and personal information

### Donor Portal
- **Campaign Discovery** — Browse verified campaigns with progress bars, deadlines, and NGO details
- **Donation Tracking** — Full history of all contributions with receipts
- **Impact Report** — Visualize the difference your donations have made
- **Recurring Donations** — Set up monthly giving to supported campaigns

---

## Tech Stack

| Layer | Technology |
|---|---|
| Framework | ASP.NET Core 8.0 MVC |
| ORM | Entity Framework Core 8 |
| Auth | ASP.NET Core Identity |
| Database | SQLite (dev) / SQL Server (prod) |
| Frontend | Bootstrap 5.3, Chart.js 4.4, Font Awesome 6.4 |
| PDF Generation | iText7, QuestPDF |
| Excel Export | ClosedXML |
| Email | SendGrid |
| Payments | Stripe.NET |
| Validation | FluentValidation |
| Mapping | AutoMapper |

---

## Prerequisites

Make sure you have the following installed:

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Git](https://git-scm.com/)
- A code editor — [Visual Studio 2022](https://visualstudio.microsoft.com/) or [VS Code](https://code.visualstudio.com/) recommended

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

This creates the SQLite database (`ngo_volunteer.db`) and seeds initial roles and an admin account.

### 4. Run the application

```bash
dotnet run
```

Open your browser and navigate to:

```
http://localhost:5210
```

---

## Configuration

All configuration is managed through `appsettings.json` and `appsettings.Development.json`.

### Connection String

By default the app uses SQLite (no setup required):

```json
"ConnectionStrings": {
  "DefaultConnection": "Data Source=ngo_volunteer.db"
}
```

To switch to **SQL Server**, replace with:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=YOUR_SERVER;Database=CharityMain;Trusted_Connection=True;"
}
```

Then swap the EF provider in `Program.cs` from `UseSqlite` to `UseSqlServer`.

### Optional Services

| Service | Config Key | Purpose |
|---|---|---|
| SendGrid | `SendGrid:ApiKey` | Email notifications |
| Stripe | `Stripe:SecretKey`, `Stripe:PublishableKey` | Payment processing |

These are optional — the app runs fully without them in development mode.

---

## Running the Application

```bash
# Development
dotnet run

# With hot reload
dotnet watch run

# Production build
dotnet publish -c Release -o ./publish
```

Default URL: `http://localhost:5210`

---

## User Roles

The system seeds an initial admin account on first run. You can then register as other roles through the public signup page.

| Role | Access | How to Get |
|---|---|---|
| **Admin** | Full platform management | Seeded on first run |
| **NGO** | NGO portal — opportunities, campaigns, reports | Register → select NGO → await admin approval |
| **Volunteer** | Volunteer portal — browse & apply | Register → select Volunteer |
| **Donor** | Donor portal — campaigns & donations | Register → select Donor |

> **Note:** NGO accounts require admin approval before the full portal is unlocked. A pending banner is shown until approved.

### Default Admin Credentials

```
Email:    admin12@gmail.com
Password: (set during seeding — see Program.cs SeedData)
```

---

## Project Structure

```
Charity-1/
├── CharityMain/
│   ├── Controllers/
│   │   ├── AccountController.cs        # Auth — login, register, logout
│   │   ├── AdminController.cs          # Admin portal actions
│   │   ├── NGOController.cs            # NGO portal actions
│   │   ├── VolunteerController.cs      # Volunteer portal actions
│   │   ├── DonorController.cs          # Donor portal actions
│   │   └── HomeController.cs           # Public landing pages
│   ├── Models/
│   │   ├── Entities/                   # EF Core entity classes
│   │   ├── ViewModels/                 # View-specific models
│   │   └── Dtos/                       # Data transfer objects
│   ├── Views/
│   │   ├── Account/                    # Login, Register pages
│   │   ├── Admin/                      # Admin portal views
│   │   ├── NGO/                        # NGO portal views
│   │   ├── Volunteer/                  # Volunteer portal views
│   │   ├── Donor/                      # Donor portal views
│   │   ├── Home/                       # Landing, About, Contact
│   │   └── Shared/                     # Layouts, Header partial
│   ├── wwwroot/
│   │   ├── css/
│   │   │   ├── ui-clean.css            # Professional UI override layer
│   │   │   ├── global-consistency.css  # Design tokens & global styles
│   │   │   └── landing-page.css        # Public landing page styles
│   │   └── js/
│   │       └── ngo-management.js
│   ├── Data/
│   │   └── ApplicationDbContext.cs
│   ├── Services/
│   │   ├── interfaces/
│   │   └── implementations/
│   ├── Program.cs
│   ├── appsettings.json
│   └── CharityMain.csproj
└── README.md
```

---

## Database Schema (Key Entities)

```
ApplicationUser    — Identity user extended with profile fields
NGO                — Organization profile linked to a user
Opportunity        — Volunteer position posted by an NGO
Application        — Volunteer application for an opportunity
VolunteerHour      — Logged hours for a completed opportunity
Campaign           — Fundraising campaign created by an NGO
Donation           — Individual donation linked to a campaign and donor
```

---

## Contributing

Contributions are welcome! Please follow these steps:

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/your-feature-name`
3. Commit your changes: `git commit -m "feat: add your feature"`
4. Push to the branch: `git push origin feature/your-feature-name`
5. Open a Pull Request

---

## License

Distributed under the MIT License. See `LICENSE` for more information.

---

<div align="center">

Built with passion to make volunteering and giving easier for everyone.

**[⬆ Back to top](#charitymain--ngo-volunteer-management-system)**

</div>
