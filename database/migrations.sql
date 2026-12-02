CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "AuditLogs" (
        "Id" uuid NOT NULL,
        "OrganisationId" uuid,
        "UserId" uuid,
        "UserName" text,
        "Action" text NOT NULL,
        "EntityType" text NOT NULL,
        "EntityId" text,
        "Changes" text,
        "IpAddress" text,
        "IsPrivilegedAccess" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_AuditLogs" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "BackupRecords" (
        "Id" uuid NOT NULL,
        "OrganisationId" uuid,
        "Type" integer NOT NULL,
        "FileName" text NOT NULL,
        "StoragePath" text NOT NULL,
        "SizeBytes" bigint NOT NULL,
        "Checksum" text,
        "Status" integer NOT NULL,
        "Error" text,
        "VerifiedAt" timestamp with time zone,
        "VerificationPassed" boolean,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_BackupRecords" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "BusinessTypes" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "Description" text,
        "IsSystem" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "SortOrder" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_BusinessTypes" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "InventoryLevels" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "Description" text,
        "Rank" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_InventoryLevels" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "LicenceActivations" (
        "Id" uuid NOT NULL,
        "LicenceKeyId" uuid,
        "OrganisationId" uuid NOT NULL,
        "Success" boolean NOT NULL,
        "Message" text NOT NULL,
        "IpAddress" text,
        "Mode" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_LicenceActivations" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "LoginHistories" (
        "Id" uuid NOT NULL,
        "UserId" uuid,
        "OrganisationId" uuid,
        "Username" text NOT NULL,
        "Success" boolean NOT NULL,
        "FailureReason" text,
        "IpAddress" text,
        "UserAgent" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_LoginHistories" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ModuleDefinitions" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "Group" text NOT NULL,
        "ParentCode" text,
        "Route" text,
        "Icon" text,
        "SortOrder" integer NOT NULL,
        "Description" text,
        "SupportedActions" integer NOT NULL,
        "IsCore" boolean NOT NULL,
        "IsMenu" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_ModuleDefinitions" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Notifications" (
        "Id" uuid NOT NULL,
        "OrganisationId" uuid,
        "UserId" uuid NOT NULL,
        "Type" integer NOT NULL,
        "Title" text NOT NULL,
        "Message" text NOT NULL,
        "Link" text,
        "IsRead" boolean NOT NULL,
        "ReadAt" timestamp with time zone,
        "DedupKey" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_Notifications" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SubscriptionPlans" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Description" text,
        "Price" numeric(18,4) NOT NULL,
        "Currency" text NOT NULL,
        "BillingType" integer NOT NULL,
        "DurationDays" integer,
        "MaxUsers" integer NOT NULL,
        "MaxBranches" integer NOT NULL,
        "MaxWarehouses" integer NOT NULL,
        "MaxProducts" integer NOT NULL,
        "StorageLimitMb" integer NOT NULL,
        "EnabledModulesJson" text NOT NULL,
        "EnabledFeaturesJson" text NOT NULL,
        "SupportLevel" text NOT NULL,
        "TrialDays" integer NOT NULL,
        "GraceDays" integer NOT NULL,
        "AutoRenew" boolean NOT NULL,
        "RenewalRules" text,
        "IsFree" boolean NOT NULL,
        "IsLifetime" boolean NOT NULL,
        "IsSystem" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_SubscriptionPlans" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SystemSettings" (
        "Id" uuid NOT NULL,
        "Key" text NOT NULL,
        "Value" text,
        "IsEncrypted" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_SystemSettings" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "UserTokens" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "Purpose" text NOT NULL,
        "TokenHash" text NOT NULL,
        "ExpiresAt" timestamp with time zone NOT NULL,
        "UsedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_UserTokens" PRIMARY KEY ("Id")
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ModuleTemplates" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Description" text,
        "BusinessTypeId" uuid NOT NULL,
        "InventoryLevelId" uuid NOT NULL,
        "IsDefault" boolean NOT NULL,
        "IsActive" boolean NOT NULL,
        "DefaultRolesJson" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_ModuleTemplates" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ModuleTemplates_BusinessTypes_BusinessTypeId" FOREIGN KEY ("BusinessTypeId") REFERENCES "BusinessTypes" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ModuleTemplates_InventoryLevels_InventoryLevelId" FOREIGN KEY ("InventoryLevelId") REFERENCES "InventoryLevels" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Organisations" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "BusinessTypeId" uuid NOT NULL,
        "InventoryLevelId" uuid NOT NULL,
        "ModuleTemplateId" uuid,
        "CustomBusinessCategory" text,
        "Gstin" text,
        "Pan" text,
        "Cin" text,
        "Email" text,
        "Mobile" text,
        "ContactPerson" text,
        "Website" text,
        "Address" text,
        "Country" text,
        "State" text,
        "City" text,
        "PinCode" text,
        "Currency" text NOT NULL,
        "TimeZone" text NOT NULL,
        "FinancialYearStartMonth" integer NOT NULL,
        "Status" integer NOT NULL,
        "SuspensionReason" text,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        "LogoUrl" text,
        "FaviconUrl" text,
        "PrimaryColor" text NOT NULL,
        "SecondaryColor" text NOT NULL,
        "SidebarColor" text,
        "HeaderColor" text,
        "ButtonColor" text,
        "DefaultTheme" text NOT NULL,
        "LoginBannerText" text,
        "AllowCustomBranding" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_Organisations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Organisations_BusinessTypes_BusinessTypeId" FOREIGN KEY ("BusinessTypeId") REFERENCES "BusinessTypes" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_Organisations_InventoryLevels_InventoryLevelId" FOREIGN KEY ("InventoryLevelId") REFERENCES "InventoryLevels" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ModuleTemplateItems" (
        "Id" uuid NOT NULL,
        "ModuleTemplateId" uuid NOT NULL,
        "ModuleCode" text NOT NULL,
        "CustomLabel" text,
        "ParentCode" text,
        "SortOrder" integer NOT NULL,
        "AllowedActions" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_ModuleTemplateItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ModuleTemplateItems_ModuleTemplates_ModuleTemplateId" FOREIGN KEY ("ModuleTemplateId") REFERENCES "ModuleTemplates" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ApprovalRequests" (
        "Id" uuid NOT NULL,
        "DocumentType" text NOT NULL,
        "DocumentId" uuid NOT NULL,
        "DocumentNumber" text,
        "WorkflowId" uuid NOT NULL,
        "CurrentLevel" integer NOT NULL,
        "TotalLevels" integer NOT NULL,
        "Status" integer NOT NULL,
        "RequestedBy" uuid NOT NULL,
        "CompletedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ApprovalRequests" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ApprovalRequests_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ApprovalWorkflows" (
        "Id" uuid NOT NULL,
        "DocumentType" text NOT NULL,
        "Name" text NOT NULL,
        "IsActive" boolean NOT NULL,
        "MinimumAmount" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ApprovalWorkflows" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ApprovalWorkflows_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "AssetCategories" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Kind" integer NOT NULL,
        "DepreciationMethod" integer NOT NULL,
        "UsefulLifeYears" numeric(18,4) NOT NULL,
        "SalvagePercent" numeric(18,4) NOT NULL,
        "DepreciationRatePercent" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_AssetCategories" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AssetCategories_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Attachments" (
        "Id" uuid NOT NULL,
        "EntityType" text NOT NULL,
        "EntityId" uuid NOT NULL,
        "FileName" text NOT NULL,
        "StoragePath" text NOT NULL,
        "ContentType" text NOT NULL,
        "SizeBytes" bigint NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_Attachments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Attachments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Branches" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Address" text,
        "City" text,
        "State" text,
        "Phone" text,
        "Email" text,
        "Gstin" text,
        "IsHeadOffice" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Branches" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Branches_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Brands" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Manufacturer" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Brands" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Brands_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Budgets" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "DepartmentId" uuid,
        "CategoryId" uuid,
        "PeriodStart" timestamp with time zone NOT NULL,
        "PeriodEnd" timestamp with time zone NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Budgets" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Budgets_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Categories" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "ParentId" uuid,
        "ImageUrl" text,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Categories" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Categories_Categories_ParentId" FOREIGN KEY ("ParentId") REFERENCES "Categories" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Categories_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Customers" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "CustomerType" text NOT NULL,
        "ContactPerson" text,
        "Email" text,
        "Phone" text,
        "Mobile" text,
        "Gstin" text,
        "Pan" text,
        "BillingAddress" text,
        "ShippingAddress" text,
        "City" text,
        "State" text,
        "PinCode" text,
        "CreditLimit" numeric(18,4) NOT NULL,
        "CreditDays" integer NOT NULL,
        "OpeningBalance" numeric(18,4) NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Customers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Customers_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Designations" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Designations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Designations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "DocumentSequences" (
        "Id" uuid NOT NULL,
        "DocumentType" text NOT NULL,
        "Prefix" text NOT NULL,
        "FinancialYear" integer NOT NULL,
        "LastNumber" bigint NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_DocumentSequences" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_DocumentSequences_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "IntegrationSettings" (
        "Id" uuid NOT NULL,
        "Provider" text NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "Host" text NOT NULL,
        "Port" integer NOT NULL,
        "CompanyName" text,
        "DetectedProduct" text,
        "DetectedVersion" text,
        "AutoSync" boolean NOT NULL,
        "SyncIntervalMinutes" integer NOT NULL,
        "SyncDirection" text NOT NULL,
        "LastTestedAt" timestamp with time zone,
        "LastTestSuccess" boolean,
        "LastTestMessage" text,
        "LastSyncAt" timestamp with time zone,
        "PurchaseLedger" text,
        "SalesLedger" text,
        "CgstLedger" text,
        "SgstLedger" text,
        "IgstLedger" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_IntegrationSettings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_IntegrationSettings_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "LicenceKeys" (
        "Id" uuid NOT NULL,
        "LicenceNumber" text NOT NULL,
        "OrganisationId" uuid NOT NULL,
        "PlanId" uuid NOT NULL,
        "StartDate" timestamp with time zone NOT NULL,
        "ExpiryDate" timestamp with time zone,
        "AllowedUsers" integer NOT NULL,
        "AllowedBranches" integer NOT NULL,
        "AllowedWarehouses" integer NOT NULL,
        "AllowedModulesJson" text NOT NULL,
        "Status" integer NOT NULL,
        "Token" text NOT NULL,
        "TokenHash" text NOT NULL,
        "GeneratedByName" text,
        "ActivatedAt" timestamp with time zone,
        "ActivatedBy" uuid,
        "RevokedAt" timestamp with time zone,
        "RevocationReason" text,
        "ReissuedFromId" uuid,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_LicenceKeys" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_LicenceKeys_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_LicenceKeys_SubscriptionPlans_PlanId" FOREIGN KEY ("PlanId") REFERENCES "SubscriptionPlans" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "NotificationTemplates" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Channel" text NOT NULL,
        "Subject" text NOT NULL,
        "Body" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_NotificationTemplates" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_NotificationTemplates_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "OrganisationConfigurationSnapshots" (
        "Id" uuid NOT NULL,
        "Reason" text NOT NULL,
        "SnapshotJson" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_OrganisationConfigurationSnapshots" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OrganisationConfigurationSnapshots_Organisations_Organisati~" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "OrganisationModules" (
        "Id" uuid NOT NULL,
        "ModuleCode" text NOT NULL,
        "IsEnabled" boolean NOT NULL,
        "CustomLabel" text,
        "ParentCode" text,
        "SortOrder" integer NOT NULL,
        "AllowedActions" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_OrganisationModules" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OrganisationModules_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "OrganisationSettings" (
        "Id" uuid NOT NULL,
        "DateFormat" text NOT NULL,
        "NumberFormat" text NOT NULL,
        "AllowNegativeStock" boolean NOT NULL,
        "ValuationMethod" integer NOT NULL,
        "ReadOnlyOnExpiry" boolean NOT NULL,
        "AutoPostGrn" boolean NOT NULL,
        "DocumentPrefixesJson" text NOT NULL,
        "LowStockAlertHour" integer NOT NULL,
        "ExpiryAlertDays" integer NOT NULL,
        "SmtpHost" text,
        "SmtpPort" integer,
        "SmtpUsername" text,
        "SmtpPasswordEncrypted" text,
        "FromEmail" text,
        "FromName" text,
        "SmtpUseSsl" boolean NOT NULL,
        "SmsProvider" text,
        "SmsApiUrl" text,
        "SmsApiKeyEncrypted" text,
        "SmsSenderId" text,
        "WhatsAppEnabled" boolean NOT NULL,
        "SupportEmail" text,
        "SupportPhone" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_OrganisationSettings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OrganisationSettings_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "OrganisationSubscriptions" (
        "Id" uuid NOT NULL,
        "PlanId" uuid NOT NULL,
        "StartDate" timestamp with time zone NOT NULL,
        "EndDate" timestamp with time zone,
        "GraceDays" integer NOT NULL,
        "Status" integer NOT NULL,
        "IsCurrent" boolean NOT NULL,
        "LicenceKeyId" uuid,
        "MaxUsers" integer NOT NULL,
        "MaxBranches" integer NOT NULL,
        "MaxWarehouses" integer NOT NULL,
        "MaxProducts" integer NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_OrganisationSubscriptions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_OrganisationSubscriptions_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_OrganisationSubscriptions_SubscriptionPlans_PlanId" FOREIGN KEY ("PlanId") REFERENCES "SubscriptionPlans" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Payments" (
        "Id" uuid NOT NULL,
        "OrganisationId" uuid NOT NULL,
        "PlanId" uuid,
        "LicenceKeyId" uuid,
        "Amount" numeric(18,4) NOT NULL,
        "Currency" text NOT NULL,
        "PaymentDate" timestamp with time zone NOT NULL,
        "Method" text NOT NULL,
        "Reference" text,
        "Status" integer NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_Payments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Payments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ReportExportJobs" (
        "Id" uuid NOT NULL,
        "ReportCode" text NOT NULL,
        "Format" text NOT NULL,
        "ParametersJson" text NOT NULL,
        "Status" integer NOT NULL,
        "FileName" text,
        "StoragePath" text,
        "Error" text,
        "RowCount" integer NOT NULL,
        "CompletedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ReportExportJobs" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ReportExportJobs_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ReportTemplates" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "ReportCode" text NOT NULL,
        "ConfigJson" text NOT NULL,
        "IsShared" boolean NOT NULL,
        "Schedule" text NOT NULL,
        "ScheduleFormat" text NOT NULL,
        "Recipients" text,
        "LastRunAt" timestamp with time zone,
        "NextRunAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ReportTemplates" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ReportTemplates_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Roles" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "Description" text,
        "IsSystem" boolean NOT NULL,
        "HierarchyLevel" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_Roles" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Roles_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Suppliers" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "ContactPerson" text,
        "Email" text,
        "Phone" text,
        "Mobile" text,
        "Gstin" text,
        "Pan" text,
        "Address" text,
        "City" text,
        "State" text,
        "PinCode" text,
        "Country" text,
        "BankName" text,
        "BankAccountNo" text,
        "Ifsc" text,
        "PaymentTermsDays" integer NOT NULL,
        "OpeningBalance" numeric(18,4) NOT NULL,
        "Rating" numeric(18,4) NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Suppliers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Suppliers_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "TallyMappings" (
        "Id" uuid NOT NULL,
        "MappingType" text NOT NULL,
        "LocalId" uuid,
        "LocalName" text NOT NULL,
        "TallyName" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_TallyMappings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TallyMappings_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "TallySyncLogs" (
        "Id" uuid NOT NULL,
        "DocumentType" text NOT NULL,
        "DocumentId" uuid,
        "DocumentNumber" text,
        "Direction" text NOT NULL,
        "Success" boolean NOT NULL,
        "ContentHash" text,
        "RequestXml" text,
        "ResponseText" text,
        "Error" text,
        "IsManual" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_TallySyncLogs" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TallySyncLogs_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "TaskItems" (
        "Id" uuid NOT NULL,
        "Title" text NOT NULL,
        "Description" text,
        "Priority" integer NOT NULL,
        "Status" integer NOT NULL,
        "DueDate" timestamp with time zone,
        "DepartmentId" uuid,
        "CompletedAt" timestamp with time zone,
        "ChecklistJson" text NOT NULL,
        "ReminderSentAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_TaskItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TaskItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Units" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "DecimalPlaces" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Units" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Units_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Users" (
        "Id" uuid NOT NULL,
        "OrganisationId" uuid,
        "UserType" integer NOT NULL,
        "Username" text NOT NULL,
        "NormalizedUsername" text NOT NULL,
        "Email" text NOT NULL,
        "NormalizedEmail" text NOT NULL,
        "PasswordHash" text NOT NULL,
        "FullName" text NOT NULL,
        "Mobile" text,
        "IsActive" boolean NOT NULL,
        "IsOrganisationOwner" boolean NOT NULL,
        "EmailConfirmed" boolean NOT NULL,
        "AccessFailedCount" integer NOT NULL,
        "LockoutEnd" timestamp with time zone,
        "LastLoginAt" timestamp with time zone,
        "MustChangePassword" boolean NOT NULL,
        "SecurityStamp" text NOT NULL,
        "ProfileImageUrl" text,
        "BranchId" uuid,
        "DepartmentId" uuid,
        "IsDeleted" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_Users" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Users_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ApprovalHistories" (
        "Id" uuid NOT NULL,
        "ApprovalRequestId" uuid NOT NULL,
        "Level" integer NOT NULL,
        "Action" integer NOT NULL,
        "UserId" uuid NOT NULL,
        "UserName" text NOT NULL,
        "Comment" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ApprovalHistories" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ApprovalHistories_ApprovalRequests_ApprovalRequestId" FOREIGN KEY ("ApprovalRequestId") REFERENCES "ApprovalRequests" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ApprovalHistories_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ApprovalSteps" (
        "Id" uuid NOT NULL,
        "WorkflowId" uuid NOT NULL,
        "Level" integer NOT NULL,
        "Name" text NOT NULL,
        "RoleId" uuid,
        "UserId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ApprovalSteps" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ApprovalSteps_ApprovalWorkflows_WorkflowId" FOREIGN KEY ("WorkflowId") REFERENCES "ApprovalWorkflows" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ApprovalSteps_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Departments" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "ParentId" uuid,
        "BranchId" uuid,
        "ManagerEmployeeId" uuid,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Departments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Departments_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_Departments_Departments_ParentId" FOREIGN KEY ("ParentId") REFERENCES "Departments" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Departments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Warehouses" (
        "Id" uuid NOT NULL,
        "Name" text NOT NULL,
        "Code" text NOT NULL,
        "BranchId" uuid,
        "WarehouseType" text NOT NULL,
        "Address" text,
        "City" text,
        "ManagerEmployeeId" uuid,
        "IsDefault" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Warehouses" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Warehouses_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_Warehouses_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "RolePermissions" (
        "Id" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        "ModuleCode" text NOT NULL,
        "Actions" integer NOT NULL,
        "DataScope" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_RolePermissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RolePermissions_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_RolePermissions_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "TaskComments" (
        "Id" uuid NOT NULL,
        "TaskItemId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "UserName" text NOT NULL,
        "Comment" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_TaskComments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TaskComments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_TaskComments_TaskItems_TaskItemId" FOREIGN KEY ("TaskItemId") REFERENCES "TaskItems" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Products" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Sku" text NOT NULL,
        "Barcode" text,
        "Name" text NOT NULL,
        "Description" text,
        "ProductType" integer NOT NULL,
        "CategoryId" uuid,
        "SubCategoryId" uuid,
        "BrandId" uuid,
        "Manufacturer" text,
        "UnitId" uuid NOT NULL,
        "HsnCode" text,
        "GstRate" numeric(18,4) NOT NULL,
        "PurchasePrice" numeric(18,4) NOT NULL,
        "SellingPrice" numeric(18,4) NOT NULL,
        "WholesalePrice" numeric(18,4) NOT NULL,
        "Mrp" numeric(18,4) NOT NULL,
        "MinimumStock" numeric(18,4) NOT NULL,
        "MaximumStock" numeric(18,4) NOT NULL,
        "ReorderLevel" numeric(18,4) NOT NULL,
        "ReorderQuantity" numeric(18,4) NOT NULL,
        "ImageUrl" text,
        "TrackBatch" boolean NOT NULL,
        "TrackSerial" boolean NOT NULL,
        "TrackExpiry" boolean NOT NULL,
        "WarrantyMonths" integer NOT NULL,
        "ShelfLifeDays" integer NOT NULL,
        "ParentProductId" uuid,
        "VariantAttributesJson" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Products" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Products_Brands_BrandId" FOREIGN KEY ("BrandId") REFERENCES "Brands" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Products_Categories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "Categories" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Products_Categories_SubCategoryId" FOREIGN KEY ("SubCategoryId") REFERENCES "Categories" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Products_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Products_Products_ParentProductId" FOREIGN KEY ("ParentProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Products_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "UnitConversions" (
        "Id" uuid NOT NULL,
        "FromUnitId" uuid NOT NULL,
        "ToUnitId" uuid NOT NULL,
        "Factor" numeric(18,4) NOT NULL,
        "ProductId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_UnitConversions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UnitConversions_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_UnitConversions_Units_FromUnitId" FOREIGN KEY ("FromUnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_UnitConversions_Units_ToUnitId" FOREIGN KEY ("ToUnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "RefreshTokens" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "SessionId" uuid NOT NULL,
        "TokenHash" text NOT NULL,
        "ExpiresAt" timestamp with time zone NOT NULL,
        "RevokedAt" timestamp with time zone,
        "ReplacedByHash" text,
        "CreatedByIp" text,
        "UserAgent" text,
        "LastUsedAt" timestamp with time zone NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_RefreshTokens" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_RefreshTokens_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "TaskAssignments" (
        "Id" uuid NOT NULL,
        "TaskItemId" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_TaskAssignments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_TaskAssignments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_TaskAssignments_TaskItems_TaskItemId" FOREIGN KEY ("TaskItemId") REFERENCES "TaskItems" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_TaskAssignments_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "UserPermissions" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "ModuleCode" text NOT NULL,
        "Allow" integer NOT NULL,
        "Deny" integer NOT NULL,
        "DataScope" integer,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_UserPermissions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserPermissions_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_UserPermissions_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "UserPreferences" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "Theme" text NOT NULL,
        "ThemeColor" text,
        "SidebarCollapsed" boolean NOT NULL,
        "DashboardWidgetsJson" text NOT NULL,
        "TableDensity" text NOT NULL,
        "Language" text NOT NULL,
        "DateFormat" text,
        "NotificationPrefsJson" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        CONSTRAINT "PK_UserPreferences" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserPreferences_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "UserRoles" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "RoleId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_UserRoles" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserRoles_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_UserRoles_Roles_RoleId" FOREIGN KEY ("RoleId") REFERENCES "Roles" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserRoles_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "EmployeeProfiles" (
        "Id" uuid NOT NULL,
        "UserId" uuid,
        "EmployeeCode" text NOT NULL,
        "FullName" text NOT NULL,
        "Email" text,
        "Mobile" text,
        "DepartmentId" uuid,
        "DesignationId" uuid,
        "BranchId" uuid,
        "ReportingManagerId" uuid,
        "JoiningDate" timestamp with time zone,
        "PhotoUrl" text,
        "Address" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_EmployeeProfiles" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_EmployeeProfiles_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_EmployeeProfiles_Departments_DepartmentId" FOREIGN KEY ("DepartmentId") REFERENCES "Departments" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_EmployeeProfiles_Designations_DesignationId" FOREIGN KEY ("DesignationId") REFERENCES "Designations" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_EmployeeProfiles_EmployeeProfiles_ReportingManagerId" FOREIGN KEY ("ReportingManagerId") REFERENCES "EmployeeProfiles" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_EmployeeProfiles_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_EmployeeProfiles_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE SET NULL
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "DeliveryChallans" (
        "Id" uuid NOT NULL,
        "VehicleNo" text,
        "Transporter" text,
        "ShippingAddress" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "CustomerId" uuid,
        "Channel" integer NOT NULL,
        "PriceList" text NOT NULL,
        CONSTRAINT "PK_DeliveryChallans" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_DeliveryChallans_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_DeliveryChallans_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_DeliveryChallans_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_DeliveryChallans_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "GoodsReceipts" (
        "Id" uuid NOT NULL,
        "SupplierInvoiceNo" text,
        "VehicleNo" text,
        "InvoicedQuantity" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "SupplierId" uuid,
        CONSTRAINT "PK_GoodsReceipts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_GoodsReceipts_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GoodsReceipts_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GoodsReceipts_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GoodsReceipts_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseInvoices" (
        "Id" uuid NOT NULL,
        "SupplierInvoiceNo" text,
        "DueDate" timestamp with time zone,
        "PaidAmount" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "SupplierId" uuid,
        CONSTRAINT "PK_PurchaseInvoices" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseInvoices_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseInvoices_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseInvoices_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseInvoices_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseOrders" (
        "Id" uuid NOT NULL,
        "ExpectedDate" timestamp with time zone,
        "PaymentTerms" text,
        "ShippingAddress" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "SupplierId" uuid,
        CONSTRAINT "PK_PurchaseOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseOrders_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseOrders_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseOrders_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseOrders_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseQuotations" (
        "Id" uuid NOT NULL,
        "ValidUntil" timestamp with time zone,
        "DeliveryDays" integer NOT NULL,
        "IsSelected" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "SupplierId" uuid,
        CONSTRAINT "PK_PurchaseQuotations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseQuotations_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseQuotations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseQuotations_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseQuotations_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseRequisitions" (
        "Id" uuid NOT NULL,
        "RequiredBy" timestamp with time zone,
        "Purpose" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "SupplierId" uuid,
        CONSTRAINT "PK_PurchaseRequisitions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseRequisitions_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseRequisitions_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseRequisitions_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseRequisitions_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseReturns" (
        "Id" uuid NOT NULL,
        "ReturnReason" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "SupplierId" uuid,
        CONSTRAINT "PK_PurchaseReturns" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseReturns_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseReturns_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseReturns_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseReturns_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesInvoices" (
        "Id" uuid NOT NULL,
        "DueDate" timestamp with time zone,
        "PaidAmount" numeric(18,4) NOT NULL,
        "BillingAddress" text,
        "ShippingAddress" text,
        "PlaceOfSupply" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "CustomerId" uuid,
        "Channel" integer NOT NULL,
        "PriceList" text NOT NULL,
        CONSTRAINT "PK_SalesInvoices" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesInvoices_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesInvoices_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesInvoices_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesInvoices_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesOrders" (
        "Id" uuid NOT NULL,
        "DeliveryDate" timestamp with time zone,
        "ShippingAddress" text,
        "ExternalOrderNo" text,
        "FulfilmentStatus" integer NOT NULL,
        "Carrier" text,
        "TrackingNumber" text,
        "ShippedAt" timestamp with time zone,
        "DeliveredAt" timestamp with time zone,
        "PackageCount" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "CustomerId" uuid,
        "Channel" integer NOT NULL,
        "PriceList" text NOT NULL,
        CONSTRAINT "PK_SalesOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesOrders_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesOrders_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesOrders_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesOrders_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesQuotations" (
        "Id" uuid NOT NULL,
        "ValidUntil" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "CustomerId" uuid,
        "Channel" integer NOT NULL,
        "PriceList" text NOT NULL,
        CONSTRAINT "PK_SalesQuotations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesQuotations_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesQuotations_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesQuotations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesQuotations_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesReturns" (
        "Id" uuid NOT NULL,
        "ReturnReason" text,
        "CreditNoteNumber" text,
        "RefundedAmount" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        "CustomerId" uuid,
        "Channel" integer NOT NULL,
        "PriceList" text NOT NULL,
        CONSTRAINT "PK_SalesReturns" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesReturns_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesReturns_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesReturns_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesReturns_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockAdjustments" (
        "Id" uuid NOT NULL,
        "AdjustmentType" integer NOT NULL,
        "Reason" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        CONSTRAINT "PK_StockAdjustments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockAdjustments_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAdjustments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAdjustments_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockAudits" (
        "Id" uuid NOT NULL,
        "IsCycleCount" boolean NOT NULL,
        "CategoryId" uuid,
        "VarianceValue" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        CONSTRAINT "PK_StockAudits" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockAudits_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAudits_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAudits_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockEntries" (
        "Id" uuid NOT NULL,
        "EntryType" integer NOT NULL,
        "SupplierId" uuid,
        "EmployeeId" uuid,
        "IssuedTo" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        CONSTRAINT "PK_StockEntries" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockEntries_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockEntries_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockEntries_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockEntries_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockTransfers" (
        "Id" uuid NOT NULL,
        "ToWarehouseId" uuid,
        "DispatchedAt" timestamp with time zone,
        "ReceivedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "Number" text NOT NULL,
        "DocumentDate" timestamp with time zone NOT NULL,
        "Status" integer NOT NULL,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "SourceDocumentId" uuid,
        "SourceDocumentType" text,
        "SourceDocumentNumber" text,
        "Reference" text,
        "Remarks" text,
        "SubTotal" numeric(18,4) NOT NULL,
        "DiscountTotal" numeric(18,4) NOT NULL,
        "TaxTotal" numeric(18,4) NOT NULL,
        "OtherCharges" numeric(18,4) NOT NULL,
        "GrandTotal" numeric(18,4) NOT NULL,
        "PostedAt" timestamp with time zone,
        "PostedBy" uuid,
        "CancelledAt" timestamp with time zone,
        "CancellationReason" text,
        CONSTRAINT "PK_StockTransfers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockTransfers_Branches_BranchId" FOREIGN KEY ("BranchId") REFERENCES "Branches" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockTransfers_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockTransfers_Warehouses_ToWarehouseId" FOREIGN KEY ("ToWarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockTransfers_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "UserWarehouses" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_UserWarehouses" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserWarehouses_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_UserWarehouses_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_UserWarehouses_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "WarehouseLocations" (
        "Id" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "ParentId" uuid,
        "LocationType" integer NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_WarehouseLocations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WarehouseLocations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_WarehouseLocations_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "BillOfMaterials" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "ProductId" uuid NOT NULL,
        "OutputQuantity" numeric(18,4) NOT NULL,
        "LabourCost" numeric(18,4) NOT NULL,
        "OverheadCost" numeric(18,4) NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_BillOfMaterials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BillOfMaterials_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_BillOfMaterials_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductBarcodes" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "Barcode" text NOT NULL,
        "Symbology" text NOT NULL,
        "PackQuantity" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductBarcodes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductBarcodes_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductBarcodes_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductComponents" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "ComponentProductId" uuid NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductComponents" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductComponents_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductComponents_Products_ComponentProductId" FOREIGN KEY ("ComponentProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductComponents_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductImages" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "Url" text NOT NULL,
        "IsPrimary" boolean NOT NULL,
        "SortOrder" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductImages" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductImages_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductImages_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductSerialNumbers" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "WarehouseId" uuid,
        "SerialNo" text NOT NULL,
        "Imei" text,
        "Status" integer NOT NULL,
        "BatchNo" text,
        "WarrantyExpiry" timestamp with time zone,
        "InwardTransactionId" uuid,
        "OutwardTransactionId" uuid,
        "CustomerId" uuid,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductSerialNumbers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductSerialNumbers_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductSerialNumbers_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "QualityInspections" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid,
        "GoodsReceiptId" uuid,
        "ProductId" uuid NOT NULL,
        "InspectedQuantity" numeric(18,4) NOT NULL,
        "PassedQuantity" numeric(18,4) NOT NULL,
        "RejectedQuantity" numeric(18,4) NOT NULL,
        "Result" integer NOT NULL,
        "Inspector" text,
        "InspectionDate" timestamp with time zone NOT NULL,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_QualityInspections" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_QualityInspections_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_QualityInspections_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockBalances" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        "ReservedQuantity" numeric(18,4) NOT NULL,
        "AverageCost" numeric(18,4) NOT NULL,
        "TotalValue" numeric(18,4) NOT NULL,
        "LastMovementAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_StockBalances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockBalances_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBalances_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBalances_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockBatches" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "BatchNo" text NOT NULL,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "UnitCost" numeric(18,4) NOT NULL,
        "QuantityReceived" numeric(18,4) NOT NULL,
        "QuantityAvailable" numeric(18,4) NOT NULL,
        "ReceivedAt" timestamp with time zone NOT NULL,
        "SourceTransactionId" uuid,
        "IsRecalled" boolean NOT NULL,
        "RecallReason" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_StockBatches" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockBatches_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBatches_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockBatches_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockReservations" (
        "Id" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        "Status" integer NOT NULL,
        "ReferenceType" text NOT NULL,
        "ReferenceId" uuid,
        "ReferenceNumber" text,
        "ExpiresAt" timestamp with time zone,
        "Notes" text,
        "ReleasedAt" timestamp with time zone,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_StockReservations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockReservations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockReservations_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockReservations_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockTransactions" (
        "Id" uuid NOT NULL,
        "TransactionDate" timestamp with time zone NOT NULL,
        "TransactionType" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "LocationId" uuid,
        "CounterWarehouseId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        "TotalCost" numeric(18,4) NOT NULL,
        "BalanceAfter" numeric(18,4) NOT NULL,
        "ValueAfter" numeric(18,4) NOT NULL,
        "BatchId" uuid,
        "BatchNo" text,
        "SerialNumbers" text,
        "ReferenceType" text NOT NULL,
        "ReferenceId" uuid,
        "ReferenceNumber" text,
        "ReferenceLineId" uuid,
        "PostingKey" text NOT NULL,
        "Reason" text,
        "ReversalOfId" uuid,
        "IsReversed" boolean NOT NULL,
        "BranchId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_StockTransactions" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockTransactions_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockTransactions_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockTransactions_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "Assets" (
        "Id" uuid NOT NULL,
        "AssetCode" text NOT NULL,
        "Name" text NOT NULL,
        "CategoryId" uuid NOT NULL,
        "ProductId" uuid,
        "Make" text,
        "Model" text,
        "SerialNumber" text,
        "Imei" text,
        "Specification" text,
        "PurchaseDate" timestamp with time zone,
        "PurchaseCost" numeric(18,4) NOT NULL,
        "SupplierId" uuid,
        "InvoiceNumber" text,
        "WarrantyExpiry" timestamp with time zone,
        "AmcVendor" text,
        "AmcStart" timestamp with time zone,
        "AmcExpiry" timestamp with time zone,
        "AmcCost" numeric(18,4) NOT NULL,
        "LicenceKey" text,
        "LicenceSeats" integer NOT NULL,
        "LicenceExpiry" timestamp with time zone,
        "BranchId" uuid,
        "WarehouseId" uuid,
        "DepartmentId" uuid,
        "Location" text,
        "AssignedEmployeeId" uuid,
        "Status" integer NOT NULL,
        "CurrentValue" numeric(18,4) NOT NULL,
        "AccumulatedDepreciation" numeric(18,4) NOT NULL,
        "LastDepreciationDate" timestamp with time zone,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Assets" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Assets_AssetCategories_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "AssetCategories" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Assets_EmployeeProfiles_AssignedEmployeeId" FOREIGN KEY ("AssignedEmployeeId") REFERENCES "EmployeeProfiles" ("Id") ON DELETE SET NULL,
        CONSTRAINT "FK_Assets_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "DeliveryChallanItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_DeliveryChallanItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_DeliveryChallanItems_DeliveryChallans_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "DeliveryChallans" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_DeliveryChallanItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_DeliveryChallanItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_DeliveryChallanItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "GoodsReceiptItems" (
        "Id" uuid NOT NULL,
        "RejectedQuantity" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_GoodsReceiptItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_GoodsReceiptItems_GoodsReceipts_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "GoodsReceipts" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_GoodsReceiptItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GoodsReceiptItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_GoodsReceiptItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseInvoiceItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_PurchaseInvoiceItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseInvoiceItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseInvoiceItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseInvoiceItems_PurchaseInvoices_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "PurchaseInvoices" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseInvoiceItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SupplierPayments" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "SupplierId" uuid NOT NULL,
        "PurchaseInvoiceId" uuid,
        "PaymentDate" timestamp with time zone NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "Mode" text NOT NULL,
        "Reference" text,
        "Notes" text,
        "IsCancelled" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_SupplierPayments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SupplierPayments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SupplierPayments_PurchaseInvoices_PurchaseInvoiceId" FOREIGN KEY ("PurchaseInvoiceId") REFERENCES "PurchaseInvoices" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SupplierPayments_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseOrderItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_PurchaseOrderItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseOrderItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseOrderItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseOrderItems_PurchaseOrders_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "PurchaseOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseOrderItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseQuotationItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_PurchaseQuotationItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseQuotationItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseQuotationItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseQuotationItems_PurchaseQuotations_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "PurchaseQuotations" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseQuotationItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseRequisitionItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_PurchaseRequisitionItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseRequisitionItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseRequisitionItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseRequisitionItems_PurchaseRequisitions_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "PurchaseRequisitions" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseRequisitionItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "PurchaseReturnItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_PurchaseReturnItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PurchaseReturnItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseReturnItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_PurchaseReturnItems_PurchaseReturns_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "PurchaseReturns" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_PurchaseReturnItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "CustomerPayments" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "CustomerId" uuid NOT NULL,
        "SalesInvoiceId" uuid,
        "PaymentDate" timestamp with time zone NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "Mode" text NOT NULL,
        "Reference" text,
        "Notes" text,
        "IsCancelled" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_CustomerPayments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CustomerPayments_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_CustomerPayments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_CustomerPayments_SalesInvoices_SalesInvoiceId" FOREIGN KEY ("SalesInvoiceId") REFERENCES "SalesInvoices" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesInvoiceItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_SalesInvoiceItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesInvoiceItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesInvoiceItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesInvoiceItems_SalesInvoices_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "SalesInvoices" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SalesInvoiceItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesOrderItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_SalesOrderItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesOrderItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesOrderItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesOrderItems_SalesOrders_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "SalesOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SalesOrderItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesQuotationItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_SalesQuotationItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesQuotationItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesQuotationItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesQuotationItems_SalesQuotations_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "SalesQuotations" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SalesQuotationItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "SalesReturnItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_SalesReturnItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalesReturnItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesReturnItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalesReturnItems_SalesReturns_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "SalesReturns" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_SalesReturnItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockAdjustmentItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_StockAdjustmentItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockAdjustmentItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAdjustmentItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAdjustmentItems_StockAdjustments_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "StockAdjustments" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockAdjustmentItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockAuditItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_StockAuditItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockAuditItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAuditItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockAuditItems_StockAudits_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "StockAudits" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockAuditItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockEntryItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_StockEntryItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockEntryItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockEntryItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockEntryItems_StockEntries_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "StockEntries" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockEntryItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "StockTransferItems" (
        "Id" uuid NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "DocumentId" uuid NOT NULL,
        "LineNo" integer NOT NULL,
        "ProductId" uuid NOT NULL,
        "Description" text,
        "UnitId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Rate" numeric(18,4) NOT NULL,
        "DiscountPercent" numeric(18,4) NOT NULL,
        "DiscountAmount" numeric(18,4) NOT NULL,
        "TaxPercent" numeric(18,4) NOT NULL,
        "TaxAmount" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ProcessedQuantity" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "ManufacturingDate" timestamp with time zone,
        "ExpiryDate" timestamp with time zone,
        "SerialNumbers" text,
        "LocationId" uuid,
        "SourceLineId" uuid,
        "SystemQuantity" numeric(18,4),
        "Direction" integer NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        CONSTRAINT "PK_StockTransferItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_StockTransferItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockTransferItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_StockTransferItems_StockTransfers_DocumentId" FOREIGN KEY ("DocumentId") REFERENCES "StockTransfers" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_StockTransferItems_Units_UnitId" FOREIGN KEY ("UnitId") REFERENCES "Units" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "BillOfMaterialItems" (
        "Id" uuid NOT NULL,
        "BillOfMaterialId" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        "ScrapPercent" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_BillOfMaterialItems" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BillOfMaterialItems_BillOfMaterials_BillOfMaterialId" FOREIGN KEY ("BillOfMaterialId") REFERENCES "BillOfMaterials" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_BillOfMaterialItems_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_BillOfMaterialItems_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductionOrders" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "JobType" integer NOT NULL,
        "BillOfMaterialId" uuid,
        "ProductId" uuid NOT NULL,
        "CustomerId" uuid,
        "PlannedQuantity" numeric(18,4) NOT NULL,
        "ProducedQuantity" numeric(18,4) NOT NULL,
        "ScrapQuantity" numeric(18,4) NOT NULL,
        "RejectedQuantity" numeric(18,4) NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "OutputWarehouseId" uuid NOT NULL,
        "Status" integer NOT NULL,
        "StartDate" timestamp with time zone,
        "DueDate" timestamp with time zone,
        "CompletedAt" timestamp with time zone,
        "MaterialCost" numeric(18,4) NOT NULL,
        "LabourCost" numeric(18,4) NOT NULL,
        "OverheadCost" numeric(18,4) NOT NULL,
        "TotalCost" numeric(18,4) NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        "QuotedPrice" numeric(18,4) NOT NULL,
        "Specifications" text,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductionOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionOrders_BillOfMaterials_BillOfMaterialId" FOREIGN KEY ("BillOfMaterialId") REFERENCES "BillOfMaterials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOrders_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "AssetAssignments" (
        "Id" uuid NOT NULL,
        "AssetId" uuid NOT NULL,
        "EmployeeId" uuid,
        "DepartmentId" uuid,
        "AssignedAt" timestamp with time zone NOT NULL,
        "ExpectedReturnDate" timestamp with time zone,
        "ReturnedAt" timestamp with time zone,
        "ReturnCondition" text,
        "Remarks" text,
        "IsActive" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_AssetAssignments" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AssetAssignments_Assets_AssetId" FOREIGN KEY ("AssetId") REFERENCES "Assets" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AssetAssignments_EmployeeProfiles_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "EmployeeProfiles" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AssetAssignments_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "AssetDepreciations" (
        "Id" uuid NOT NULL,
        "AssetId" uuid NOT NULL,
        "PeriodStart" timestamp with time zone NOT NULL,
        "PeriodEnd" timestamp with time zone NOT NULL,
        "Method" integer NOT NULL,
        "OpeningValue" numeric(18,4) NOT NULL,
        "Amount" numeric(18,4) NOT NULL,
        "ClosingValue" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_AssetDepreciations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AssetDepreciations_Assets_AssetId" FOREIGN KEY ("AssetId") REFERENCES "Assets" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AssetDepreciations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "AssetDisposals" (
        "Id" uuid NOT NULL,
        "AssetId" uuid NOT NULL,
        "DisposalDate" timestamp with time zone NOT NULL,
        "Method" text NOT NULL,
        "BookValue" numeric(18,4) NOT NULL,
        "SaleAmount" numeric(18,4) NOT NULL,
        "Reason" text,
        "Status" integer NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_AssetDisposals" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AssetDisposals_Assets_AssetId" FOREIGN KEY ("AssetId") REFERENCES "Assets" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AssetDisposals_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "AssetMaintenances" (
        "Id" uuid NOT NULL,
        "AssetId" uuid NOT NULL,
        "MaintenanceType" integer NOT NULL,
        "Status" integer NOT NULL,
        "Vendor" text,
        "ScheduledDate" timestamp with time zone NOT NULL,
        "CompletedDate" timestamp with time zone,
        "Cost" numeric(18,4) NOT NULL,
        "Description" text,
        "Resolution" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_AssetMaintenances" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AssetMaintenances_Assets_AssetId" FOREIGN KEY ("AssetId") REFERENCES "Assets" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AssetMaintenances_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "AssetTransfers" (
        "Id" uuid NOT NULL,
        "AssetId" uuid NOT NULL,
        "FromBranchId" uuid,
        "ToBranchId" uuid,
        "FromLocation" text,
        "ToLocation" text,
        "FromDepartmentId" uuid,
        "ToDepartmentId" uuid,
        "TransferDate" timestamp with time zone NOT NULL,
        "Reason" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_AssetTransfers" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AssetTransfers_Assets_AssetId" FOREIGN KEY ("AssetId") REFERENCES "Assets" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_AssetTransfers_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductionMaterials" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "RequiredQuantity" numeric(18,4) NOT NULL,
        "IssuedQuantity" numeric(18,4) NOT NULL,
        "IssuedCost" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductionMaterials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionMaterials_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionMaterials_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "ProductionOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ProductionMaterials_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductionOutputs" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        "UnitCost" numeric(18,4) NOT NULL,
        "BatchNo" text,
        "OutputDate" timestamp with time zone NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductionOutputs" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionOutputs_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOutputs_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "ProductionOrders" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE TABLE "ProductionScraps" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "ProductId" uuid,
        "Quantity" numeric(18,4) NOT NULL,
        "Reason" text,
        "ScrapDate" timestamp with time zone NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductionScraps" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionScraps_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionScraps_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "ProductionOrders" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ApprovalHistories_ApprovalRequestId" ON "ApprovalHistories" ("ApprovalRequestId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ApprovalHistories_OrganisationId" ON "ApprovalHistories" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ApprovalRequests_DocumentType_DocumentId" ON "ApprovalRequests" ("DocumentType", "DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ApprovalRequests_OrganisationId" ON "ApprovalRequests" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ApprovalSteps_OrganisationId" ON "ApprovalSteps" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ApprovalSteps_WorkflowId" ON "ApprovalSteps" ("WorkflowId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ApprovalWorkflows_OrganisationId" ON "ApprovalWorkflows" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetAssignments_AssetId" ON "AssetAssignments" ("AssetId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetAssignments_EmployeeId" ON "AssetAssignments" ("EmployeeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetAssignments_OrganisationId" ON "AssetAssignments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetCategories_OrganisationId" ON "AssetCategories" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_AssetCategories_OrganisationId_Code" ON "AssetCategories" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_AssetDepreciations_AssetId_PeriodEnd" ON "AssetDepreciations" ("AssetId", "PeriodEnd");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetDepreciations_OrganisationId" ON "AssetDepreciations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetDisposals_AssetId" ON "AssetDisposals" ("AssetId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetDisposals_OrganisationId" ON "AssetDisposals" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetMaintenances_AssetId" ON "AssetMaintenances" ("AssetId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetMaintenances_OrganisationId" ON "AssetMaintenances" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Assets_AssignedEmployeeId" ON "Assets" ("AssignedEmployeeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Assets_CategoryId" ON "Assets" ("CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Assets_OrganisationId" ON "Assets" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Assets_OrganisationId_AssetCode" ON "Assets" ("OrganisationId", "AssetCode") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetTransfers_AssetId" ON "AssetTransfers" ("AssetId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AssetTransfers_OrganisationId" ON "AssetTransfers" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Attachments_EntityType_EntityId" ON "Attachments" ("EntityType", "EntityId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Attachments_OrganisationId" ON "Attachments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_AuditLogs_OrganisationId_CreatedAt" ON "AuditLogs" ("OrganisationId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_BillOfMaterialItems_BillOfMaterialId" ON "BillOfMaterialItems" ("BillOfMaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_BillOfMaterialItems_OrganisationId" ON "BillOfMaterialItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_BillOfMaterialItems_ProductId" ON "BillOfMaterialItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_BillOfMaterials_OrganisationId" ON "BillOfMaterials" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_BillOfMaterials_OrganisationId_Code" ON "BillOfMaterials" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_BillOfMaterials_ProductId" ON "BillOfMaterials" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Branches_OrganisationId" ON "Branches" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Branches_OrganisationId_Code" ON "Branches" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Brands_OrganisationId" ON "Brands" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Brands_OrganisationId_Code" ON "Brands" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Budgets_OrganisationId" ON "Budgets" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_BusinessTypes_Code" ON "BusinessTypes" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Categories_OrganisationId" ON "Categories" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Categories_OrganisationId_Code" ON "Categories" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Categories_ParentId" ON "Categories" ("ParentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_CustomerPayments_CustomerId" ON "CustomerPayments" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_CustomerPayments_OrganisationId" ON "CustomerPayments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_CustomerPayments_OrganisationId_Number" ON "CustomerPayments" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_CustomerPayments_SalesInvoiceId" ON "CustomerPayments" ("SalesInvoiceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Customers_OrganisationId" ON "Customers" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Customers_OrganisationId_Code" ON "Customers" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallanItems_DocumentId" ON "DeliveryChallanItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallanItems_OrganisationId" ON "DeliveryChallanItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallanItems_ProductId" ON "DeliveryChallanItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallanItems_UnitId" ON "DeliveryChallanItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallans_BranchId" ON "DeliveryChallans" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallans_CustomerId" ON "DeliveryChallans" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallans_OrganisationId" ON "DeliveryChallans" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_DeliveryChallans_OrganisationId_Number" ON "DeliveryChallans" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallans_OrganisationId_Status_DocumentDate" ON "DeliveryChallans" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DeliveryChallans_WarehouseId" ON "DeliveryChallans" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Departments_BranchId" ON "Departments" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Departments_OrganisationId" ON "Departments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Departments_OrganisationId_Code" ON "Departments" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Departments_ParentId" ON "Departments" ("ParentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Designations_OrganisationId" ON "Designations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Designations_OrganisationId_Code" ON "Designations" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_DocumentSequences_OrganisationId" ON "DocumentSequences" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_DocumentSequences_OrganisationId_DocumentType_FinancialYear" ON "DocumentSequences" ("OrganisationId", "DocumentType", "FinancialYear");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_EmployeeProfiles_BranchId" ON "EmployeeProfiles" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_EmployeeProfiles_DepartmentId" ON "EmployeeProfiles" ("DepartmentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_EmployeeProfiles_DesignationId" ON "EmployeeProfiles" ("DesignationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_EmployeeProfiles_OrganisationId" ON "EmployeeProfiles" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_EmployeeProfiles_OrganisationId_EmployeeCode" ON "EmployeeProfiles" ("OrganisationId", "EmployeeCode") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_EmployeeProfiles_ReportingManagerId" ON "EmployeeProfiles" ("ReportingManagerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_EmployeeProfiles_UserId" ON "EmployeeProfiles" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceiptItems_DocumentId" ON "GoodsReceiptItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceiptItems_OrganisationId" ON "GoodsReceiptItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceiptItems_ProductId" ON "GoodsReceiptItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceiptItems_UnitId" ON "GoodsReceiptItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceipts_BranchId" ON "GoodsReceipts" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceipts_OrganisationId" ON "GoodsReceipts" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_GoodsReceipts_OrganisationId_Number" ON "GoodsReceipts" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceipts_OrganisationId_Status_DocumentDate" ON "GoodsReceipts" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceipts_SupplierId" ON "GoodsReceipts" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_GoodsReceipts_WarehouseId" ON "GoodsReceipts" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_IntegrationSettings_OrganisationId" ON "IntegrationSettings" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_IntegrationSettings_OrganisationId_Provider" ON "IntegrationSettings" ("OrganisationId", "Provider");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_InventoryLevels_Code" ON "InventoryLevels" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_LicenceKeys_LicenceNumber" ON "LicenceKeys" ("LicenceNumber");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_LicenceKeys_OrganisationId" ON "LicenceKeys" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_LicenceKeys_PlanId" ON "LicenceKeys" ("PlanId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_LicenceKeys_TokenHash" ON "LicenceKeys" ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_LoginHistories_OrganisationId_CreatedAt" ON "LoginHistories" ("OrganisationId", "CreatedAt");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_ModuleDefinitions_Code" ON "ModuleDefinitions" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ModuleTemplateItems_ModuleTemplateId" ON "ModuleTemplateItems" ("ModuleTemplateId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ModuleTemplates_BusinessTypeId_InventoryLevelId" ON "ModuleTemplates" ("BusinessTypeId", "InventoryLevelId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ModuleTemplates_InventoryLevelId" ON "ModuleTemplates" ("InventoryLevelId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Notifications_DedupKey" ON "Notifications" ("DedupKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Notifications_UserId_IsRead" ON "Notifications" ("UserId", "IsRead");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_NotificationTemplates_OrganisationId" ON "NotificationTemplates" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_OrganisationConfigurationSnapshots_OrganisationId" ON "OrganisationConfigurationSnapshots" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_OrganisationModules_OrganisationId" ON "OrganisationModules" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_OrganisationModules_OrganisationId_ModuleCode" ON "OrganisationModules" ("OrganisationId", "ModuleCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Organisations_BusinessTypeId" ON "Organisations" ("BusinessTypeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Organisations_Code" ON "Organisations" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Organisations_InventoryLevelId" ON "Organisations" ("InventoryLevelId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_OrganisationSettings_OrganisationId" ON "OrganisationSettings" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_OrganisationSubscriptions_OrganisationId" ON "OrganisationSubscriptions" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_OrganisationSubscriptions_PlanId" ON "OrganisationSubscriptions" ("PlanId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Payments_OrganisationId" ON "Payments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductBarcodes_OrganisationId" ON "ProductBarcodes" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_ProductBarcodes_OrganisationId_Barcode" ON "ProductBarcodes" ("OrganisationId", "Barcode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductBarcodes_ProductId" ON "ProductBarcodes" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductComponents_ComponentProductId" ON "ProductComponents" ("ComponentProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductComponents_OrganisationId" ON "ProductComponents" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductComponents_ProductId" ON "ProductComponents" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductImages_OrganisationId" ON "ProductImages" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductImages_ProductId" ON "ProductImages" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionMaterials_OrganisationId" ON "ProductionMaterials" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionMaterials_ProductId" ON "ProductionMaterials" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionMaterials_ProductionOrderId" ON "ProductionMaterials" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionOrders_BillOfMaterialId" ON "ProductionOrders" ("BillOfMaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionOrders_CustomerId" ON "ProductionOrders" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionOrders_OrganisationId" ON "ProductionOrders" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_ProductionOrders_OrganisationId_Number" ON "ProductionOrders" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionOrders_ProductId" ON "ProductionOrders" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionOutputs_OrganisationId" ON "ProductionOutputs" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionOutputs_ProductionOrderId" ON "ProductionOutputs" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionScraps_OrganisationId" ON "ProductionScraps" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductionScraps_ProductionOrderId" ON "ProductionScraps" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Products_BrandId" ON "Products" ("BrandId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Products_CategoryId" ON "Products" ("CategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Products_OrganisationId" ON "Products" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Products_OrganisationId_Barcode" ON "Products" ("OrganisationId", "Barcode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Products_OrganisationId_Code" ON "Products" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Products_OrganisationId_Sku" ON "Products" ("OrganisationId", "Sku") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Products_ParentProductId" ON "Products" ("ParentProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Products_SubCategoryId" ON "Products" ("SubCategoryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Products_UnitId" ON "Products" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductSerialNumbers_OrganisationId" ON "ProductSerialNumbers" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_ProductSerialNumbers_OrganisationId_ProductId_SerialNo" ON "ProductSerialNumbers" ("OrganisationId", "ProductId", "SerialNo");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ProductSerialNumbers_ProductId" ON "ProductSerialNumbers" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoiceItems_DocumentId" ON "PurchaseInvoiceItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoiceItems_OrganisationId" ON "PurchaseInvoiceItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoiceItems_ProductId" ON "PurchaseInvoiceItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoiceItems_UnitId" ON "PurchaseInvoiceItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoices_BranchId" ON "PurchaseInvoices" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoices_OrganisationId" ON "PurchaseInvoices" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_PurchaseInvoices_OrganisationId_Number" ON "PurchaseInvoices" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoices_OrganisationId_Status_DocumentDate" ON "PurchaseInvoices" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoices_SupplierId" ON "PurchaseInvoices" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseInvoices_WarehouseId" ON "PurchaseInvoices" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrderItems_DocumentId" ON "PurchaseOrderItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrderItems_OrganisationId" ON "PurchaseOrderItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrderItems_ProductId" ON "PurchaseOrderItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrderItems_UnitId" ON "PurchaseOrderItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrders_BranchId" ON "PurchaseOrders" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrders_OrganisationId" ON "PurchaseOrders" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_PurchaseOrders_OrganisationId_Number" ON "PurchaseOrders" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrders_OrganisationId_Status_DocumentDate" ON "PurchaseOrders" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrders_SupplierId" ON "PurchaseOrders" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseOrders_WarehouseId" ON "PurchaseOrders" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotationItems_DocumentId" ON "PurchaseQuotationItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotationItems_OrganisationId" ON "PurchaseQuotationItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotationItems_ProductId" ON "PurchaseQuotationItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotationItems_UnitId" ON "PurchaseQuotationItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotations_BranchId" ON "PurchaseQuotations" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotations_OrganisationId" ON "PurchaseQuotations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_PurchaseQuotations_OrganisationId_Number" ON "PurchaseQuotations" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotations_OrganisationId_Status_DocumentDate" ON "PurchaseQuotations" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotations_SupplierId" ON "PurchaseQuotations" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseQuotations_WarehouseId" ON "PurchaseQuotations" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitionItems_DocumentId" ON "PurchaseRequisitionItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitionItems_OrganisationId" ON "PurchaseRequisitionItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitionItems_ProductId" ON "PurchaseRequisitionItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitionItems_UnitId" ON "PurchaseRequisitionItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitions_BranchId" ON "PurchaseRequisitions" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitions_OrganisationId" ON "PurchaseRequisitions" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_PurchaseRequisitions_OrganisationId_Number" ON "PurchaseRequisitions" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitions_OrganisationId_Status_DocumentDate" ON "PurchaseRequisitions" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitions_SupplierId" ON "PurchaseRequisitions" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseRequisitions_WarehouseId" ON "PurchaseRequisitions" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturnItems_DocumentId" ON "PurchaseReturnItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturnItems_OrganisationId" ON "PurchaseReturnItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturnItems_ProductId" ON "PurchaseReturnItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturnItems_UnitId" ON "PurchaseReturnItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturns_BranchId" ON "PurchaseReturns" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturns_OrganisationId" ON "PurchaseReturns" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_PurchaseReturns_OrganisationId_Number" ON "PurchaseReturns" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturns_OrganisationId_Status_DocumentDate" ON "PurchaseReturns" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturns_SupplierId" ON "PurchaseReturns" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_PurchaseReturns_WarehouseId" ON "PurchaseReturns" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_QualityInspections_OrganisationId" ON "QualityInspections" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_QualityInspections_ProductId" ON "QualityInspections" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_RefreshTokens_SessionId" ON "RefreshTokens" ("SessionId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_RefreshTokens_TokenHash" ON "RefreshTokens" ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_RefreshTokens_UserId" ON "RefreshTokens" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ReportExportJobs_OrganisationId" ON "ReportExportJobs" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_ReportTemplates_OrganisationId" ON "ReportTemplates" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_RolePermissions_OrganisationId" ON "RolePermissions" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_RolePermissions_RoleId_ModuleCode" ON "RolePermissions" ("RoleId", "ModuleCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Roles_OrganisationId" ON "Roles" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Roles_OrganisationId_Code" ON "Roles" ("OrganisationId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoiceItems_DocumentId" ON "SalesInvoiceItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoiceItems_OrganisationId" ON "SalesInvoiceItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoiceItems_ProductId" ON "SalesInvoiceItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoiceItems_UnitId" ON "SalesInvoiceItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoices_BranchId" ON "SalesInvoices" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoices_CustomerId" ON "SalesInvoices" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoices_OrganisationId" ON "SalesInvoices" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SalesInvoices_OrganisationId_Number" ON "SalesInvoices" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoices_OrganisationId_Status_DocumentDate" ON "SalesInvoices" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesInvoices_WarehouseId" ON "SalesInvoices" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrderItems_DocumentId" ON "SalesOrderItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrderItems_OrganisationId" ON "SalesOrderItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrderItems_ProductId" ON "SalesOrderItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrderItems_UnitId" ON "SalesOrderItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrders_BranchId" ON "SalesOrders" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrders_CustomerId" ON "SalesOrders" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrders_OrganisationId" ON "SalesOrders" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SalesOrders_OrganisationId_Number" ON "SalesOrders" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrders_OrganisationId_Status_DocumentDate" ON "SalesOrders" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesOrders_WarehouseId" ON "SalesOrders" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotationItems_DocumentId" ON "SalesQuotationItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotationItems_OrganisationId" ON "SalesQuotationItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotationItems_ProductId" ON "SalesQuotationItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotationItems_UnitId" ON "SalesQuotationItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotations_BranchId" ON "SalesQuotations" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotations_CustomerId" ON "SalesQuotations" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotations_OrganisationId" ON "SalesQuotations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SalesQuotations_OrganisationId_Number" ON "SalesQuotations" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotations_OrganisationId_Status_DocumentDate" ON "SalesQuotations" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesQuotations_WarehouseId" ON "SalesQuotations" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturnItems_DocumentId" ON "SalesReturnItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturnItems_OrganisationId" ON "SalesReturnItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturnItems_ProductId" ON "SalesReturnItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturnItems_UnitId" ON "SalesReturnItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturns_BranchId" ON "SalesReturns" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturns_CustomerId" ON "SalesReturns" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturns_OrganisationId" ON "SalesReturns" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SalesReturns_OrganisationId_Number" ON "SalesReturns" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturns_OrganisationId_Status_DocumentDate" ON "SalesReturns" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SalesReturns_WarehouseId" ON "SalesReturns" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustmentItems_DocumentId" ON "StockAdjustmentItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustmentItems_OrganisationId" ON "StockAdjustmentItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustmentItems_ProductId" ON "StockAdjustmentItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustmentItems_UnitId" ON "StockAdjustmentItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustments_BranchId" ON "StockAdjustments" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustments_OrganisationId" ON "StockAdjustments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_StockAdjustments_OrganisationId_Number" ON "StockAdjustments" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustments_OrganisationId_Status_DocumentDate" ON "StockAdjustments" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAdjustments_WarehouseId" ON "StockAdjustments" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAuditItems_DocumentId" ON "StockAuditItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAuditItems_OrganisationId" ON "StockAuditItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAuditItems_ProductId" ON "StockAuditItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAuditItems_UnitId" ON "StockAuditItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAudits_BranchId" ON "StockAudits" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAudits_OrganisationId" ON "StockAudits" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_StockAudits_OrganisationId_Number" ON "StockAudits" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAudits_OrganisationId_Status_DocumentDate" ON "StockAudits" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockAudits_WarehouseId" ON "StockAudits" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockBalances_OrganisationId" ON "StockBalances" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_StockBalances_OrganisationId_ProductId_WarehouseId" ON "StockBalances" ("OrganisationId", "ProductId", "WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockBalances_ProductId" ON "StockBalances" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockBalances_WarehouseId" ON "StockBalances" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockBatches_OrganisationId" ON "StockBatches" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockBatches_OrganisationId_ProductId_WarehouseId_BatchNo" ON "StockBatches" ("OrganisationId", "ProductId", "WarehouseId", "BatchNo");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockBatches_ProductId" ON "StockBatches" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockBatches_WarehouseId" ON "StockBatches" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntries_BranchId" ON "StockEntries" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntries_OrganisationId" ON "StockEntries" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_StockEntries_OrganisationId_Number" ON "StockEntries" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntries_OrganisationId_Status_DocumentDate" ON "StockEntries" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntries_SupplierId" ON "StockEntries" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntries_WarehouseId" ON "StockEntries" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntryItems_DocumentId" ON "StockEntryItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntryItems_OrganisationId" ON "StockEntryItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntryItems_ProductId" ON "StockEntryItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockEntryItems_UnitId" ON "StockEntryItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockReservations_OrganisationId" ON "StockReservations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockReservations_ProductId" ON "StockReservations" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockReservations_WarehouseId" ON "StockReservations" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransactions_OrganisationId" ON "StockTransactions" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_StockTransactions_OrganisationId_PostingKey" ON "StockTransactions" ("OrganisationId", "PostingKey");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransactions_OrganisationId_ProductId_WarehouseId_Tran~" ON "StockTransactions" ("OrganisationId", "ProductId", "WarehouseId", "TransactionDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransactions_ProductId" ON "StockTransactions" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransactions_ReferenceType_ReferenceId" ON "StockTransactions" ("ReferenceType", "ReferenceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransactions_WarehouseId" ON "StockTransactions" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransferItems_DocumentId" ON "StockTransferItems" ("DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransferItems_OrganisationId" ON "StockTransferItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransferItems_ProductId" ON "StockTransferItems" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransferItems_UnitId" ON "StockTransferItems" ("UnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransfers_BranchId" ON "StockTransfers" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransfers_OrganisationId" ON "StockTransfers" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_StockTransfers_OrganisationId_Number" ON "StockTransfers" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransfers_OrganisationId_Status_DocumentDate" ON "StockTransfers" ("OrganisationId", "Status", "DocumentDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransfers_ToWarehouseId" ON "StockTransfers" ("ToWarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_StockTransfers_WarehouseId" ON "StockTransfers" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SubscriptionPlans_Code" ON "SubscriptionPlans" ("Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SupplierPayments_OrganisationId" ON "SupplierPayments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SupplierPayments_OrganisationId_Number" ON "SupplierPayments" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SupplierPayments_PurchaseInvoiceId" ON "SupplierPayments" ("PurchaseInvoiceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_SupplierPayments_SupplierId" ON "SupplierPayments" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Suppliers_OrganisationId" ON "Suppliers" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Suppliers_OrganisationId_Code" ON "Suppliers" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_SystemSettings_Key" ON "SystemSettings" ("Key");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TallyMappings_OrganisationId" ON "TallyMappings" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_TallyMappings_OrganisationId_MappingType_LocalName" ON "TallyMappings" ("OrganisationId", "MappingType", "LocalName");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TallySyncLogs_OrganisationId" ON "TallySyncLogs" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TallySyncLogs_OrganisationId_DocumentType_DocumentId" ON "TallySyncLogs" ("OrganisationId", "DocumentType", "DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TaskAssignments_OrganisationId" ON "TaskAssignments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TaskAssignments_TaskItemId" ON "TaskAssignments" ("TaskItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TaskAssignments_UserId" ON "TaskAssignments" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TaskComments_OrganisationId" ON "TaskComments" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TaskComments_TaskItemId" ON "TaskComments" ("TaskItemId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_TaskItems_OrganisationId" ON "TaskItems" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UnitConversions_FromUnitId" ON "UnitConversions" ("FromUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UnitConversions_OrganisationId" ON "UnitConversions" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UnitConversions_ToUnitId" ON "UnitConversions" ("ToUnitId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Units_OrganisationId" ON "Units" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Units_OrganisationId_Code" ON "Units" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UserPermissions_OrganisationId" ON "UserPermissions" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_UserPermissions_UserId_ModuleCode" ON "UserPermissions" ("UserId", "ModuleCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_UserPreferences_UserId" ON "UserPreferences" ("UserId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UserRoles_OrganisationId" ON "UserRoles" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UserRoles_RoleId" ON "UserRoles" ("RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_UserRoles_UserId_RoleId" ON "UserRoles" ("UserId", "RoleId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Users_NormalizedEmail" ON "Users" ("NormalizedEmail");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Users_NormalizedUsername" ON "Users" ("NormalizedUsername");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Users_OrganisationId" ON "Users" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_UserTokens_TokenHash" ON "UserTokens" ("TokenHash");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UserWarehouses_OrganisationId" ON "UserWarehouses" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_UserWarehouses_UserId_WarehouseId" ON "UserWarehouses" ("UserId", "WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_UserWarehouses_WarehouseId" ON "UserWarehouses" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_WarehouseLocations_OrganisationId" ON "WarehouseLocations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_WarehouseLocations_WarehouseId_Code" ON "WarehouseLocations" ("WarehouseId", "Code");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Warehouses_BranchId" ON "Warehouses" ("BranchId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE INDEX "IX_Warehouses_OrganisationId" ON "Warehouses" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    CREATE UNIQUE INDEX "IX_Warehouses_OrganisationId_Code" ON "Warehouses" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261201065609_InitialCreate') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261201065609_InitialCreate', '10.0.15');
    END IF;
END $EF$;
COMMIT;

START TRANSACTION;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SupplierPayments" ADD "AccountId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SubscriptionPlans" ADD "ProductSeatsJson" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransfers" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockTransferItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntryItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockEntries" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAudits" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAuditItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustments" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "StockAdjustmentItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturns" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesReturnItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotations" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesQuotationItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrders" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesOrderItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoices" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SalesInvoiceItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturns" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseReturnItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitions" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseRequisitionItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotations" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseQuotationItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrders" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseOrderItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoices" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "PurchaseInvoiceItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "Products" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "OrganisationSubscriptions" ADD "ProductSeatsJson" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "LicenceKeys" ADD "ProductSeatsJson" text NOT NULL DEFAULT '';
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceipts" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "GoodsReceiptItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "CessTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "CgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "IgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "IsInterState" boolean NOT NULL DEFAULT FALSE;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "PartyGstin" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "PlaceOfSupplyCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "SgstTotal" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallans" ADD "SupplierStateCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "CessAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "CessRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "CgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "CgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "HsnCode" text;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "IgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "IgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "SgstAmount" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "SgstRate" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "DeliveryChallanItems" ADD "TaxableValue" numeric(18,4) NOT NULL DEFAULT 0.0;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "CustomerPayments" ADD "AccountId" uuid;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "Accounts" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "AccountType" text NOT NULL,
        "ParentId" uuid,
        "IsGroup" boolean NOT NULL,
        "IsSystem" boolean NOT NULL,
        "SystemCode" text,
        "OpeningBalance" numeric(18,4) NOT NULL,
        "IsBank" boolean NOT NULL,
        "IsCash" boolean NOT NULL,
        "BankName" text,
        "BankAccountNo" text,
        "Ifsc" text,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Accounts" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Accounts_Accounts_ParentId" FOREIGN KEY ("ParentId") REFERENCES "Accounts" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Accounts_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "AttendanceRecords" (
        "Id" uuid NOT NULL,
        "EmployeeId" uuid NOT NULL,
        "AttendanceDate" timestamp with time zone NOT NULL,
        "Status" text NOT NULL,
        "CheckIn" timestamp with time zone,
        "CheckOut" timestamp with time zone,
        "WorkHours" numeric(18,4) NOT NULL,
        "IsPaidLeave" boolean NOT NULL,
        "Remarks" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_AttendanceRecords" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_AttendanceRecords_EmployeeProfiles_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "EmployeeProfiles" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_AttendanceRecords_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "CrmActivities" (
        "Id" uuid NOT NULL,
        "EntityType" text NOT NULL,
        "EntityId" uuid NOT NULL,
        "ActivityType" text NOT NULL,
        "Subject" text NOT NULL,
        "Notes" text,
        "ActivityDate" timestamp with time zone NOT NULL,
        "Outcome" text,
        "NextFollowUpAt" timestamp with time zone,
        "OwnerUserId" uuid,
        "IsDone" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_CrmActivities" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_CrmActivities_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "EInvoiceRecords" (
        "Id" uuid NOT NULL,
        "DocumentType" text NOT NULL,
        "DocumentId" uuid NOT NULL,
        "DocumentNumber" text NOT NULL,
        "Status" text NOT NULL,
        "Irn" text,
        "AckNo" text,
        "AckDate" timestamp with time zone,
        "SignedQrCode" text,
        "SignedInvoice" text,
        "RequestJson" text,
        "ResponseJson" text,
        "Error" text,
        "CancelReason" text,
        "CancelledAt" timestamp with time zone,
        "Source" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_EInvoiceRecords" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_EInvoiceRecords_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "EwayBills" (
        "Id" uuid NOT NULL,
        "DocumentType" text NOT NULL,
        "DocumentId" uuid NOT NULL,
        "DocumentNumber" text NOT NULL,
        "Status" text NOT NULL,
        "EwbNo" text,
        "EwbDate" timestamp with time zone,
        "ValidUpto" timestamp with time zone,
        "SupplyType" text NOT NULL,
        "SubSupplyType" text NOT NULL,
        "DistanceKm" integer NOT NULL,
        "TransMode" text NOT NULL,
        "TransporterId" text,
        "TransporterName" text,
        "TransDocNo" text,
        "TransDocDate" timestamp with time zone,
        "VehicleNo" text,
        "VehicleType" text NOT NULL,
        "TotalValue" numeric(18,4) NOT NULL,
        "RequestJson" text,
        "ResponseJson" text,
        "Error" text,
        "CancelReason" text,
        "CancelledAt" timestamp with time zone,
        "Source" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_EwayBills" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_EwayBills_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "FinanceSettings" (
        "Id" uuid NOT NULL,
        "LockDate" timestamp with time zone,
        "AutoPostDocuments" boolean NOT NULL,
        "DefaultBankAccountId" uuid,
        "DefaultCashAccountId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_FinanceSettings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_FinanceSettings_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "GstComplianceSettings" (
        "Id" uuid NOT NULL,
        "Mode" text NOT NULL,
        "GspBaseUrl" text,
        "ClientId" text,
        "ClientSecretEncrypted" text,
        "ApiUsername" text,
        "ApiPasswordEncrypted" text,
        "EInvoiceEnabled" boolean NOT NULL,
        "EwayBillEnabled" boolean NOT NULL,
        "EwayBillThreshold" numeric(18,4) NOT NULL,
        "LastTestedAt" timestamp with time zone,
        "LastTestMessage" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_GstComplianceSettings" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_GstComplianceSettings_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "Holidaies" (
        "Id" uuid NOT NULL,
        "HolidayDate" timestamp with time zone NOT NULL,
        "Name" text NOT NULL,
        "IsOptional" boolean NOT NULL,
        "BranchId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Holidaies" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Holidaies_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "JournalEntries" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "EntryDate" timestamp with time zone NOT NULL,
        "VoucherType" text NOT NULL,
        "Narration" text,
        "SourceType" text,
        "SourceId" uuid,
        "SourceNumber" text,
        "Status" text NOT NULL,
        "ReversalOfId" uuid,
        "TotalDebit" numeric(18,4) NOT NULL,
        "TotalCredit" numeric(18,4) NOT NULL,
        "PostingKey" text,
        "IsAutomatic" boolean NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_JournalEntries" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_JournalEntries_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "Leads" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "Name" text NOT NULL,
        "CompanyName" text,
        "Email" text,
        "Mobile" text,
        "Source" text NOT NULL,
        "Status" text NOT NULL,
        "OwnerUserId" uuid,
        "ExpectedValue" numeric(18,4) NOT NULL,
        "Requirement" text,
        "Address" text,
        "City" text,
        "State" text,
        "NextFollowUpAt" timestamp with time zone,
        "LostReason" text,
        "ConvertedCustomerId" uuid,
        "ConvertedOpportunityId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Leads" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Leads_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "LeaveTypes" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "AnnualQuota" numeric(18,4) NOT NULL,
        "IsPaid" boolean NOT NULL,
        "CarryForward" boolean NOT NULL,
        "MaxCarryForward" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_LeaveTypes" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_LeaveTypes_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "PayrollRuns" (
        "Id" uuid NOT NULL,
        "Year" integer NOT NULL,
        "Month" integer NOT NULL,
        "Status" text NOT NULL,
        "TotalGross" numeric(18,4) NOT NULL,
        "TotalDeductions" numeric(18,4) NOT NULL,
        "TotalNet" numeric(18,4) NOT NULL,
        "TotalEmployerContribution" numeric(18,4) NOT NULL,
        "JournalEntryId" uuid,
        "PaymentJournalId" uuid,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_PayrollRuns" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_PayrollRuns_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "SalaryStructures" (
        "Id" uuid NOT NULL,
        "EmployeeId" uuid NOT NULL,
        "EffectiveFrom" timestamp with time zone NOT NULL,
        "Basic" numeric(18,4) NOT NULL,
        "Hra" numeric(18,4) NOT NULL,
        "SpecialAllowance" numeric(18,4) NOT NULL,
        "OtherAllowance" numeric(18,4) NOT NULL,
        "PfApplicable" boolean NOT NULL,
        "EsiApplicable" boolean NOT NULL,
        "ProfessionalTax" numeric(18,4) NOT NULL,
        "TdsMonthly" numeric(18,4) NOT NULL,
        "OtherDeduction" numeric(18,4) NOT NULL,
        "BankAccountNo" text,
        "Ifsc" text,
        "Pan" text,
        "Uan" text,
        "EsiNumber" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_SalaryStructures" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SalaryStructures_EmployeeProfiles_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "EmployeeProfiles" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SalaryStructures_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "SubcontractOrders" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "OrderDate" timestamp with time zone NOT NULL,
        "SupplierId" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "BillOfMaterialId" uuid,
        "PlannedQuantity" numeric(18,4) NOT NULL,
        "ReceivedQuantity" numeric(18,4) NOT NULL,
        "ServiceRate" numeric(18,4) NOT NULL,
        "WarehouseId" uuid NOT NULL,
        "JobWorkerWarehouseId" uuid NOT NULL,
        "DueDate" timestamp with time zone,
        "Status" text NOT NULL,
        "MaterialCost" numeric(18,4) NOT NULL,
        "ServiceCost" numeric(18,4) NOT NULL,
        "PurchaseInvoiceId" uuid,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_SubcontractOrders" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SubcontractOrders_BillOfMaterials_BillOfMaterialId" FOREIGN KEY ("BillOfMaterialId") REFERENCES "BillOfMaterials" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractOrders_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractOrders_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractOrders_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractOrders_Warehouses_JobWorkerWarehouseId" FOREIGN KEY ("JobWorkerWarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractOrders_Warehouses_WarehouseId" FOREIGN KEY ("WarehouseId") REFERENCES "Warehouses" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "UserLicenceSeats" (
        "Id" uuid NOT NULL,
        "UserId" uuid NOT NULL,
        "ProductCode" text NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_UserLicenceSeats" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_UserLicenceSeats_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_UserLicenceSeats_Users_UserId" FOREIGN KEY ("UserId") REFERENCES "Users" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "WorkCenters" (
        "Id" uuid NOT NULL,
        "Code" text NOT NULL,
        "Name" text NOT NULL,
        "CostPerHour" numeric(18,4) NOT NULL,
        "CapacityHoursPerDay" numeric(18,4) NOT NULL,
        "Description" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_WorkCenters" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_WorkCenters_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "JournalLines" (
        "Id" uuid NOT NULL,
        "JournalEntryId" uuid NOT NULL,
        "AccountId" uuid NOT NULL,
        "Debit" numeric(18,4) NOT NULL,
        "Credit" numeric(18,4) NOT NULL,
        "PartyType" text,
        "PartyId" uuid,
        "Narration" text,
        "ClearedDate" timestamp with time zone,
        "BankReference" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_JournalLines" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_JournalLines_Accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES "Accounts" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_JournalLines_JournalEntries_JournalEntryId" FOREIGN KEY ("JournalEntryId") REFERENCES "JournalEntries" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_JournalLines_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "Opportunities" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "Name" text NOT NULL,
        "CustomerId" uuid,
        "LeadId" uuid,
        "Stage" text NOT NULL,
        "Probability" numeric(18,4) NOT NULL,
        "ExpectedValue" numeric(18,4) NOT NULL,
        "ExpectedCloseDate" timestamp with time zone,
        "OwnerUserId" uuid,
        "SalesQuotationId" uuid,
        "SalesOrderId" uuid,
        "LostReason" text,
        "ClosedAt" timestamp with time zone,
        "Notes" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        "IsActive" boolean NOT NULL,
        "IsDeleted" boolean NOT NULL,
        "DeletedAt" timestamp with time zone,
        CONSTRAINT "PK_Opportunities" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Opportunities_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Opportunities_Leads_LeadId" FOREIGN KEY ("LeadId") REFERENCES "Leads" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Opportunities_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "LeaveApplications" (
        "Id" uuid NOT NULL,
        "Number" text NOT NULL,
        "EmployeeId" uuid NOT NULL,
        "LeaveTypeId" uuid NOT NULL,
        "FromDate" timestamp with time zone NOT NULL,
        "ToDate" timestamp with time zone NOT NULL,
        "HalfDay" boolean NOT NULL,
        "Days" numeric(18,4) NOT NULL,
        "Reason" text,
        "Status" text NOT NULL,
        "DecidedBy" uuid,
        "DecidedAt" timestamp with time zone,
        "DecisionComment" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_LeaveApplications" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_LeaveApplications_EmployeeProfiles_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "EmployeeProfiles" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_LeaveApplications_LeaveTypes_LeaveTypeId" FOREIGN KEY ("LeaveTypeId") REFERENCES "LeaveTypes" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_LeaveApplications_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "Payslips" (
        "Id" uuid NOT NULL,
        "PayrollRunId" uuid NOT NULL,
        "EmployeeId" uuid NOT NULL,
        "MonthDays" numeric(18,4) NOT NULL,
        "PaidDays" numeric(18,4) NOT NULL,
        "LopDays" numeric(18,4) NOT NULL,
        "Basic" numeric(18,4) NOT NULL,
        "Hra" numeric(18,4) NOT NULL,
        "SpecialAllowance" numeric(18,4) NOT NULL,
        "OtherAllowance" numeric(18,4) NOT NULL,
        "Gross" numeric(18,4) NOT NULL,
        "PfEmployee" numeric(18,4) NOT NULL,
        "PfEmployer" numeric(18,4) NOT NULL,
        "EsiEmployee" numeric(18,4) NOT NULL,
        "EsiEmployer" numeric(18,4) NOT NULL,
        "ProfessionalTax" numeric(18,4) NOT NULL,
        "Tds" numeric(18,4) NOT NULL,
        "OtherDeduction" numeric(18,4) NOT NULL,
        "TotalDeductions" numeric(18,4) NOT NULL,
        "NetPay" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_Payslips" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_Payslips_EmployeeProfiles_EmployeeId" FOREIGN KEY ("EmployeeId") REFERENCES "EmployeeProfiles" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Payslips_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_Payslips_PayrollRuns_PayrollRunId" FOREIGN KEY ("PayrollRunId") REFERENCES "PayrollRuns" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "SubcontractMaterials" (
        "Id" uuid NOT NULL,
        "SubcontractOrderId" uuid NOT NULL,
        "ProductId" uuid NOT NULL,
        "QuantityPerUnit" numeric(18,4) NOT NULL,
        "RequiredQuantity" numeric(18,4) NOT NULL,
        "SentQuantity" numeric(18,4) NOT NULL,
        "ConsumedQuantity" numeric(18,4) NOT NULL,
        "ReturnedQuantity" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_SubcontractMaterials" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SubcontractMaterials_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractMaterials_Products_ProductId" FOREIGN KEY ("ProductId") REFERENCES "Products" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractMaterials_SubcontractOrders_SubcontractOrderId" FOREIGN KEY ("SubcontractOrderId") REFERENCES "SubcontractOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "SubcontractMovements" (
        "Id" uuid NOT NULL,
        "SubcontractOrderId" uuid NOT NULL,
        "Number" text NOT NULL,
        "MovementType" text NOT NULL,
        "MovementDate" timestamp with time zone NOT NULL,
        "LinesJson" text NOT NULL,
        "Quantity" numeric(18,4) NOT NULL,
        "Value" numeric(18,4) NOT NULL,
        "VehicleNo" text,
        "Remarks" text,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_SubcontractMovements" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_SubcontractMovements_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_SubcontractMovements_SubcontractOrders_SubcontractOrderId" FOREIGN KEY ("SubcontractOrderId") REFERENCES "SubcontractOrders" ("Id") ON DELETE CASCADE
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "BomOperations" (
        "Id" uuid NOT NULL,
        "BillOfMaterialId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Name" text NOT NULL,
        "WorkCenterId" uuid,
        "SetupMinutes" numeric(18,4) NOT NULL,
        "RunMinutesPerUnit" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_BomOperations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_BomOperations_BillOfMaterials_BillOfMaterialId" FOREIGN KEY ("BillOfMaterialId") REFERENCES "BillOfMaterials" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_BomOperations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_BomOperations_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "WorkCenters" ("Id") ON DELETE SET NULL
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE TABLE "ProductionOperations" (
        "Id" uuid NOT NULL,
        "ProductionOrderId" uuid NOT NULL,
        "Sequence" integer NOT NULL,
        "Name" text NOT NULL,
        "WorkCenterId" uuid,
        "PlannedMinutes" numeric(18,4) NOT NULL,
        "ActualMinutes" numeric(18,4) NOT NULL,
        "CompletedQuantity" numeric(18,4) NOT NULL,
        "Status" text NOT NULL,
        "StartedAt" timestamp with time zone,
        "CompletedAt" timestamp with time zone,
        "Operator" text,
        "Cost" numeric(18,4) NOT NULL,
        "CreatedAt" timestamp with time zone NOT NULL,
        "CreatedBy" uuid,
        "UpdatedAt" timestamp with time zone,
        "UpdatedBy" uuid,
        "OrganisationId" uuid NOT NULL,
        CONSTRAINT "PK_ProductionOperations" PRIMARY KEY ("Id"),
        CONSTRAINT "FK_ProductionOperations_Organisations_OrganisationId" FOREIGN KEY ("OrganisationId") REFERENCES "Organisations" ("Id") ON DELETE RESTRICT,
        CONSTRAINT "FK_ProductionOperations_ProductionOrders_ProductionOrderId" FOREIGN KEY ("ProductionOrderId") REFERENCES "ProductionOrders" ("Id") ON DELETE CASCADE,
        CONSTRAINT "FK_ProductionOperations_WorkCenters_WorkCenterId" FOREIGN KEY ("WorkCenterId") REFERENCES "WorkCenters" ("Id") ON DELETE SET NULL
    );
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SupplierPayments_AccountId" ON "SupplierPayments" ("AccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_CustomerPayments_AccountId" ON "CustomerPayments" ("AccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Accounts_OrganisationId" ON "Accounts" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_Accounts_OrganisationId_Code" ON "Accounts" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Accounts_OrganisationId_SystemCode" ON "Accounts" ("OrganisationId", "SystemCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Accounts_ParentId" ON "Accounts" ("ParentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_AttendanceRecords_EmployeeId_AttendanceDate" ON "AttendanceRecords" ("EmployeeId", "AttendanceDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_AttendanceRecords_OrganisationId" ON "AttendanceRecords" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_BomOperations_BillOfMaterialId" ON "BomOperations" ("BillOfMaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_BomOperations_OrganisationId" ON "BomOperations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_BomOperations_WorkCenterId" ON "BomOperations" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_CrmActivities_EntityType_EntityId" ON "CrmActivities" ("EntityType", "EntityId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_CrmActivities_OrganisationId" ON "CrmActivities" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_EInvoiceRecords_Irn" ON "EInvoiceRecords" ("Irn");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_EInvoiceRecords_OrganisationId" ON "EInvoiceRecords" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_EInvoiceRecords_OrganisationId_DocumentType_DocumentId" ON "EInvoiceRecords" ("OrganisationId", "DocumentType", "DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_EwayBills_EwbNo" ON "EwayBills" ("EwbNo");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_EwayBills_OrganisationId" ON "EwayBills" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_EwayBills_OrganisationId_DocumentType_DocumentId" ON "EwayBills" ("OrganisationId", "DocumentType", "DocumentId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_FinanceSettings_OrganisationId" ON "FinanceSettings" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_GstComplianceSettings_OrganisationId" ON "GstComplianceSettings" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Holidaies_OrganisationId" ON "Holidaies" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Holidaies_OrganisationId_HolidayDate" ON "Holidaies" ("OrganisationId", "HolidayDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalEntries_OrganisationId" ON "JournalEntries" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalEntries_OrganisationId_EntryDate" ON "JournalEntries" ("OrganisationId", "EntryDate");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_JournalEntries_OrganisationId_Number" ON "JournalEntries" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_JournalEntries_OrganisationId_PostingKey" ON "JournalEntries" ("OrganisationId", "PostingKey") WHERE "PostingKey" IS NOT NULL;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalEntries_SourceType_SourceId" ON "JournalEntries" ("SourceType", "SourceId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalLines_AccountId" ON "JournalLines" ("AccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalLines_JournalEntryId" ON "JournalLines" ("JournalEntryId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalLines_OrganisationId" ON "JournalLines" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalLines_OrganisationId_AccountId" ON "JournalLines" ("OrganisationId", "AccountId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_JournalLines_PartyType_PartyId" ON "JournalLines" ("PartyType", "PartyId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Leads_OrganisationId" ON "Leads" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_Leads_OrganisationId_Number" ON "Leads" ("OrganisationId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Leads_OrganisationId_Status" ON "Leads" ("OrganisationId", "Status");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_LeaveApplications_EmployeeId" ON "LeaveApplications" ("EmployeeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_LeaveApplications_LeaveTypeId" ON "LeaveApplications" ("LeaveTypeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_LeaveApplications_OrganisationId" ON "LeaveApplications" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_LeaveApplications_OrganisationId_Number" ON "LeaveApplications" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_LeaveTypes_OrganisationId" ON "LeaveTypes" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_LeaveTypes_OrganisationId_Code" ON "LeaveTypes" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Opportunities_CustomerId" ON "Opportunities" ("CustomerId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Opportunities_LeadId" ON "Opportunities" ("LeadId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Opportunities_OrganisationId" ON "Opportunities" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_Opportunities_OrganisationId_Number" ON "Opportunities" ("OrganisationId", "Number") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_PayrollRuns_OrganisationId" ON "PayrollRuns" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_PayrollRuns_OrganisationId_Year_Month" ON "PayrollRuns" ("OrganisationId", "Year", "Month");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Payslips_EmployeeId" ON "Payslips" ("EmployeeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Payslips_OrganisationId" ON "Payslips" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_Payslips_PayrollRunId" ON "Payslips" ("PayrollRunId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_ProductionOperations_OrganisationId" ON "ProductionOperations" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_ProductionOperations_ProductionOrderId" ON "ProductionOperations" ("ProductionOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_ProductionOperations_WorkCenterId" ON "ProductionOperations" ("WorkCenterId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SalaryStructures_EmployeeId" ON "SalaryStructures" ("EmployeeId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SalaryStructures_OrganisationId" ON "SalaryStructures" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractMaterials_OrganisationId" ON "SubcontractMaterials" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractMaterials_ProductId" ON "SubcontractMaterials" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractMaterials_SubcontractOrderId" ON "SubcontractMaterials" ("SubcontractOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractMovements_OrganisationId" ON "SubcontractMovements" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_SubcontractMovements_OrganisationId_Number" ON "SubcontractMovements" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractMovements_SubcontractOrderId" ON "SubcontractMovements" ("SubcontractOrderId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractOrders_BillOfMaterialId" ON "SubcontractOrders" ("BillOfMaterialId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractOrders_JobWorkerWarehouseId" ON "SubcontractOrders" ("JobWorkerWarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractOrders_OrganisationId" ON "SubcontractOrders" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_SubcontractOrders_OrganisationId_Number" ON "SubcontractOrders" ("OrganisationId", "Number");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractOrders_ProductId" ON "SubcontractOrders" ("ProductId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractOrders_SupplierId" ON "SubcontractOrders" ("SupplierId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_SubcontractOrders_WarehouseId" ON "SubcontractOrders" ("WarehouseId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_UserLicenceSeats_OrganisationId" ON "UserLicenceSeats" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_UserLicenceSeats_UserId_ProductCode" ON "UserLicenceSeats" ("UserId", "ProductCode");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE INDEX "IX_WorkCenters_OrganisationId" ON "WorkCenters" ("OrganisationId");
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    CREATE UNIQUE INDEX "IX_WorkCenters_OrganisationId_Code" ON "WorkCenters" ("OrganisationId", "Code") WHERE "IsDeleted" = false;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "CustomerPayments" ADD CONSTRAINT "FK_CustomerPayments_Accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES "Accounts" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    ALTER TABLE "SupplierPayments" ADD CONSTRAINT "FK_SupplierPayments_Accounts_AccountId" FOREIGN KEY ("AccountId") REFERENCES "Accounts" ("Id") ON DELETE RESTRICT;
    END IF;
END $EF$;

DO $EF$
BEGIN
    IF NOT EXISTS(SELECT 1 FROM "__EFMigrationsHistory" WHERE "MigrationId" = '20261202111019_ErpExpansion') THEN
    INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
    VALUES ('20261202111019_ErpExpansion', '10.0.15');
    END IF;
END $EF$;
COMMIT;

