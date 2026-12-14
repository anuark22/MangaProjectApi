using Microsoft.Extensions.Hosting;
using Services.Interfaces;
using Services;
using System.Diagnostics;
using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Data;
using System.Text;
using Newtonsoft.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Extensions.FileProviders;
using MangaProjectApi.CustomMiddleware;
using MangaProjectApi.Utils;
using Microsoft.OpenApi.Models;
using Scalar.AspNetCore;
using Swashbuckle.AspNetCore.SwaggerUI;
using System.Reflection;

namespace MangaProjectApi
{
    public class Startup
    {
        public IConfiguration _config { get; }
        private readonly IHostEnvironment _hostEnvironment;
        public Startup(IConfiguration configuration, IHostEnvironment hostEnvironment)
        {
            _config = configuration;
            _hostEnvironment = hostEnvironment;
        }
        public void ConfigureServices(IServiceCollection services)
        {
            services.AddEndpointsApiExplorer();
            //if (_config["Production"]!.ToString() == "YES")
            //{
            //    services.AddHostedService<BackgroundJob>();
            //}
            services.AddScoped<IJwtService, JwtService>();
            services.AddScoped<ILogHandler, LogHandlerService>();
            services.AddScoped<IUsersService, UsersService>();
            services.AddScoped<ICommonService, CommonService>();
            services.AddScoped<IGenresService, GenresService>();
            services.AddScoped<IDemographicsService, DemographicsService>();
            services.AddScoped<IScansGroupsService, ScansGroupsService >();
            services.AddScoped<IMangasTypeService, MangasTypeService>();
            services.AddScoped<IMangasService, MangasService>();
            services.AddScoped<IMangaGenresService, MangaGenresService>();
            services.AddScoped<IMangaChaptersService,  MangaChaptersService>();
            services.AddScoped<INoticesService, NoticesService>();
            services.AddScoped<IUserMangaListsService, UserMangaListsService>();
            services.AddScoped<IForumService, ForumService>();
            services.AddScoped<IEmailService, EmailService>();
            services.AddScoped<IRolesService, RolesService>();
            services.AddScoped<IScanGroupApplicationsService, ScanGroupApplicationsService>();
            services.AddScoped<IChapterReportsService, ChapterReportsService>();
            services.AddScoped<IChapterCommentsService, ChapterCommentsService>();
            services.AddScoped<IImageStorageService, ImageStorageService>();
            services.AddScoped<IAuditLogService, AuditLogService>();
            services.AddSingleton<IAntiSpamService, AntiSpamService>();
            services.AddSignalR();
            // 
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "MangaProjectApi · OurMangaSite",
                    Version = "v1",
                    Description = @"
RESTful and real-time backend (**ASP.NET Core 10 + SQL Server + Dapper + SignalR**) powering the **OurMangaSite** platform.

### 🔐 JWT Authentication
1. Sign in via `POST /Users/Login` and copy the `token` field from the response.
2. Click **Authorize** and enter: `Bearer {your_token}` *(authorization persists across page reloads)*.
3. Endpoints tagged **`[Public]`** require no token; **`[JWT]`** require an authenticated user; **`[Admin / Scan]`** require elevated privileges.

### 👥 System Roles (`RolesEnum`)
| `RoleId` | Name | Scope |
|---|---|---|
| `1` | `CLIENTE` | Catalog reading, personal lists (`Your List`), comments, forum, and Scan Group applications. |
| `2` | `ADMIN` | Full administration: roles, Scan Group approvals, reports, notices, and audit logs. |
| `3` | `SCAN` | Series management, bulk chapter uploads, and review of reports on their chapters. |

### 📦 Standard Response Contract (`Response<T>`)
```json
{
  ""status"": 200,
  ""error"": false,
  ""errorDescription"": """",
  ""items"": [ { ""..."": ""..."" } ]
}
```

### 🖼 Media Pipeline & Real-Time
- **Images (`.webp`):** Every uploaded image is automatically decoded and compressed to `.webp` via **SkiaSharp** and served under `/Files/*`.
- **Live Chat (SignalR):** WebSocket hub available at `/hubs/chat` (authenticated via `?access_token={jwt}`)."
                });

                // Include XML comments from Controllers and Models
                var apiXml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
                if (File.Exists(apiXml))
                {
                    c.IncludeXmlComments(apiXml, includeControllerXmlComments: true);
                }
                var modelsXml = Path.Combine(AppContext.BaseDirectory, "Models.xml");
                if (File.Exists(modelsXml))
                {
                    c.IncludeXmlComments(modelsXml);
                }

