# Janma Sewa

Janma Sewa is an educational college project that demonstrates the foundation of an online birth registration and certificate management portal for a Nepal municipality or ward.

> **Demo only:** This project is not an actual government service, is not affiliated with any government body, and does not accept official applications or issue official certificates. Its application review, certificate issuance, and verification are simulated using local project data. Do not enter real personal information.

## Problem statement

Birth registration is an important public service, but paper-based processes can require multiple visits and make it difficult for applicants to understand an application’s progress. This college project models how an online portal might organize a citizen application and a ward-level review workflow. It does not connect to a real municipality or replace any official process.

## Objectives

- Demonstrate a citizen-facing online application and tracking journey.
- Demonstrate server-side review, correction, approval, rejection, and certificate workflows.
- Use ASP.NET Core MVC, Identity, EF Core, and SQLite in a single beginner-friendly application.
- Apply basic ownership checks, role authorization, validation, and private document handling.
- Provide clear educational disclaimers throughout the experience.

## Scope and features

Included: citizen accounts, role-based dashboards, fictional application submission and tracking, private sample-document uploads, in-app notifications, ward-scoped review, administrator role management, demo certificate PDFs, and public certificate verification.

Excluded: real government integrations, legal registration, real identity documents, payment, email/SMS delivery, production-grade operational monitoring, and legally valid certificates.

## Feature summary

- Citizens register, log in, submit fictional applications, view their own records, track status, respond to correction requests, and download issued demo certificates.
- WardOfficials review applications assigned to their municipality and ward, record notes, request corrections, approve or reject applications, and issue/revoke demo certificates.
- Administrators view overall statistics and assign account roles and ward assignments.
- Public visitors can verify a demo certificate by number; the result displays only limited, non-document information.

## Technology

- C# and ASP.NET Core MVC on .NET 10
- Razor views and Bootstrap 5 (included locally in `wwwroot/lib`)
- Entity Framework Core 10 with SQLite
- ASP.NET Core Identity for password hashing, authentication, and roles
- QuestPDF and QRCoder for demo certificate PDFs and QR codes

## Project structure

- `Controllers` - MVC handlers for public pages, account access, citizen applications, administration, and ward review.
- `Models` - Identity users and roles, birth applications, private documents, status history, review notes, and notifications.
- `Data` - Identity/application EF Core database context and role/development-account seeding.
- `Services` - Private supporting-document validation/storage and citizen notification creation.
- `Migrations` - EF Core schema migration source files.
- `Views` - Razor pages, account screens, role dashboards, and shared layout.
- `ViewModels` - Validated account/application input and citizen, administrator, and ward dashboard/list data.
- `wwwroot/css`, `wwwroot/js`, `wwwroot/images` - Static assets.

Citizen registration and login use ASP.NET Core Identity with role-based access for Citizen, WardOfficial, and Administrator. Citizens can submit, track, and edit eligible demonstration applications. Ward officials can review applications assigned to their municipality and ward. Administrators can view overall statistics and manage account roles and ward assignments. These actions simulate a workflow only; they do not create official records or decisions.

The Administrator dashboard reports database-driven application and certificate counts with status and monthly charts. Ward officials use a searchable, sortable, date-filterable, paginated queue for their assigned ward. Approved applications can receive one demonstration certificate record and downloadable A4 PDF with a QR code pointing to the public demo verification page. Public verification discloses only the child's first name, registration date, municipality/ward, certificate number, and current status; citizenship data and uploaded documents are never included.

## Run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), then open a terminal in the project directory and run:

```powershell
dotnet restore
dotnet build
dotnet run
```

Open the local URL printed by `dotnet run` (typically `https://localhost:7xxx` or `http://localhost:5xxx`).

## SQLite, Entity Framework Core, and Identity

`Program.cs` registers `ApplicationDbContext` with EF Core's SQLite provider and ASP.NET Core Identity. The context extends `IdentityDbContext<ApplicationUser>`, so Identity stores users, roles, password hashes, and sign-in state in the SQLite database. Password hashing and validation are provided by Identity; the application does not implement its own password storage.

