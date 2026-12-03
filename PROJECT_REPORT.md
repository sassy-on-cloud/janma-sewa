# Janma Sewa — Academic Project Report

> **Educational simulation:** Janma Sewa is not an official government service. It is not connected to a municipality, does not create legal birth registrations, and does not issue legal certificates. All test records described here used fictional data in an isolated local SQLite database.

## Chapter 1: Introduction

E-Governance uses information technology to make public-service information and processes easier to access. Janma Sewa is a single-application ASP.NET Core MVC demonstration of a Nepal municipality/ward-level birth-registration journey. It models citizen application entry, ward review, status tracking, notifications, and a digitally generated demo certificate.

The project is intended for learning MVC, Identity, relational data modeling, server-side validation, authorization, file handling, and a multi-role workflow. It is not intended for operational use by citizens or government staff.

## Chapter 2: Problem Statement and Objectives

### Problem statement

Paper-based public-service processes may require repeated in-person visits and provide limited visibility into application progress. This project explores how a browser-based system could present a structured application and a clear review timeline. It does not claim that a web portal alone solves real-world access, identity verification, legal, or policy requirements.

### Objectives

1. Provide a responsive MVC website and explain the sample service journey.
2. Let a signed-in Citizen submit and track a fictional birth application.
3. Restrict application data to its owning citizen and authorized ward officials.
4. Demonstrate role separation among Citizen, WardOfficial, and Administrator.
5. Record workflow transitions and in-app notifications in SQLite.
6. Demonstrate PDF certificate generation and QR-based public status verification.
7. Keep the implementation and documentation understandable to a B.Sc. CSIT student.

## Chapter 3: Scope and Feasibility

### Scope

The implemented scope includes citizen registration and login, citizen dashboards, application forms and tracking, restricted document uploads, notifications, ward-scoped application review, administrator role/ward management, certificate issuance and revocation, PDF download, and public certificate-number verification.

The scope excludes integration with government identity systems, legal birth-registration decisions, payment, email/SMS delivery, authoritative municipal data, and production service-level guarantees.

### Feasibility

- **Technical:** The features use one ASP.NET Core MVC application, EF Core, SQLite, Identity, Razor, Bootstrap, QuestPDF, and QRCoder.
- **Operational:** The application can run locally using the .NET 10 SDK. Startup applies EF Core migrations to the configured SQLite database.
- **Economic:** The project is suitable for coursework and local demonstration. Package license terms must be reviewed before other use.
- **Legal and ethical:** The demo must use fictional data. Its interface and generated certificate state that they have no legal effect.

## Chapter 4: System Analysis

### Actors and use cases

| Actor | Use case | Expected result |
|---|---|---|
| Visitor | Read public information | View the project scope, FAQ, contact, and privacy pages. |
| Visitor | Verify a certificate | See a limited valid, not-found, or revoked demo result by certificate number. |
| Citizen | Register and sign in | Use an Identity-managed account and citizen dashboard. |
| Citizen | Submit/track application | Create an application linked to their account and view its progress. |
| Citizen | Correct application | Edit only an eligible Draft or CorrectionRequired application and resubmit it. |
| Citizen | View/download certificate | Access their own issued demo certificate and PDF. |
| WardOfficial | Review application | Process applications matching the assigned municipality/ward and record workflow changes. |
| WardOfficial | Issue/revoke certificate | Issue only after approval or revoke with a reason. |
| Administrator | Manage roles | Assign account roles and WardOfficial municipality/ward values. |
| Administrator | View overall dashboard | Review database-driven aggregate statistics. |

### Main requirements

- Account access is protected by ASP.NET Core Identity.
- Controllers enforce authorization and data ownership; UI visibility is not the security boundary.
- Form validation runs on the server. Uploads are restricted by file type, content signature, and size.
- Application workflow transitions are explicit; arbitrary status selection is not exposed.
- Certificate verification does not expose private uploads or citizenship fields.

## Chapter 5: System Design

### System architecture

```mermaid
flowchart LR
    Citizen[Citizen / Visitor / Official] --> Browser[Web browser]
    Browser --> MVC[ASP.NET Core MVC application]
    MVC --> Controllers[Controllers and authorization]
    Controllers --> Views[Razor views]
    Controllers --> Services[Document, notification, and certificate services]
    Controllers --> EF[Entity Framework Core]
    Services --> Files[Private upload storage outside wwwroot]
    EF --> SQLite[(SQLite database)]
```

### MVC architecture