                // JWT Bearer security definition
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Description = "JWT Authorization header using the Bearer scheme. Example: \"Bearer {token}\"",
                    Name = "Authorization",
                    In = ParameterLocation.Header,
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer"
                });

                // Smart per-endpoint security and module tag descriptions
                c.OperationFilter<SecurityRequirementsOperationFilter>();
                c.DocumentFilter<TagDescriptionsDocumentFilter>();
            });
            services.AddResponseCompression(options =>
            {
                options.EnableForHttps = true;
                options.Providers.Add<BrotliCompressionProvider>();
            });

            CommonService rep = new(_config);
            rep.Query<dynamic>("Create_Master_Data", new object(), CommandType.StoredProcedure);

            services.AddCors(cors => cors.AddPolicy("AllowOrigins", options => options.AllowAnyOrigin().AllowAnyMethod()));
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = (_config["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer no está configurado.")).Trim(),
                    ValidAudience = (_config["Jwt:Audience"] ?? throw new InvalidOperationException("Jwt:Audience no está configurado.")).Trim(),
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"] ?? throw new InvalidOperationException("Jwt:Key no está configurado.")))
                };
                // Permitir lectura de token JWT vía QueryString para WebSockets de SignalR (/hubs/chat)
                options.Events = new JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var accessToken = context.Request.Query["access_token"];
                        var path = context.HttpContext.Request.Path;
                        if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/chat"))
                        {
                            context.Token = accessToken;
                        }
                        return System.Threading.Tasks.Task.CompletedTask;
                    }
                };
            });

            services.AddMvc();
            services.AddControllers().AddNewtonsoftJson((options) =>
            {
                options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
            }); ;
            services.AddRazorPages();
        }
        public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
        {
            if (env.IsDevelopment()) app.UseDeveloperExceptionPage();
            app.UseForwardedHeaders(new ForwardedHeadersOptions
            {
                ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
                                   Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
            });
            app.UseStaticFiles();
            app.UseStaticFiles(new StaticFileOptions()
            {

                FileProvider = new PhysicalFileProvider(
                            Path.Combine(Directory.GetCurrentDirectory(), @"Files")),
                RequestPath = new PathString("/Files")
            });
            app.UseCors(options => options.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
            app.UseHttpsRedirection();
            app.UseRouting();
            app.UseMiddleware<JwtMiddleware>();
            app.UseAuthentication();
            app.UseAuthorization();
            app.UseSwagger();
            app.UseSwaggerUI(c =>
            {
                c.SwaggerEndpoint("/swagger/v1/swagger.json", "OurMangaSite API v1");
                c.DocumentTitle = "OurMangaSite API · Technical Reference";
                c.InjectStylesheet("/swagger-ui/custom.css");
                c.DocExpansion(DocExpansion.None);
                c.DefaultModelsExpandDepth(0);
                c.EnableFilter();
                c.DisplayRequestDuration();
                c.EnableDeepLinking();
                c.ConfigObject.AdditionalItems["persistAuthorization"] = true;
            });
            app.UseDeveloperExceptionPage();
            app.UseResponseCompression();
            app.UseExceptionHandler(exceptionHandlerApp => exceptionHandlerApp.Run(async (context) =>
            {
                var exceptionHandlerFeature = context.Features.Get<IExceptionHandlerFeature>();
                var exception = exceptionHandlerFeature?.Error;

                if (exception != null)
                {
                    var logHandler = context.RequestServices.GetRequiredService<ILogHandler>();
                    await logHandler.WriteErrorAsync(exception);
                    context.Response.StatusCode = 500;
                    context.Response.ContentType = "application/json";

                    var errorResponse = new
                    {
                        StatusCode = 500,
                        Message = "An unexpected error occurred"
                    };

                    await context.Response.WriteAsync(JsonConvert.SerializeObject(errorResponse)).ConfigureAwait(false);
                }
            }));
            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapRazorPages();
                endpoints.MapHub<MangaProjectApi.Hubs.LiveChatHub>("/hubs/chat");
                endpoints.MapScalarApiReference(options =>
                {
                    options.WithTitle("OurMangaSite API · Scalar Reference")
                           .WithTheme(ScalarTheme.DeepSpace)
                           .WithDefaultHttpClient(ScalarTarget.JavaScript, ScalarClient.Fetch)
                           .WithOpenApiRoutePattern("/swagger/{documentName}/swagger.json");
                });
            });
        }
    }
}