The SQLite connection string in `appsettings.json` uses the local database file `janmasewa.db`. The first Identity migration is kept in `Migrations` as source code and is applied at application startup. To create additional schema changes:

```powershell
dotnet ef migrations add DescribeYourChange
dotnet ef database update
```

`AllowedHosts` is restricted to local development hostnames by default. When hosting the demo under a different hostname, configure it to the exact host name you control; avoid using `*` for a public deployment.

### Main database entities

| Entity/table | Purpose and relationship |
|---|---|
| `AspNetUsers`, `AspNetRoles`, and related Identity tables | Accounts, password hashes, role membership, and Identity claims/tokens. `ApplicationUser` extends the Identity user with project profile and ward-assignment data. |
| `BirthApplications` | One citizen-owned application, including child, parent, applicant, ward, status, and approval/issuance metadata. |
| `UploadedDocuments` | Application-linked file metadata and a random stored filename; file bytes remain outside the public web root. |
| `ApplicationStatusHistory` | Append-only workflow events with previous/current status, actor, time, and optional note. |
| `ApplicationReviewNotes` | Internal notes associated with a ward review and official account. |
| `CitizenNotifications` | In-app notifications for the owning citizen, optionally linked to an application. |
| `Certificates` | Optional one-to-one certificate record for an application, with issuer, status, and revocation details. |

`ApplicationDbContext` configures the relationships and unique indexes. The application reference and certificate number are unique; one application cannot have more than one certificate.

### Authentication, authorization, and roles

ASP.NET Core Identity handles password hashing, user storage, sign-in cookies, account lockout, and role membership. Authentication identifies a signed-in user. Authorization checks their roles on the server using `[Authorize(Roles = ...)]`; hiding or showing navigation links is only a usability choice and does not provide access control.

Public registration always creates a Citizen account. Only an Administrator can change roles; assigning WardOfficial access requires a municipality and ward. WardOfficial queries and protected document actions are scoped to that assignment, and officials do not have access to administrator role management. The municipality and ward on an application are citizen-entered demo values and are not independently verified. Role changes update the account security stamp so affected users must sign in again to receive their updated role access. The initial roles are created at startup.

### Birth application demo

Only signed-in Citizens can create applications. Each application is associated with the current Identity user, and all list/detail queries are scoped to that user. New submissions are first stored as a Draft, then saved as Submitted with a unique demonstration reference after confirmation. Ward officials can move a submission to UnderReview, request a correction, approve, or reject it. Correction and rejection require a reason. Every status change records the official or citizen and a timestamp in status history; approval also has dedicated approver identity and timestamp fields. Resubmitted corrections return directly to UnderReview.

The citizen dashboard counts applications from SQLite. The applications list supports search, status filtering, and paging; tracking searches only records owned by the signed-in citizen. A citizen can edit only Draft and CorrectionRequired applications. Resubmission preserves the original reference number. Ownership is checked in controller queries for details, edits, tracking, and notifications.

The form uses server-side required-field, email, phone, enum, ward number, and future birth-date validation. Optional uploads are limited to PDF/JPG/JPEG/PNG signatures, 5 MB per file, 20 MB total, and five additional files. Stored filenames are random server-generated values; the original upload name is not saved. Private files are placed under ignored `App_Data/PrivateUploads`, never beneath `wwwroot`. Demo account and application data are stored locally in SQLite. Do not use real identity or birth documents.

Ward officials can add private internal review notes and view or download supporting documents only through authenticated, ward-scoped controller actions. Administrators can manage certificates across all wards; WardOfficials are limited to their assigned municipality and ward. Only approved applications can receive one certificate; issuance records the official designation and time, and notifies the citizen. An authorized official can revoke it with a required reason. The verification page reports valid, not found, or revoked records. PDF certificates prominently state `DEMO CERTIFICATE - EDUCATIONAL PROJECT - NOT A LEGAL DOCUMENT`, use no government seals or signatures, and contain a QR code with only the verification URL and certificate number. In-app notifications are stored in SQLite and can be marked as read; status and certificate events create notifications. No email or SMS is sent.

