using Amazon.Runtime;
using Amazon.S3;
using GHCAA.Application.Interfaces;
using GHCAA.Infrastructure.Data;
using GHCAA.Infrastructure.Gateways;
using GHCAA.Infrastructure.Options;
using GHCAA.Infrastructure.Repositories;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GHCAA.Infrastructure
{
    public static class DependencyInjection
    {
        private const int PgConnectTimeoutSeconds = 15;
        private const int PgCommandTimeoutSeconds = 60;

        // A connection string that names its own Timeout keeps it. Npgsql's default is 15 s too,
        // but a host-set value could be 0 (wait forever), which would stall the boot silently.
        private static string WithConnectTimeout(string connectionString)
        {
            var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
            if (builder.Timeout <= 0) builder.Timeout = PgConnectTimeoutSeconds;
            return builder.ConnectionString;
        }

        public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            // QuestPDF Community License
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            // 1. Configure DbContext dynamically
            var provider = configuration.GetValue<string>("DatabaseProvider") ?? "PgSql";
            var connectionString = GetConnectionString(provider, configuration);

            services.AddMemoryCache();
            services.AddSingleton<SecurityStampCacheInterceptor>();

            // Every migration file is tagged [DbContext(typeof(<Provider>ApplicationDbContext))] (see
            // DbContextShims.cs), and EF's IMigrationsAssembly matches migrations to the pooled
            // context by exact runtime type. Pooling the base ApplicationDbContext type here made
            // that match always fail — ctx.Database.GetMigrations() silently returned zero
            // migrations for every provider, so MigrationBootstrapper's MigrateAsync/self-heal logic
            // was a no-op on every boot, on every environment. Pool the provider-specific shim type
            // so its runtime type lines up with what the migrations are attributed to.
            // MySQL was removed (see docs/adr/0006-drop-mysql-provider.md): no migration was ever
            // attributed to the MySql shim context, so selecting it booted against an empty schema.
            // Sqlite stays, but only for the test-only fast-boot path (WebApplicationFactory-based
            // integration tests set DatabaseProvider=Sqlite with ASP_SEED_PROFILE=Visual, which
            // skips MigrationBootstrapper entirely and calls EnsureCreated() instead — see
            // GHCAA.API/Program.cs's Visual-profile branch). It is not a supported deployment target.
            // Warning 10622 is ignored on purpose. Four relationships (94.1 to 94.3, 94.5) must not take the
            // matching query filter, and the queries on them skip the filtered navigation. See each
            // entity configuration for the reason.
            switch (provider.ToLower())
            {
                case "sqlite":
                    services.AddDbContextPool<ApplicationDbContext, SqliteApplicationDbContext>((sp, options) =>
                    {
                        options.UseSqlite(connectionString, o => o.MigrationsAssembly("GHCAA.Infrastructure"));
                        options.AddInterceptors(sp.GetRequiredService<SecurityStampCacheInterceptor>());
                        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning,
                            Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
                    });
                    break;
                default: // PgSql
                    services.AddDbContextPool<ApplicationDbContext, PgSqlApplicationDbContext>((sp, options) =>
                    {
                        options.UseNpgsql(WithConnectTimeout(connectionString), o => o
                            .MigrationsAssembly("GHCAA.Infrastructure")
                            .CommandTimeout(PgCommandTimeoutSeconds)
                            .ExecutionStrategy(d => new TransactionAwareRetryStrategy(d)));
                        options.AddInterceptors(sp.GetRequiredService<SecurityStampCacheInterceptor>());
                        options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning,
                            Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning));
                    });
                    break;
            }

            // Add Health Checks
            services.AddHealthChecks().AddDbContextCheck<ApplicationDbContext>();

            // Typed options (docs/TODO.md 82.17) — one Configure<T> per section a service binds
            // to, instead of that service parsing IConfiguration["Section:Key"] by hand.
            services.Configure<JwtOptions>(configuration.GetSection("Jwt"));
            services.Configure<GmailSettingsOptions>(configuration.GetSection("GmailSettings"));
            services.Configure<BrevoSettingsOptions>(configuration.GetSection("BrevoSettings"));
            services.Configure<SmsSettingsOptions>(configuration.GetSection("SmsSettings"));
            services.Configure<OtpSettingsOptions>(configuration.GetSection("OtpSettings"));
            services.Configure<ContactUsSettingsOptions>(configuration.GetSection("ContactUsSettings"));
            services.Configure<FileStorageOptions>(configuration.GetSection("FileStorage"));
            services.Configure<AppSettingsOptions>(configuration.GetSection("AppSettings"));
            services.Configure<GeneralSettingsOptions>(configuration.GetSection("GeneralSettings"));
            services.Configure<SslCommerzOptions>(configuration.GetSection("PaymentGateways:SSLCommerz"));
            services.Configure<BkashOptions>(configuration.GetSection("PaymentGateways:Bkash"));
            services.Configure<DGePayOptions>(configuration.GetSection("PaymentGateways:DGePay"));

            // 2. Automated Service Registration
            // Registers classes in .Services namespace against their implemented IInterfaces in GHCAA.Application.Interfaces
            var serviceTypes = typeof(DependencyInjection).Assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract && t.Namespace != null && t.Namespace.Contains("Services")
                    // GreenwebSmsService needs a typed HttpClient, which this loop can't wire — it gets
                    // its own AddHttpClient<ISmsService, ...> registration below instead. Registering it
                    // here too would leave ISmsService double-registered, correct today only because the
                    // HttpClient one happens to run second; excluding it here removes that fragility.
                    && t != typeof(GreenwebSmsService)
                    // Both email services implement IEmailService; EmailSettings:Provider picks one below.
                    && t != typeof(GmailEmailService)
                    && t != typeof(BrevoEmailService)
                    // Both storage services implement IFileStorageService; FileStorage:Provider picks one below.
                    && t != typeof(LocalFileStorageService)
                    && t != typeof(S3FileStorageService)
                    // InstitutionProfileProvider reads its profile pack once at construction and never
                    // changes afterward (the "boot plane", ADR-3 in docs/WHITE_LABEL_PLAN.md) — it needs
                    // AddSingleton below, not the Scoped lifetime this loop applies to everything else.
                    && t != typeof(InstitutionProfileProvider));

            var registeredHere = new HashSet<(Type Interface, Type Implementation)>();
            foreach (var type in serviceTypes)
            {
                var interfaces = type.GetInterfaces()
                    .Where(i => i.Namespace != null && i.Namespace.StartsWith("GHCAA.Application.Interfaces"));

                foreach (var iface in interfaces)
                {
                    if (!registeredHere.Add((iface, type)))
                        continue; // same interface+type pair scanned twice; nothing to gain from a second registration

                    var otherImplementation = registeredHere.FirstOrDefault(r => r.Interface == iface && r.Implementation != type);
                    if (otherImplementation != default)
                    {
                        throw new InvalidOperationException(
                            $"Reflection-based DI registration found two implementations of {iface.Name}: " +
                            $"{otherImplementation.Implementation.Name} and {type.Name}. Register the intended " +
                            "one explicitly instead of relying on scan order to pick a winner.");
                    }

                    services.AddScoped(iface, type);
                }
            }

            // 3. Manual Registrations for non-standard services
            // Registered ahead of OrgConfigService per docs/TODO.md 62.1 — nothing reads from it
            // yet (that's 62.6, a separate phase), but it validates the profile pack at construction,
            // which DependencyInjection.cs's caller resolves eagerly at boot so a bad pack fails loudly
            // before the app starts serving traffic rather than on first use.
            services.AddSingleton<IInstitutionProfileProvider, InstitutionProfileProvider>();
            AddFileStorage(services, configuration);
            services.AddScoped<IThemeService, ThemeService>();
            services.AddScoped<IFileUploadRepository, FileUploadRepository>();
            services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();
            services.AddScoped<IDatabaseHealthService, DatabaseHealthService>();
            services.AddScoped<IPaymentConfigService, PaymentConfigService>();
            services.AddScoped<IPaymentCallbackOrchestrator, PaymentCallbackOrchestrator>();
            services.AddScoped<ISocialAuthConfigService, SocialAuthConfigService>();

            // Payment Gateways (HttpClient instances)
            services.AddHttpClient<SSLCommerzGateway>();
            services.AddHttpClient<BkashGateway>();
            services.AddHttpClient<NagadGateway>();
            services.AddHttpClient<DGePayGateway>();
            services.AddScoped<IPaymentGatewayService, SSLCommerzGateway>();
            services.AddScoped<IPaymentGatewayService, BkashGateway>();
            services.AddScoped<IPaymentGatewayService, NagadGateway>();
            services.AddScoped<IPaymentGatewayService, DGePayGateway>();
            services.AddHttpClient<ISmsService, GreenwebSmsService>();
            AddEmailService(services, configuration);

            return services;
        }

        private static void AddFileStorage(IServiceCollection services, IConfiguration configuration)
        {
            var options = configuration.GetSection("FileStorage").Get<FileStorageOptions>() ?? new FileStorageOptions();

            if (!options.UsesS3)
            {
                // A typo would otherwise fall back to the container disk, which Render wipes on redeploy.
                if (!string.Equals(options.Provider, FileStorageOptions.LocalProvider, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(
                        $"FileStorage:Provider '{options.Provider}' is not supported. Use '{FileStorageOptions.LocalProvider}' or '{FileStorageOptions.S3Provider}'.");

                services.AddScoped<IFileStorageService, LocalFileStorageService>();
                return;
            }

            if (string.IsNullOrWhiteSpace(options.S3.BucketName))
                throw new InvalidOperationException("FileStorage:S3:BucketName must be set when FileStorage:Provider is S3.");

            // Keys, region and endpoint come from the AWS_* environment variables (see S3StorageOptions).
            var s3Config = new AmazonS3Config
            {
                ForcePathStyle = options.S3.ForcePathStyle,
                // S3-compatible services other than AWS often reject the newer default checksums.
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            };
            if (!string.IsNullOrWhiteSpace(options.S3.ServiceUrl))
                s3Config.ServiceURL = options.S3.ServiceUrl;

            services.AddSingleton<IAmazonS3>(_ => new AmazonS3Client(s3Config));
            services.AddScoped<IFileStorageService, S3FileStorageService>();
        }

        private static void AddEmailService(IServiceCollection services, IConfiguration configuration)
        {
            var provider = configuration.GetSection("EmailSettings").Get<EmailSettingsOptions>()?.Provider
                ?? EmailSettingsOptions.Gmail;

            if (EmailSettingsOptions.Normalize(provider) is null)
                // A typo would otherwise fall back to Gmail and fail quietly on a host that blocks SMTP.
                throw new InvalidOperationException(
                    $"EmailSettings:Provider '{provider}' is not supported. Use '{EmailSettingsOptions.Gmail}' or '{EmailSettingsOptions.Brevo}'.");

            // Both senders are registered; EmailServiceRouter picks one per send from the admin setting,
            // with EmailSettings:Provider as the default when the admin has not chosen.
            services.Configure<EmailSettingsOptions>(configuration.GetSection("EmailSettings"));
            services.AddHttpClient<BrevoEmailService>();
            services.AddScoped<GmailEmailService>();
            services.AddScoped<IEmailService, EmailServiceRouter>();
        }

        private static string GetConnectionString(string provider, IConfiguration configuration)
        {
            if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
                return configuration.GetConnectionString("SqliteConnection") ?? "Data Source=ghcaa.db";

            // PgSql (with DATABASE_URL support)
            var conn = configuration.GetConnectionString("PgSqlConnection");
            var envUrl = Environment.GetEnvironmentVariable("DATABASE_URL");

            if (!string.IsNullOrEmpty(envUrl) && (envUrl.StartsWith("postgres://") || envUrl.StartsWith("postgresql://")))
            {
                var uri = new Uri(envUrl);
                var userInfo = uri.UserInfo.Split(':');
                return $"Host={uri.Host};Port={(uri.Port > 0 ? uri.Port : 5432)};Database={uri.LocalPath.TrimStart('/')};Username={(userInfo.Length > 0 ? userInfo[0] : "")};Password={(userInfo.Length > 1 ? userInfo[1] : "")};SslMode=Prefer;Trust Server Certificate=True;";
            }

            return conn ?? throw new InvalidOperationException($"Connection string for {provider} is missing.");
        }
    }
}
