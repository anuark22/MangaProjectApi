# 📚 MangaProjectApi

![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Stored%20Procedures-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
![Dapper](https://img.shields.io/badge/ORM-Dapper-007ACC?style=for-the-badge)
![SignalR](https://img.shields.io/badge/Real--Time-SignalR-10B981?style=for-the-badge)
![WebP](https://img.shields.io/badge/Images-SkiaSharp%20WebP-4285F4?style=for-the-badge)

**MangaProjectApi** es el backend RESTful y en tiempo real (WebSockets) construido en **ASP.NET Core 8** para la plataforma de lectura, comunidad y gestión de scanlation **OurMangaSite**. Provee gestión completa de catálogos de manga, subida de capítulos optimizados automáticamente a `.webp`, sistema de usuarios con autenticación JWT y roles, flujo de postulación para *Scan Groups*, foro comunitario, comentarios, reportes, chat en vivo y auditoría.

---

## 📑 Tabla de Contenidos

- [Características Principales](#-características-principales)
- [Stack Tecnológico](#-stack-tecnológico)
- [Arquitectura y Estructura del Proyecto](#-arquitectura-y-estructura-del-proyecto)
- [Requisitos Previos](#-requisitos-previos)
- [Instalación y Configuración](#-instalación-y-configuración)
  - [1. Clonar el repositorio](#1-clonar-el-repositorio)
  - [2. Configurar `appsettings.json`](#2-configurar-appsettingsjson)
  - [3. Configurar la Base de Datos](#3-configurar-la-base-de-datos)
  - [4. Ejecutar la API](#4-ejecutar-la-api)
- [Sistema de Roles y Seguridad](#-sistema-de-roles-y-seguridad)
- [Optimización Automática de Imágenes (`.webp`)](#-optimización-automática-de-imágenes-webp)
- [Endpoints Principales de la API](#-endpoints-principales-de-la-api)
- [Formato Estándar de Respuesta](#-formato-estándar-de-respuesta)
- [Chat en Vivo (SignalR)](#-chat-en-vivo-signalr)
- [Contribución y Licencia](#-contribución-y-licencia)

---

## ✨ Características Principales

- **Gestión Integral de Catálogo:** CRUD de mangas, capítulos, páginas secuenciales, géneros, demografías, tipos de obra y noticias.
- **Optimización Automática a `.webp`:** Todo archivo de imagen subido (`.jpg`, `.png`, `.bmp`, `.gif`, etc.) es decodificado y comprimido automáticamente a formato **WebP** mediante `SkiaSharp`, reduciendo el consumo de almacenamiento y ancho de banda hasta en un 80%.
- **Autenticación y Seguridad JWT:** Hashing de contraseñas con **BCrypt**, tokens JWT con validación por middleware personalizado y control de acceso por roles (`[Authorize]`, `[AdminOnly]`, `[AllowAnonymous]`).
- **Recuperación de Contraseña por Correo:** Flujo completo con generación de tokens criptográficos con expiración, validación y envío de correos HTML vía SMTP (`EmailService`).
- **Flujo de Solicitudes para Scan Groups:** Los usuarios pueden postularse enviando los datos y logo de su grupo; los administradores aprueban o rechazan desde el dashboard. Al aprobar, una transacción atómica crea el Scan Group y asciende automáticamente el rol del usuario.
- **Comunidad e Interacción:** Foro con publicaciones, comentarios y reacciones; comentarios en capítulos; lista personal de lectura (`UserMangaLists`) con progreso (`UserReadChapters`); y sistema de reportes de capítulos.
- **Chat en Vivo con Anti-Spam:** Hub de **SignalR** (`/hubs/chat`) con historial en memoria persistido en SQL Server, contador de usuarios conectados y protección anti-spam por usuario.
- **Auditoría, Logs y SEO:** Registro de acciones administrativas (`AuditLogs`), bitácora de errores con `NLog` y `Sentry`, compresión Brotli y generación dinámica de `/sitemap.xml`.

---

## 🛠 Stack Tecnológico

| Capa | Tecnología |
|---|---|
| **Framework** | .NET 8 (ASP.NET Core Web API) |
| **Base de Datos** | Microsoft SQL Server (Tablas y Stored Procedures) |
| **Acceso a Datos** | Dapper (`2.1.35`) + `System.Data.SqlClient` |
| **Autenticación** | JWT Bearer (`Microsoft.AspNetCore.Authentication.JwtBearer`) + `BCrypt.Net` |
| **Procesamiento de Imágenes** | `SkiaSharp` (conversión y compresión nativa a `.webp`) |
| **Tiempo Real** | ASP.NET Core SignalR (`/hubs/chat`) |
| **Serialización y Docs** | `Newtonsoft.Json` + Swagger / OpenAPI (`Swashbuckle.AspNetCore`) |
| **Observabilidad** | `NLog` + `Sentry.AspNetCore` |
| **Compresión HTTP** | Brotli Response Compression |

---

## 🏗 Arquitectura y Estructura del Proyecto

El proyecto sigue una **arquitectura multicapa limpia** dividida en cuatro proyectos dentro de `MangaProjectApi.sln`:

```text
MangaProjectApi/
├── MangaProjectApi/                 # Capa de Presentación (Controllers, Hubs, Middleware, Startup)
│   ├── Controllers/                 # Controladores REST (Users, Mangas, Roles, Forum, etc.)
│   ├── CustomMiddleware/            # JwtMiddleware, JwtAttributes ([Authorize], [AdminOnly])
│   ├── Hubs/                        # LiveChatHub (SignalR)
│   ├── Files/                       # Almacenamiento estático servido en /Files (portadas, capítulos, etc.)
│   ├── appsettings.example.json     # Plantilla de configuración de ejemplo
│   ├── Program.cs
│   └── Startup.cs                   # Registro de DI, CORS, JWT, Swagger, SignalR y StaticFiles
│
├── Services/                        # Capa de Lógica de Negocio e Integraciones
│   ├── Interfaces/                  # Contratos de servicios (IMangasService, IImageStorageService, etc.)
│   ├── ImageStorageService.cs       # Conversión y guardado automático a .webp con SkiaSharp
│   ├── EmailService.cs              # Envío de correos HTML SMTP para recuperación de contraseña
│   ├── AntiSpamService.cs           # Control de spam para chat/comentarios
│   └── ...                          # Implementaciones de servicios por dominio
│
├── Models/                          # Capa de Entidades, DTOs y Respuestas
│   ├── Response.cs                  # Wrapper genérico de respuestas HTTP
│   ├── Enums.cs                     # Enumeraciones (RolesEnum, etc.)
│   └── ...                          # Modelos de dominio y DTOs con DataAnnotations
│
└── MangaWebApi-DB/                  # Proyecto de Base de Datos SQL Server (SSDT)
    ├── Tables/                      # Scripts DDL de las tablas
    └── Stored Procedures/           # Procedimientos almacenados por módulo y Create_Master_Data.sql
```

---

## 📋 Requisitos Previos

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Microsoft SQL Server** (LocalDB, Express o Developer Edition)
- **Visual Studio 2022** (opcional) o **VS Code** / terminal CLI

---

## 🚀 Instalación y Configuración

### 1. Clonar el repositorio

```bash
git clone https://github.com/anuark22/MangaProjectApi.git
cd MangaProjectApi
```

### 2. Configurar `appsettings.json`

Copia el archivo de plantilla [`MangaProjectApi/appsettings.example.json`](MangaProjectApi/appsettings.example.json) y renómbralo a `appsettings.json` dentro de `MangaProjectApi/`:

```json
{
  "ConnectionStrings": {
    "connection": "Data Source=TU_SERVIDOR_SQL; Initial Catalog=mangawebapi; Integrated Security=true;"
  },
  "Jwt": {
    "Key": "TU_CLAVE_SECRETA_JWT_MINIMO_32_CARACTERES",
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
    "SenderEmail": "tu_correo@gmail.com",
    "Username": "tu_correo@gmail.com",
    "Password": "TU_APP_PASSWORD",
    "EnableSsl": true,
    "FrontendResetUrl": "http://localhost:3000/reset-password"
  }
}
```

> **Nota sobre `EmailSettings`:** Si dejas `Username` y `Password` vacíos en desarrollo, la API simulará el envío en consola/logs para permitir probar el flujo sin servidor SMTP externo. Para envíos reales con Gmail, utiliza una *Contraseña de aplicación* de Google.

### 3. Configurar la Base de Datos

1. Crea una base de datos vacía llamada `mangawebapi` en tu instancia de SQL Server.
2. Publica el proyecto SSDT `MangaWebApi-DB` desde Visual Studio **o** ejecuta los scripts ubicados en:
   - `MangaWebApi-DB/Tables/*.sql`
   - `MangaWebApi-DB/Stored Procedures/*.sql`
3. Al iniciar la API por primera vez, `Startup.cs` ejecutará automáticamente el procedimiento `Create_Master_Data` para inicializar los roles por defecto (`CLIENTE`, `ADMIN`, `SCAN`) y los recursos base.

### 4. Ejecutar la API

Desde la raíz del repositorio:

```bash
dotnet restore
dotnet build
dotnet run --project MangaProjectApi/MangaProjectApi.csproj
```

Una vez iniciada, podrás acceder a la documentación interactiva de **Swagger** en:
- `https://localhost:44311/swagger` (o el puerto configurado en `Properties/launchSettings.json`).

---

## 🔐 Sistema de Roles y Seguridad

La plataforma define tres roles base en `Models/Enums.cs` (`RolesEnum`) protegidos contra eliminación:

| `RoleId` | Nombre | Descripción |
|---|---|---|
| `1` | `CLIENTE` | Usuario lector estándar (registro por defecto). |
| `2` | `ADMIN` | Administrador total del sistema (gestión de roles, solicitudes, auditoría, reportes). |
| `3` | `SCAN` | Miembro/líder de Scanlation habilitado para gestionar obras y subir capítulos. |

- Los endpoints públicos están marcados con `[AllowAnonymous]`.
- Los endpoints privados validan el token en `Authorization: Bearer {token}` mediante `[Authorize]`.
- Las rutas administrativas requieren el atributo `[AdminOnly]` (y en `RolesController` / `UsersController` incluyen protecciones contra eliminación de roles por defecto o auto-degradación del administrador).

---

## 🖼 Optimización Automática de Imágenes (`.webp`)

Todas las subidas de archivos multimedia (`CreateManga`, `UpdateManga`, `CreateGenre`, `CreateNotice`, `CreateScanGroup`, `Apply` de Scan Groups, `Demographics`, `MangasType` y páginas de capítulos en `MangaChaptersService`) utilizan [`IImageStorageService`](Services/Interfaces/IImageStorageService.cs):

1. Valida que el archivo pertenezca a un formato permitido (`.jpg`, `.jpeg`, `.png`, `.webp`, `.bmp`, `.jfif`, `.gif`, `.tif`, `.tiff`).
2. Decodifica la imagen en memoria con **SkiaSharp** preservando transparencias.
3. Codifica y guarda el archivo en `MangaProjectApi/Files/` (o `Files/Chapters/`) en formato **`.webp`** (calidad `82` por defecto; `80` en páginas de capítulos).
4. Los servicios concatenan automáticamente `MultimediaBaseUrl` al retornar las respuestas al cliente.

---

## 📡 Endpoints Principales de la API

La convención de enrutamiento de los controladores es `[controller]/[action]`:

| Módulo / Controlador | Ruta Base | Responsabilidad |
|---|---|---|
| **Usuarios** | `/Users/*` | `Register`, `Login`, `GetUsers`, `GetMyProfile`, `UpdateProfile`, `ChangePassword`, `ForgotPassword`, `ValidateRecoveryToken`, `ResetPassword`, `UpdateUserRole` |
| **Roles** | `/Roles/*` | CRUD completo de roles (`GetRoles`, `CreateRole`, `UpdateRole`, `DeleteRole`) protegiendo roles por defecto |
| **Mangas** | `/Mangas/*` | Catálogo, búsqueda y filtros avanzados, detalle y CRUD de mangas |
| **Capítulos** | `/MangaChapters/*` | Listado de capítulos, subida masiva de páginas (`MangaPages`), lectura y progreso |
| **Géneros / Tipos / Demografías** | `/Genres/*`, `/MangasType/*`, `/Demographics/*`, `/MangaGenres/*` | Administración de taxonomías e imágenes de clasificación |
| **Scan Groups** | `/ScansGroups/*` | Listado y administración de grupos de scanlation |
| **Solicitudes de Scan** | `/ScanGroupApplications/*` | `Apply`, `MyApplication`, `GetApplications` (Admin), `ReviewApplication` (aprobar/rechazar con creación automática y cambio de rol) |
| **Lista del Usuario** | `/UserMangaLists/*` | Guardar, actualizar estado de lectura y eliminar mangas de *Your List* |
| **Foro y Comunidad** | `/Forum/*`, `/ChapterComments/*`, `/ChapterReports/*` | Publicaciones, comentarios en foro/capítulos, reacciones y reportes |
| **Noticias y Auditoría** | `/Notices/*`, `/AuditLogs/*` | Gestión de noticias destacadas y consulta de bitácora de auditoría |
| **SEO** | `/sitemap.xml` | Generación dinámica de sitemap XML para buscadores (`SitemapController`) |

---

## 📦 Formato Estándar de Respuesta

Todas las respuestas HTTP pasan por `HandlerController` devolviendo un contrato uniforme `Response<T>`:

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

En caso de error de validación o negocio, la API retorna el código HTTP correspondiente (`400`, `401`, `403`, `404`, `409`, `500`) con `"error": true` y el detalle en `"errorDescription"`.

---

## 💬 Chat en Vivo (SignalR)

El servidor expone el hub de WebSockets en:

```text
/hubs/chat
```

- Soporta autenticación JWT vía query string (`?access_token={token}`) configurada en `Startup.cs`.
- Mantiene un *ring buffer* en memoria con los últimos **60 mensajes** sincronizados con la tabla `LiveChatMessages` en SQL Server.
- Incorpora protección anti-spam individual mediante `IAntiSpamService` y emite el conteo de usuarios conectados en tiempo real.

---

## 🤝 Contribución y Licencia

1. Haz un *fork* del proyecto.
2. Crea una rama para tu funcionalidad (`git checkout -b feature/nueva-funcionalidad`).
3. Realiza tus cambios siguiendo las convenciones de capas (`Controllers` → `Services` → `Models` → `MangaWebApi-DB`).
4. Asegúrate de que la solución compile sin errores (`dotnet build`).
5. Envía un *Pull Request* describiendo los cambios realizados.

---

Desarrollado para **OurMangaSite** 🚀