```mermaid
flowchart LR
    User[User] --> View[Razor View]
    View -->|HTTP request| Controller[Controller]
    Controller -->|query/update| Model[Models and ApplicationDbContext]
    Model --> Database[(SQLite)]
    Database --> Model
    Model --> Controller
    Controller -->|view model| View
    View -->|HTML response| User
```

### Database ER diagram

```mermaid
erDiagram
    APPLICATION_USER ||--o{ BIRTH_APPLICATION : owns
    APPLICATION_USER ||--o{ CITIZEN_NOTIFICATION : receives
    APPLICATION_USER ||--o{ APPLICATION_STATUS_HISTORY : changes
    APPLICATION_USER ||--o{ APPLICATION_REVIEW_NOTE : writes
    APPLICATION_USER ||--o{ CERTIFICATE : issues
    BIRTH_APPLICATION ||--o{ UPLOADED_DOCUMENT : has
    BIRTH_APPLICATION ||--o{ APPLICATION_STATUS_HISTORY : records
    BIRTH_APPLICATION ||--o{ APPLICATION_REVIEW_NOTE : has
    BIRTH_APPLICATION ||--o{ CITIZEN_NOTIFICATION : relates_to
    BIRTH_APPLICATION ||--o| CERTIFICATE : may_have

    APPLICATION_USER {
        string Id PK
        string FullName
        string Email
        string PhoneNumber
        string AssignedMunicipality
        int AssignedWardNumber
    }
    BIRTH_APPLICATION {
        guid Id PK
        string CitizenId FK
        string ReferenceNumber UK
        string ChildFullName
        date DateOfBirth
        int Status
        string Municipality
        int WardNumber
    }
    UPLOADED_DOCUMENT {
        guid Id PK
        guid BirthApplicationId FK
        int DocumentType
        string StoredFileName
        string ContentType
        long FileSizeBytes
    }
    APPLICATION_STATUS_HISTORY {
        guid Id PK
        guid BirthApplicationId FK
        string ChangedByUserId FK
        int PreviousStatus
        int Status
        datetime ChangedAtUtc
    }
    APPLICATION_REVIEW_NOTE {
        guid Id PK
        guid BirthApplicationId FK
        string OfficialUserId FK
        string Note
        datetime CreatedAtUtc
    }
    CITIZEN_NOTIFICATION {
        guid Id PK
        string CitizenId FK
        guid BirthApplicationId FK
        string Title
        bool IsRead
        datetime CreatedAtUtc
    }
    CERTIFICATE {
        guid Id PK
        guid BirthApplicationId FK
        string CertificateNumber UK
        string IssuedByUserId FK
        int Status
        datetime IssuedAtUtc
        datetime RevokedAtUtc
    }
```

Identity also maintains its standard role, user-role, claim, login, and token tables. `ApplicationDbContext` configures one certificate per application and unique application/certificate reference numbers.

### Application workflow

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> Submitted: Citizen confirms
    Submitted --> UnderReview: WardOfficial starts review
    UnderReview --> CorrectionRequired: Reason required
    CorrectionRequired --> UnderReview: Citizen edits and resubmits
    UnderReview --> Approved: WardOfficial approves
    UnderReview --> Rejected: Reason required
    Approved --> CertificateIssued: Authorized official issues once
    CertificateIssued --> Revoked: Authorized official gives reason
