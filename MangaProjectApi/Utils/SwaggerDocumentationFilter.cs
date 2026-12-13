using MangaProjectApi.CustomMiddleware;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MangaProjectApi.Utils
{
    /// <summary>
    /// Ajusta los requisitos de seguridad (candados JWT), etiquetas de acceso y respuestas HTTP estándar en OpenAPI.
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
                ? "[Público]"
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
                    Description = "No autorizado — Token JWT ausente, inválido o expirado."
                });

                if (adminOnly)
                {
                    operation.Responses.TryAdd("403", new OpenApiResponse
                    {
                        Description = "Prohibido — El rol del usuario autenticado no tiene permisos suficientes."
                    });
                }
            }
            else
            {
                operation.Security?.Clear();
            }

            operation.Responses.TryAdd("400", new OpenApiResponse
            {
                Description = "Solicitud inválida — Error de validación en parámetros, modelo o reglas de negocio."
            });
            operation.Responses.TryAdd("500", new OpenApiResponse
            {
                Description = "Error interno del servidor — Registrado automáticamente en la bitácora (NLog / Sentry)."
            });
        }

        private static string SplitPascalCase(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return name;
            return string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? $" {c}" : c.ToString()));
        }
    }

    /// <summary>
    /// Agrega descripciones técnicas detalladas a cada grupo (Tag) de controladores en Swagger.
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
                    Description = "Autenticación JWT, registro, perfil de usuario, cambio/recuperación de contraseña vía SMTP y asignación de roles."
                },
                new OpenApiTag
                {
                    Name = "Roles",
                    Description = "CRUD de roles del sistema (`CLIENTE`, `ADMIN`, `SCAN` y personalizados) con protección contra eliminación de roles por defecto."
                },
                new OpenApiTag
                {
                    Name = "Mangas",
                    Description = "Catálogo principal, filtros avanzados (género, demografía, tipo, estado), detalle de obra y CRUD con portadas convertidas automáticamente a `.webp`."
                },
                new OpenApiTag
                {
                    Name = "MangaChapters",
                    Description = "Gestión de capítulos, subida masiva de páginas optimizadas a `.webp`, lectura secuencial e historial de progreso (`UserReadChapters`)."
                },
                new OpenApiTag
                {
                    Name = "Genres",
                    Description = "Administración de géneros de manga y sus imágenes representativas en `.webp`."
                },
                new OpenApiTag
                {
                    Name = "Demographics",
                    Description = "Gestión de demografías (Shounen, Seinen, Shoujo, Josei) y sus recursos gráficos."
                },
                new OpenApiTag
                {
                    Name = "MangasType",
                    Description = "Clasificación de formato de obra (Manga, Manhwa, Manhua) e íconos asociados."
                },
                new OpenApiTag
                {
                    Name = "MangaGenres",
                    Description = "Asociación relacional muchos-a-muchos entre mangas y géneros."
                },
                new OpenApiTag
                {
                    Name = "ScansGroups",
                    Description = "Directorio y administración de grupos de scanlation registrados en la plataforma."
                },
                new OpenApiTag
                {
                    Name = "ScanGroupApplications",
                    Description = "Flujo de postulación para convertirse en Scan Group: envío de solicitud (`Apply`), consulta de estado (`MyApplication`) y revisión atómica (`ReviewApplication`)."
                },
                new OpenApiTag
                {
                    Name = "UserMangaLists",
                    Description = "Lista personal de lectura (*Your List*): guardar obras, actualizar estado de lectura y eliminarlas."
                },
                new OpenApiTag
                {
                    Name = "Forum",
                    Description = "Foro comunitario: creación de hilos, comentarios, conteo de vistas y reacciones."
                },
                new OpenApiTag
                {
                    Name = "ChapterComments",
                    Description = "Comentarios de lectores por capítulo con moderación."
                },
                new OpenApiTag
                {
                    Name = "ChapterReports",
                    Description = "Sistema de reportes de errores o páginas rotas en capítulos y panel de revisión para Scan/Admin."
                },
                new OpenApiTag
                {
                    Name = "Notices",
                    Description = "Gestión de noticias y anuncios destacados en la portada."
                },
                new OpenApiTag
                {
                    Name = "AuditLogs",
                    Description = "Bitácora de auditoría administrativa con trazabilidad de acciones críticas."
                },
                new OpenApiTag
                {
                    Name = "Sitemap",
                    Description = "Generación dinámica de `/sitemap.xml` para indexación SEO (mangas, capítulos, noticias y foro)."
                }
            };
        }
    }
}
