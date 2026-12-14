# 📚 MangaProjectApi

![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Stored%20Procedures-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Dapper](https://img.shields.io/badge/ORM-Dapper-007ACC?style=for-the-badge)
![SignalR](https://img.shields.io/badge/Real--Time-SignalR-10B981?style=for-the-badge)
![WebP](https://img.shields.io/badge/Images-SkiaSharp%20WebP-4285F4?style=for-the-badge)

**MangaProjectApi** is the RESTful and real-time (WebSockets) backend built with **ASP.NET Core 10** for the manga reading, community, and scanlation management platform **OurMangaSite**. It provides full catalog management, automatic `.webp` chapter and asset image optimization, JWT authentication with role-based access control, Scan Group application workflows, community forums, chapter comments & reports, live chat, and audit logging.

---

## 📑 Table of Contents

- [Key Features](#-key-features)
- [Tech Stack](#-tech-stack)
- [Architecture & Project Structure](#-architecture--project-structure)
- [Prerequisites](#-prerequisites)
- [Installation & Setup](#-installation--setup)
  - [1. Clone the repository](#1-clone-the-repository)
  - [2. Configure `appsettings.json`](#2-configure-appsettingsjson)
  - [3. Set up the Database](#3-set-up-the-database)
  - [4. Run the API](#4-run-the-api)
- [Roles & Security](#-roles--security)
- [Automatic Image Optimization (`.webp`)](#-automatic-image-optimization-webp)
- [Main API Endpoints](#-main-api-endpoints)
- [Standard Response Format](#-standard-response-format)
- [Live Chat (SignalR)](#-live-chat-signalr)
- [Contributing & License](#-contributing--license)

---

## ✨ Key Features

- **Comprehensive Catalog Management:** Full CRUD for mangas, chapters, sequential pages, genres, demographics, manga types, and featured notices.
- **Automatic `.webp` Image Optimization:** Every uploaded image (`.jpg`, `.png`, `.bmp`, `.gif`, etc.) is decoded and automatically compressed to **WebP** using `SkiaSharp`, reducing storage and bandwidth usage by up to 80%.
- **JWT Authentication & Security:** Password hashing with **BCrypt**, JWT Bearer tokens validated via custom middleware, and role-based authorization (`[Authorize]`, `[AdminOnly]`, `[AllowAnonymous]`).
- **Email Password Recovery:** Complete recovery flow with cryptographically secure expiring tokens, token validation, and styled HTML emails sent via SMTP (`EmailService`).
- **Scan Group Application Workflow:** Regular users can apply to become a Scan Group by submitting their group details and logo; administrators review and approve/reject applications from the dashboard. Approval runs an atomic SQL transaction that creates the Scan Group and promotes the user's role automatically.
- **Community & Engagement:** Forum posts, comments, and reactions; chapter-level comments; personal reading lists (`UserMangaLists`) with reading progress (`UserReadChapters`); and chapter issue reporting.
- **Live Chat with Anti-Spam:** **SignalR** hub (`/hubs/chat`) backed by an in-memory ring buffer persisted in SQL Server, live connected user counter, and per-user anti-spam protection.
- **Auditing, Logging & SEO:** Administrative action tracking (`AuditLogs`), structured error logging with `NLog` and `Sentry`, Brotli HTTP compression, and dynamic `/sitemap.xml` generation.

---

## 🛠 Tech Stack

| Layer | Technology |
|---|---|
| **Framework** | .NET 10 (ASP.NET Core Web API) |
| **Database** | Microsoft SQL Server (Tables & Stored Procedures) |
| **Data Access** | Dapper (`2.1.35`) + `System.Data.SqlClient` |
| **Authentication** | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) + `BCrypt.Net` |
| **Image Processing** | `SkiaSharp` (native `.webp` encoding and compression) |
| **Real-Time** | ASP.NET Core SignalR (`/hubs/chat`) |
| **Serialization & Docs** | `Newtonsoft.Json` + OpenAPI (`Swashbuckle.AspNetCore` & `Scalar.AspNetCore`) |
| **Observability** | `NLog` + `Sentry.AspNetCore` |
| **HTTP Compression** | Brotli Response Compression |

---

## 🏗 Architecture & Project Structure

The solution follows a **clean multi-layered architecture** organized into four projects inside `MangaProjectApi.sln`:

```text
MangaProjectApi/
├── MangaProjectApi/                 # Presentation Layer (Controllers, Hubs, Middleware, Startup)
│   ├── Controllers/                 # REST Controllers (Users, Mangas, Roles, Forum, etc.)
│   ├── CustomMiddleware/            # JwtMiddleware, JwtAttributes ([Authorize], [AdminOnly])
│   ├── Hubs/                        # LiveChatHub (SignalR)
│   ├── Files/                       # Static storage served at /Files (covers, chapters, etc.)
│   ├── appsettings.example.json     # Sample configuration template
│   ├── Program.cs
│   └── Startup.cs                   # DI registration, CORS, JWT, Swagger, SignalR & StaticFiles
│
├── Services/                        # Business Logic & Integrations Layer
│   ├── Interfaces/                  # Service contracts (IMangasService, IImageStorageService, etc.)
│   ├── ImageStorageService.cs       # Automatic .webp conversion & storage via SkiaSharp
│   ├── EmailService.cs              # HTML SMTP email sender for password recovery
│   ├── AntiSpamService.cs           # Rate-limiting / anti-spam guard for chat & comments
│   └── ...                          # Domain-specific service implementations
│
├── Models/                          # Domain Entities, DTOs & Response Wrappers
│   ├── Response.cs                  # Generic HTTP response wrapper
│   ├── Enums.cs                     # Enumerations (RolesEnum, etc.)
│   └── ...                          # Domain models and DataAnnotations DTOs
│
└── MangaWebApi-DB/                  # SQL Server Database Project (SSDT)
    ├── Tables/                      # DDL table scripts
    └── Stored Procedures/           # Stored procedures per module & Create_Master_Data.sql
```

---

## 📋 Prerequisites

- [.NET 10.0 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- **Microsoft SQL Server** (LocalDB, Express, or Developer Edition)
- **Visual Studio 2022** (optional) or **VS Code** / terminal CLI

---

## 🚀 Installation & Setup

### 1. Clone the repository

```bash
git clone https://github.com/anuark22/MangaProjectApi.git
cd MangaProjectApi
```

### 2. Configure `appsettings.json`

Copy [`MangaProjectApi/appsettings.example.json`](MangaProjectApi/appsettings.example.json) to `MangaProjectApi/appsettings.json` and fill in your environment values:

```json
{
  "ConnectionStrings": {
    "connection": "Data Source=YOUR_SQL_SERVER; Initial Catalog=mangawebapi; Integrated Security=true;"
  },
  "Jwt": {
    "Key": "YOUR_JWT_SECRET_KEY_MIN_32_CHARS",
    "Issuer": "https://localhost:44311/",
    "Audience": "https://localhost:44311/"
  },
  "MultimediaBaseUrl": "https://localhost:44311/Files/",
  "Seo": {
    "SiteUrl": "http://localhost:3000"
  },
  "Captcha": {
    "Enabled": false,
    "SiteKey": "YOUR_RECAPTCHA_SITE_KEY",
    "Secret": "YOUR_RECAPTCHA_SECRET_KEY",
    "MinScore": 0.5
  },
  "EmailSettings": {
    "SmtpServer": "smtp.gmail.com",
    "Port": 587,
    "SenderName": "OurMangaSite",
    "SenderEmail": "your_email@gmail.com",
    "Username": "your_email@gmail.com",
    "Password": "YOUR_APP_PASSWORD",
    "EnableSsl": true,
    "FrontendResetUrl": "http://localhost:3000/reset-password"
  }
}
```

> **Note on `EmailSettings`:** Leaving `Username` and `Password` empty in development causes the service to simulate sending emails and log the recovery token to the console so you can test the flow without an SMTP server. For real Gmail delivery, use a Google *App Password*.

### 3. Set up the Database

1. Create an empty database named `mangawebapi` in your SQL Server instance.
2. Publish the `MangaWebApi-DB` SSDT project from Visual Studio **or** execute the SQL scripts in:
   - `MangaWebApi-DB/Tables/*.sql`
   - `MangaWebApi-DB/Stored Procedures/*.sql`
3. On first startup, `Startup.cs` automatically runs the `Create_Master_Data` stored procedure to seed default roles (`CLIENTE`, `ADMIN`, `SCAN`) and base assets.

### 4. Run the API

From the repository root:

```bash
dotnet restore
dotnet build
dotnet run --project MangaProjectApi/MangaProjectApi.csproj
```

Once running, interactive API documentation is available at:
- **Scalar UI (Modern Reference):** `https://localhost:44311/scalar/v1`
- **Swagger UI (Custom Dark Theme):** `https://localhost:44311/swagger` *(or the port configured in `Properties/launchSettings.json`)*

---

## 🔐 Roles & Security

The platform defines three core roles in `Models/Enums.cs` (`RolesEnum`) protected against deletion:

| `RoleId` | Name | Description |
|---|---|---|
| `1` | `CLIENTE` | Standard reader account (assigned on default registration). |
| `2` | `ADMIN` | Full system administrator (roles, applications, audit logs, reports). |
| `3` | `SCAN` | Scanlation member/leader allowed to manage series and upload chapters. |

- Public endpoints are decorated with `[AllowAnonymous]`.
- Protected endpoints validate the `Authorization: Bearer {token}` header via `[Authorize]`.
- Administrative endpoints require `[AdminOnly]` (and `RolesController` / `UsersController` enforce safeguards against deleting default roles or accidentally revoking one's own admin role).

---

## 🖼 Automatic Image Optimization (`.webp`)

All media uploads (`CreateManga`, `UpdateManga`, `CreateGenre`, `CreateNotice`, `CreateScanGroup`, Scan Group `Apply`, `Demographics`, `MangasType`, and chapter pages in `MangaChaptersService`) go through [`IImageStorageService`](Services/Interfaces/IImageStorageService.cs):

1. Validates that the uploaded file matches an allowed image extension (`.jpg`, `.jpeg`, `.png`, `.webp`, `.bmp`, `.jfif`, `.gif`, `.tif`, `.tiff`).
2. Decodes the image in memory with **SkiaSharp**, preserving transparency/alpha channels.
3. Encodes and saves the file under `MangaProjectApi/Files/` (or `Files/Chapters/`) as **`.webp`** (quality `82` by default; `80` for chapter pages).
4. Services automatically prepend `MultimediaBaseUrl` when returning image URLs to clients.

---

## 📡 Main API Endpoints

Controllers follow the `[controller]/[action]` routing convention:

| Module / Controller | Base Route | Responsibilities |
|---|---|---|
| **Users** | `/Users/*` | `Register`, `Login`, `GetUsers`, `GetMyProfile`, `UpdateProfile`, `ChangePassword`, `ForgotPassword`, `ValidateRecoveryToken`, `ResetPassword`, `UpdateUserRole` |
| **Roles** | `/Roles/*` | Full Role CRUD (`GetRoles`, `CreateRole`, `UpdateRole`, `DeleteRole`) with default role protection |
| **Mangas** | `/Mangas/*` | Catalog listing, advanced search & filters, details, and manga CRUD |
| **Chapters** | `/MangaChapters/*` | Chapter listing, bulk page uploads (`MangaPages`), reading, and progress |
| **Genres / Types / Demographics** | `/Genres/*`, `/MangasType/*`, `/Demographics/*`, `/MangaGenres/*` | Taxonomy and category image management |
| **Scan Groups** | `/ScansGroups/*` | Listing and management of scanlation groups |
| **Scan Applications** | `/ScanGroupApplications/*` | `Apply`, `MyApplication`, `GetApplications` (Admin), `ReviewApplication` (approve/reject with atomic group creation and role upgrade) |
| **User Reading List** | `/UserMangaLists/*` | Add, update reading status, and remove mangas from *Your List* |
| **Forum & Community** | `/Forum/*`, `/ChapterComments/*`, `/ChapterReports/*` | Posts, forum/chapter comments, reactions, and issue reports |
| **Notices & Audit** | `/Notices/*`, `/AuditLogs/*` | Featured announcements and administrative audit trail |
| **SEO** | `/sitemap.xml` | Dynamic XML sitemap generation for search engines (`SitemapController`) |

---

## 📦 Standard Response Format

All HTTP responses flow through `HandlerController` using the uniform `Response<T>` contract:

```json
{
  "status": 200,
  "error": false,
  "errorDescription": "",
  "items": [
    {
      "...": "..."
    }
  ]
}
```

For validation or business errors, the API returns the corresponding HTTP status code (`400`, `401`, `403`, `404`, `409`, `500`) with `"error": true` and details in `"errorDescription"`.

---

## 💬 Live Chat (SignalR)

The WebSocket hub is exposed at:

```text
/hubs/chat
```

- Supports JWT authentication via query string (`?access_token={token}`) configured in `Startup.cs`.
- Maintains an in-memory *ring buffer* of the latest **60 messages** synchronized with the `LiveChatMessages` table in SQL Server.
- Includes per-user anti-spam throttling via `IAntiSpamService` and broadcasts live connected user counts.

---

## 🤝 Contributing & License

1. Fork the repository.
2. Create a feature branch (`git checkout -b feature/new-feature`).
3. Follow the existing layered conventions (`Controllers` → `Services` → `Models` → `MangaWebApi-DB`).
4. Ensure the solution builds cleanly (`dotnet build`).
5. Open a *Pull Request* describing your changes.

---

Built for **OurMangaSite** 🚀
