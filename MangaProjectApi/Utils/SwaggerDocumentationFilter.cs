using MangaProjectApi.CustomMiddleware;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MangaProjectApi.Utils
{
    /// <summary>
    /// Adjusts OpenAPI security requirements (JWT lock icons), access badges, and standard HTTP responses per endpoint.
    /// </summary>
    public class SecurityRequirementsOperationFilter : IOperationFilter
    {
        public void Apply(OpenApiOperation operation, OperationFilterContext context)
        {
            var methodAttrs = context.MethodInfo.GetCustomAttributes(true);
            var classAttrs = context.MethodInfo.DeclaringType?.GetCustomAttributes(true) ?? Array.Empty<object>();

            bool allowAnonymous = methodAttrs.OfType<AllowAnonymousAttribute>().Any()
                || (classAttrs.OfType<AllowAnonymousAttribute>().Any() && !methodAttrs.OfType<AuthorizeAttribute>().Any());

            bool adminOnly = methodAttrs.OfType<AdminOnlyAttribute>().Any()
                || classAttrs.OfType<AdminOnlyAttribute>().Any();

            bool requiresAuth = !allowAnonymous && (
                methodAttrs.OfType<AuthorizeAttribute>().Any()
                || classAttrs.OfType<AuthorizeAttribute>().Any()
                || adminOnly);

            string accessBadge = allowAnonymous
                ? "[Public]"
                : adminOnly
                    ? "[Admin / Scan]"
                    : "[JWT]";

            string baseSummary = string.IsNullOrWhiteSpace(operation.Summary)
                ? SplitPascalCase(context.MethodInfo.Name)
                : operation.Summary.Trim();

            if (!baseSummary.StartsWith("[", StringComparison.Ordinal))
            {
                operation.Summary = $"{accessBadge} {baseSummary}";
            }

            if (requiresAuth)
            {
                operation.Security = new List<OpenApiSecurityRequirement>
                {
                    new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "Bearer"
                                }
                            },
                            Array.Empty<string>()
                        }
                    }
                };

                operation.Responses.TryAdd("401", new OpenApiResponse
                {
                    Description = "Unauthorized — Missing, invalid, or expired JWT token."
                });

                if (adminOnly)
                {
                    operation.Responses.TryAdd("403", new OpenApiResponse
                    {
                        Description = "Forbidden — Authenticated user role does not have sufficient permissions."
                    });
                }
            }
            else
            {
                operation.Security?.Clear();
            }

            operation.Responses.TryAdd("400", new OpenApiResponse
            {
                Description = "Bad Request — Validation error in parameters, payload model, or business rules."
            });
            operation.Responses.TryAdd("500", new OpenApiResponse
            {
                Description = "Internal Server Error — Automatically logged to NLog / Sentry."
            });
        }

        private static string SplitPascalCase(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return name;
            return string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? $" {c}" : c.ToString()));
        }
    }

    /// <summary>
    /// Adds detailed technical descriptions to each controller group (Tag) in Swagger.
    /// </summary>
    public class TagDescriptionsDocumentFilter : IDocumentFilter
    {
        public void Apply(OpenApiDocument swaggerDoc, DocumentFilterContext context)
        {
            swaggerDoc.Tags = new List<OpenApiTag>
            {
                new OpenApiTag
                {
                    Name = "Users",
                    Description = "JWT authentication, registration, user profile, SMTP password change/recovery, and role assignment."
                },
                new OpenApiTag
                {
                    Name = "Roles",
                    Description = "System roles CRUD (`CLIENTE`, `ADMIN`, `SCAN`, and custom roles) with protection against deleting default roles."
                },
                new OpenApiTag
                {
                    Name = "Mangas",
                    Description = "Main catalog, advanced filtering (genre, demographic, type, status), series details, and CRUD with automatic `.webp` cover optimization."
                },
                new OpenApiTag
                {
                    Name = "MangaChapters",
                    Description = "Chapter management, bulk page uploads optimized to `.webp`, sequential reading, and reading progress tracking (`UserReadChapters`)."
                },
                new OpenApiTag
                {
                    Name = "Genres",
                    Description = "Manga genre management and `.webp` category artwork."
                },
                new OpenApiTag
                {
                    Name = "Demographics",
                    Description = "Demographic classifications (Shounen, Seinen, Shoujo, Josei) and associated media assets."
                },
                new OpenApiTag
                {
                    Name = "MangasType",
                    Description = "Publication format classification (Manga, Manhwa, Manhua) and icons."
                },
                new OpenApiTag
                {
                    Name = "MangaGenres",
                    Description = "Many-to-many relational mapping between mangas and genres."
                },
                new OpenApiTag
                {
                    Name = "ScansGroups",
                    Description = "Directory and administration of registered scanlation groups."
                },
                new OpenApiTag
                {
                    Name = "ScanGroupApplications",
                    Description = "Scan Group application workflow: submit application (`Apply`), check status (`MyApplication`), and atomic review (`ReviewApplication`)."
                },
                new OpenApiTag
                {
                    Name = "UserMangaLists",
                    Description = "Personal reading list (*Your List*): bookmark titles, update reading status, and remove entries."
                },
                new OpenApiTag
                {
                    Name = "Forum",
                    Description = "Community forum: thread creation, comments, view counters, and reactions."
                },
                new OpenApiTag
                {
                    Name = "ChapterComments",
                    Description = "Reader comments per chapter with moderation support."
                },
                new OpenApiTag
                {
                    Name = "ChapterReports",
                    Description = "Chapter issue/broken-page reporting system and review panel for Scan/Admin."
                },
                new OpenApiTag
                {
                    Name = "Notices",
                    Description = "Featured homepage announcements and news management."
                },
                new OpenApiTag
                {
                    Name = "AuditLogs",
                    Description = "Administrative audit log with traceability for critical system actions."
                },
                new OpenApiTag
                {
                    Name = "Sitemap",
                    Description = "Dynamic `/sitemap.xml` generation for search engine indexing (mangas, chapters, news, and forum)."
                }
            };
        }
    }
}