### Demonstration workflow

1. A Citizen submits a fictional application and receives a local reference number.
2. A WardOfficial assigned to the matching municipality and ward starts review.
3. The official can request corrections, approve, or reject with a required reason where applicable.
4. A citizen resubmission returns to review. Each status transition is recorded in history and may create an in-app notification.
5. An approved application may receive one demo certificate. An authorized official can revoke it with a reason.
6. The citizen can download the PDF, and anyone can check its demo status using the certificate number or QR verification URL.

This workflow records project data only; it is not a real registration.

QuestPDF targets .NET 6 and later, including this project's .NET 10 target. This demo configures its Community license. Before using QuestPDF in another context, review its current [license terms](https://www.questpdf.com/license/guide): the free Community license is limited to eligible individuals, non-profits, open-source projects, and organizations under the published annual gross-revenue threshold; commercial licensing may be required otherwise. QRCoder is MIT-licensed and its PNG renderer works cross-platform.

### Development administrator account

An Administrator is seeded only while the app runs in the Development environment and only when both credentials are supplied locally. No default administrator password is stored in source code or committed settings. Set the credentials in .NET User Secrets (choose a local email and a strong password that meets the Identity policy):

```powershell
dotnet user-secrets set "SeedAdmin:Email" "your-local-admin@example.test"
dotnet user-secrets set "SeedAdmin:Password" "<replace-with-a-unique-strong-local-password>"
```

Replace both example values with credentials you choose locally; no default demo password is provided. Those locally configured values become the development demo credentials; do not share them or reuse a real password. Without both settings, no administrator account is seeded. Never configure this development seed for production.

Email-based password reset is not available because no email sender is configured; the page explains this limitation. For local testing, use the development credentials or create a new citizen account.

## Local configuration and Git hygiene

`appsettings.json` contains only non-sensitive defaults and is safe to commit. Use `appsettings.Example.json` as a reference when creating local configuration; do not put credentials or private connection details in committed settings files. The repository ignores development/local settings, User Secrets files, environment files, private keys/certificates, database files, logs, build outputs, private uploads, and generated certificate documents. EF Core migration source files are not ignored and should be committed.

For development-only secrets, initialize .NET User Secrets once:

```powershell
dotnet user-secrets init
dotnet user-secrets set "SomeService:ApiKey" "your-local-value"
```

Replace the example key with a setting your local development code actually needs. User Secrets are stored outside the project directory and are loaded automatically in the Development environment after initialization. For deployment, provide secrets through environment variables (for example, `ConnectionStrings__DefaultConnection`) or a managed secret store, never through committed files.

SQLite databases, uploads, and generated certificates are local/runtime data, not source. Keep private documents and generated files outside `wwwroot` so static-file hosting cannot serve them. Never use real citizen information in demonstrations.

## Screenshots

No screenshots are currently committed. Add manually captured, fictional-data screenshots under a project documentation folder before a presentation. Do not include account credentials, real personal information, or real identity documents.

## Limitations

- SQLite and uploaded files are local to the running environment; there is no cloud deployment or municipality connection.
- Password reset is explanatory only because an email sender is not configured. Notifications are in-app only.
- Camera-based QR scanning depends on browser support, camera permission, and a secure context; manual certificate-number verification is available.
- The project is an educational simulation. Sample ward assignments, entered municipality/ward values, and uploaded files are not independently verified.
- No dedicated automated test project is included; the testing documented for this project used the local application, browser workflows, build commands, and an isolated SQLite database.
- Review QuestPDF Community license eligibility before using the package outside this educational context.

## Future enhancements

- Add automated unit and integration tests for ownership, role restrictions, validation, and workflow transitions.
- Add configurable email delivery and account recovery.
- Improve observability, deployment configuration, backups, and operational security for a production-like environment.
- Add accessibility and cross-browser testing, localized Nepali content, and optional supported camera scanning.
- Replace the demonstration municipality/ward model with verified authoritative data only if a real, authorized integration is ever approved.