```

## Chapter 6: Technology Stack

| Technology | Use |
|---|---|
| C# / .NET 10 | Application language and runtime. |
| ASP.NET Core MVC | Server-side routing, controllers, authorization, and views. |
| Razor Views / HTML | Server-rendered page UI. |
| Bootstrap 5 / Bootstrap Icons | Responsive layout and interface components. |
| JavaScript | Interactive page behavior, including the optional QR camera feature. |
| ASP.NET Core Identity | Account storage, password hashing, cookies, lockout, and roles. |
| EF Core 10 / SQLite | Data access, relationships, migrations, and local persistence. |
| QuestPDF | PDF generation for fictional demo certificates. |
| QRCoder | QR image generation for verification URLs. |

## Chapter 7: Implementation

The project is a single MVC application. Controllers handle public pages, Identity operations, citizen applications, ward review, administrator role management, and certificate operations. Models represent persisted entities; view models carry form and page-specific data. Razor views render the pages, while services handle private document storage, notification creation, and certificate PDF output.

`ApplicationDbContext` extends the Identity EF context, maps the domain relationships, and sets unique indexes and concurrency tokens. In Development, an administrator is seeded only when both `SeedAdmin:Email` and `SeedAdmin:Password` are configured locally. No default administrator password is committed.

## Chapter 8: Testing and Results

Testing was performed against a newly created, isolated SQLite database and synthetic PDF/text fixtures. The regular project has no dedicated automated test project. The table records actual browser, HTTP, database, and build checks; “Pass” does not imply a production security certification.

| Test | Result | Observed outcome |
|---|---|---|
| Final `dotnet restore` and `dotnet build` | Pass | Restore was up to date; build succeeded with zero warnings and zero errors after the source and documentation updates. |
| First-run database initialization | Pass | A fresh isolated SQLite file was created; all five project migrations were applied. |
| Citizen registration and login/logout | Pass | Created a citizen using the registration form; signed in and out. |
| Invalid login | Pass | Friendly invalid-login feedback was displayed. |
| Duplicate email registration | Pass | Existing email was rejected with “An account with this email already exists.” |
| Empty application form | Pass | Server returned 19 required-field validation errors after a form submit. |
| Future date of birth | Pass | Server validation rejected a future date. |
| Unsupported `.txt` upload | Pass | Server rejected the unsupported extension. |
| Valid synthetic PDF upload and application submit | Pass | Review and confirmation pages appeared; a unique reference was generated and persisted. |
| Citizen dashboard, search, filters, and empty state | Pass | Counts reflected the database; matching and no-match searches behaved as expected. |
| Application tracking and notifications | Pass | Timeline and submission/review/correction notifications appeared for the owning citizen. |
| Cross-citizen application access | Pass | A second citizen received HTTP 404 when requesting the first citizen’s detail URL. |
| Citizen access to administrator and official endpoints | Pass | Restricted pages returned HTTP 403. |
| WardOfficial access to administrator user management | Pass | Returned HTTP 403. |
| Administrator user-role management | Pass | Administrator assigned a WardOfficial role and Sample Municipality/Ward 7 in the UI. |
| WardOfficial review and private document actions | Pass | Assigned official accessed fictional application; view/download endpoints returned HTTP 200 and `application/pdf`. |
| Correction workflow and citizen resubmission | Pass | Correction reason was recorded; citizen edited and resubmitted; status returned to UnderReview. |
| Approval identity/history and issuance | Pass | Approval recorded the official identity/time; an approved application received one certificate. |
| Rejection reason validation | Pass | Empty reason was rejected server-side; rejection with a reason was recorded. |
| Issue before application approval | Pass | Direct authorized POST attempt was refused with “A certificate can only be issued for an approved application.” |
| Citizen certificate issuance attempt | Pass | HTTP 403; the Citizen could not invoke the official issuance action. |
| Certificate download/PDF generation | Pass | HTTP 200, `application/pdf`, attachment filename, and `%PDF-1.4` header. The generated PDF contained an image object used for the QR graphic. |
| Certificate verification | Pass | Valid, unknown-number, and revoked results were shown; public data exposed only the child’s first name and limited registration details. |
| Certificate revocation reason validation | Pass | Empty reason was rejected server-side; a supplied reason produced Revoked status. |
| Invalid application/certificate GUIDs | Pass | Returned friendly HTTP 404 pages. |
| Missing antiforgery token negative test | Inconclusive | A browser attempt returned HTTP 405 rather than the expected antiforgery rejection status; controller POST actions do declare `[ValidateAntiForgeryToken]`. This result is not recorded as a verified CSRF test pass. |
| Camera QR scanning / extracted PDF text inspection | Not run | Manual verification was exercised; camera permission/secure context and independent QR decoding/text extraction were not tested. |

At the database verification point, the isolated run contained two application records, two uploaded-document metadata records, ten status-history entries, ten notifications, and one certificate record. All data was fictional. The isolated test database and upload files are temporary and are not the application’s default database.

## Chapter 9: Conclusion

Janma Sewa demonstrates how an MVC web application can combine Identity, relational persistence, role-based authorization, server-side validation, a citizen-owned workflow, private uploads, and certificate generation. The tested local workflow reached submission, correction, resubmission, approval, PDF download, public verification, and revocation.

The application remains an educational simulation. It has not been independently penetration-tested, audited for legal or accessibility compliance, or connected to authoritative government systems. The lack of a dedicated automated test suite and the inconclusive missing-antiforgery-token browser test are notable limitations.

## Chapter 10: Future Enhancements

- Add unit/integration tests and repeatable browser-based end-to-end automation.
- Add stronger operational monitoring, backups, retention policies, and production deployment configuration.
- Add email delivery for password recovery and optional notifications.
- Complete accessibility, Nepali localization, and browser/device testing.
- Validate real municipal data and integrate external systems only with appropriate authorization and security review.
- Review QuestPDF license eligibility and privacy requirements before any use beyond coursework.
