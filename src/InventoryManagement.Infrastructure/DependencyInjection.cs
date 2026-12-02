using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryManagement.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        var dataRoot = AppPaths.DataRoot(config);
        services.AddDataProtection().SetApplicationName("InventoryManagement").PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataRoot, "keys", "dataprotection")));
        services.AddHttpContextAccessor();
        services.AddHttpClient();
        services.AddMemoryCache();

        services.AddScoped<CurrentUser>();
        services.AddScoped<ICurrentUser>(sp => sp.GetRequiredService<CurrentUser>());
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton<ILicenceSigner, EcdsaLicenceSigner>();
        services.AddSingleton<ISecretProtector, SecretProtector>();
        services.AddSingleton<SetupTokenProvider>();
        services.AddSingleton<ISetupTokenProvider>(sp => sp.GetRequiredService<SetupTokenProvider>());
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        services.AddScoped<ISmsSender, HttpSmsSender>();
        services.AddScoped<IExportService, ExportService>();
        services.AddScoped<TallyService>();
        services.AddScoped<BackupService>();

        // Application services
        services.AddScoped<SubscriptionService>();
        services.AddScoped<PermissionService>();
        services.AddScoped<AuthService>();
        services.AddScoped<SystemSettingsService>();
        services.AddScoped<SetupService>();
        services.AddScoped<OrganisationService>();
        services.AddScoped<PlanService>();
        services.AddScoped<LicenceService>();
        services.AddScoped<TemplateService>();
        services.AddScoped<RootDashboardService>();
        services.AddScoped<PlatformUserService>();
        services.AddScoped<ReferenceValidator>();
        services.AddScoped<NumberingService>();
        services.AddScoped<MasterDataService>();
        services.AddScoped<StockService>();
        services.AddScoped<NotificationService>();
        services.AddScoped<ApprovalService>();
        services.AddScoped<DocumentDeps>();
        services.AddScoped<DocumentRegistry>();
        services.AddScoped<AssetService>();
        services.AddScoped<IApprovalTarget>(sp => sp.GetRequiredService<AssetService>());
        services.AddScoped<ProductionService>();
        services.AddScoped<PaymentService>();
        services.AddScoped<MenuService>();
        services.AddScoped<EmployeeService>();
        services.AddScoped<RoleService>();
        services.AddScoped<OrganisationSettingsService>();
        services.AddScoped<TaskService>();
        services.AddScoped<ReportService>();
        services.AddScoped<DashboardService>();
        services.AddScoped<LicenceSeatService>();
        services.AddScoped<ProfileService>();
        services.AddScoped<GstComplianceService>();
        services.AddScoped<FinanceService>();
        services.AddScoped<SubcontractService>();
        services.AddScoped<ManufacturingPlanningService>();
        services.AddScoped<CrmService>();
        services.AddScoped<HrService>();
        // Posting hooks run in registration order: compliance guard first, then accounting, then CRM.
        services.AddScoped<IDocumentPostingHook, GstComplianceGuard>();
        services.AddScoped<IDocumentPostingHook>(sp => sp.GetRequiredService<FinanceService>());
        services.AddScoped<IDocumentPostingHook>(sp => sp.GetRequiredService<CrmService>());

        foreach (var type in typeof(IDocumentService).Assembly.GetTypes().Where(t => t.IsClass && !t.IsAbstract && typeof(IDocumentService).IsAssignableFrom(t)))
        {
            services.AddScoped(type);
            services.AddScoped(typeof(IDocumentService), sp => sp.GetRequiredService(type));
            services.AddScoped(typeof(IApprovalTarget), sp => sp.GetRequiredService(type));
        }

        services.AddSingleton<ScheduledJobsService>();
        services.AddHostedService(sp => sp.GetRequiredService<ScheduledJobsService>());
        services.AddHostedService<ReportExportWorker>();
        return services;
    }
}
