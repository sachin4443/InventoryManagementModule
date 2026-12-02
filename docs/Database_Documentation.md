# Overview

The platform uses a single PostgreSQL database with **135 tables**. Tenant-owned tables carry an `OrganisationId` foreign key to `Organisations`, enforced by EF Core global query filters **and** by service-level checks / the `SaveChanges` tenant guard. Primary keys are time-ordered UUID v7 values; quantities and money use `numeric(18,4)`; all timestamps are stored in UTC (`timestamp with time zone`) and displayed in the organisation time zone. Master data uses soft delete (`IsDeleted`); posted stock transactions are immutable (corrections are reversal rows). Optimistic concurrency uses PostgreSQL `xmin` on documents, stock balances and batches.

## Applied migrations

| Migration | EF Core version |
|---|---|
| 20261201065609_InitialCreate | 10.0.15 |
| 20261202111019_ErpExpansion | 10.0.15 |

## Relationship diagram

Key relationships between the main entities (arrows point to the referenced table):

<div><svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 920 720" width="100%" style="font-family:Arial;font-size:11px"><defs><marker id="arr" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="6" markerHeight="6" orient="auto"><path d="M0,0L10,5L0,10z" fill="#64748b"/></marker></defs><line x1="250.0" y1="655.0" x2="110.0" y2="435.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="250.0" y1="655.0" x2="400.0" y2="675.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="250.0" y1="655.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="655.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="435.0" x2="110.0" y2="655.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="435.0" x2="400.0" y2="675.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="435.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="250.0" y1="435.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="630.0" y1="535.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="675.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="675.0" x2="110.0" y2="135.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="575.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="575.0" x2="110.0" y2="535.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="575.0" x2="630.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="235.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="235.0" x2="830.0" y2="135.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="135.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="630.0" y1="135.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="630.0" y1="135.0" x2="830.0" y2="135.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="315.0" x2="250.0" y2="435.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="315.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="315.0" x2="400.0" y2="435.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="250.0" y1="535.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="250.0" y1="535.0" x2="110.0" y2="535.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="250.0" y1="535.0" x2="630.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="335.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="335.0" x2="110.0" y2="235.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="235.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="555.0" x2="630.0" y2="535.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="555.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="555.0" x2="630.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="630.0" y1="435.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="630.0" y1="435.0" x2="400.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="630.0" y1="435.0" x2="630.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="335.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="335.0" x2="400.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="335.0" x2="630.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="435.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="435.0" x2="400.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="830.0" y1="435.0" x2="630.0" y2="315.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="535.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="400.0" y1="435.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="110.0" y1="135.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><line x1="630.0" y1="315.0" x2="400.0" y2="35.0" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/><rect x="330" y="20" width="140" height="30" rx="6" fill="#0f766e"/><text x="400.0" y="39" fill="#fff" text-anchor="middle">Organisations</text><rect x="40" y="120" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="110.0" y="139" fill="#fff" text-anchor="middle">Users</text><rect x="40" y="220" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="110.0" y="239" fill="#fff" text-anchor="middle">Roles</text><rect x="40" y="320" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="110.0" y="339" fill="#fff" text-anchor="middle">RolePermissions</text><rect x="560" y="120" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="630.0" y="139" fill="#fff" text-anchor="middle">OrganisationSubscriptions</text><rect x="760" y="120" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="830.0" y="139" fill="#fff" text-anchor="middle">SubscriptionPlans</text><rect x="760" y="220" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="830.0" y="239" fill="#fff" text-anchor="middle">LicenceKeys</text><rect x="330" y="120" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="400.0" y="139" fill="#fff" text-anchor="middle">OrganisationModules</text><rect x="330" y="300" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="400.0" y="319" fill="#fff" text-anchor="middle">Products</text><rect x="180" y="420" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="250.0" y="439" fill="#fff" text-anchor="middle">Categories</text><rect x="330" y="420" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="400.0" y="439" fill="#fff" text-anchor="middle">Units</text><rect x="560" y="300" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="630.0" y="319" fill="#fff" text-anchor="middle">Warehouses</text><rect x="560" y="420" width="140" height="30" rx="6" fill="#134e4a"/><text x="630.0" y="439" fill="#fff" text-anchor="middle">StockBalances</text><rect x="760" y="420" width="140" height="30" rx="6" fill="#134e4a"/><text x="830.0" y="439" fill="#fff" text-anchor="middle">StockTransactions</text><rect x="760" y="320" width="140" height="30" rx="6" fill="#134e4a"/><text x="830.0" y="339" fill="#fff" text-anchor="middle">StockBatches</text><rect x="40" y="520" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="110.0" y="539" fill="#fff" text-anchor="middle">Suppliers</text><rect x="180" y="520" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="250.0" y="539" fill="#fff" text-anchor="middle">PurchaseOrders</text><rect x="330" y="560" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="400.0" y="579" fill="#fff" text-anchor="middle">GoodsReceipts</text><rect x="560" y="520" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="630.0" y="539" fill="#fff" text-anchor="middle">Customers</text><rect x="760" y="540" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="830.0" y="559" fill="#fff" text-anchor="middle">SalesInvoices</text><rect x="40" y="420" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="110.0" y="439" fill="#fff" text-anchor="middle">Assets</text><rect x="40" y="640" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="110.0" y="659" fill="#fff" text-anchor="middle">AssetCategories</text><rect x="180" y="640" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="250.0" y="659" fill="#fff" text-anchor="middle">AssetAssignments</text><rect x="330" y="660" width="140" height="30" rx="6" fill="#1e3a8a"/><text x="400.0" y="679" fill="#fff" text-anchor="middle">EmployeeProfiles</text><text x="10" y="710" fill="#64748b">Every tenant table (all except platform tables) also references Organisations via OrganisationId – omitted for clarity.</text></svg></div>

# SaaS platform

## SystemSettings

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Key | text | no |
| Value | text | yes |
| IsEncrypted | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_SystemSettings_Key` (unique)

## BusinessTypes

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| Description | text | yes |
| IsSystem | boolean | no |
| IsActive | boolean | no |
| SortOrder | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_BusinessTypes_Code` (unique)

## InventoryLevels

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| Description | text | yes |
| Rank | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_InventoryLevels_Code` (unique)

## ModuleDefinitions

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| Group | text | no |
| ParentCode | text | yes |
| Route | text | yes |
| Icon | text | yes |
| SortOrder | integer | no |
| Description | text | yes |
| SupportedActions | integer | no |
| IsCore | boolean | no |
| IsMenu | boolean | no |
| IsActive | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_ModuleDefinitions_Code` (unique)

## ModuleTemplates

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Description | text | yes |
| BusinessTypeId | uuid | no |
| InventoryLevelId | uuid | no |
| IsDefault | boolean | no |
| IsActive | boolean | no |
| DefaultRolesJson | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Foreign keys:** `BusinessTypeId` → `BusinessTypes` (cascade); `InventoryLevelId` → `InventoryLevels` (cascade)

**Indexes:** `IX_ModuleTemplates_BusinessTypeId_InventoryLevelId`; `IX_ModuleTemplates_InventoryLevelId`

## ModuleTemplateItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ModuleTemplateId | uuid | no |
| ModuleCode | text | no |
| CustomLabel | text | yes |
| ParentCode | text | yes |
| SortOrder | integer | no |
| AllowedActions | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Foreign keys:** `ModuleTemplateId` → `ModuleTemplates` (cascade)

**Indexes:** `IX_ModuleTemplateItems_ModuleTemplateId`

## Organisations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| BusinessTypeId | uuid | no |
| InventoryLevelId | uuid | no |
| ModuleTemplateId | uuid | yes |
| CustomBusinessCategory | text | yes |
| Gstin | text | yes |
| Pan | text | yes |
| Cin | text | yes |
| Email | text | yes |
| Mobile | text | yes |
| ContactPerson | text | yes |
| Website | text | yes |
| Address | text | yes |
| Country | text | yes |
| State | text | yes |
| City | text | yes |
| PinCode | text | yes |
| Currency | text | no |
| TimeZone | text | no |
| FinancialYearStartMonth | integer | no |
| Status | integer | no |
| SuspensionReason | text | yes |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |
| LogoUrl | text | yes |
| FaviconUrl | text | yes |
| PrimaryColor | text | no |
| SecondaryColor | text | no |
| SidebarColor | text | yes |
| HeaderColor | text | yes |
| ButtonColor | text | yes |
| DefaultTheme | text | no |
| LoginBannerText | text | yes |
| AllowCustomBranding | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Foreign keys:** `BusinessTypeId` → `BusinessTypes` (cascade); `InventoryLevelId` → `InventoryLevels` (cascade)

**Indexes:** `IX_Organisations_BusinessTypeId`; `IX_Organisations_Code` (unique); `IX_Organisations_InventoryLevelId`

## OrganisationSettings

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DateFormat | text | no |
| NumberFormat | text | no |
| AllowNegativeStock | boolean | no |
| ValuationMethod | integer | no |
| ReadOnlyOnExpiry | boolean | no |
| AutoPostGrn | boolean | no |
| DocumentPrefixesJson | text | no |
| LowStockAlertHour | integer | no |
| ExpiryAlertDays | integer | no |
| SmtpHost | text | yes |
| SmtpPort | integer | yes |
| SmtpUsername | text | yes |
| SmtpPasswordEncrypted | text | yes |
| FromEmail | text | yes |
| FromName | text | yes |
| SmtpUseSsl | boolean | no |
| SmsProvider | text | yes |
| SmsApiUrl | text | yes |
| SmsApiKeyEncrypted | text | yes |
| SmsSenderId | text | yes |
| WhatsAppEnabled | boolean | no |
| SupportEmail | text | yes |
| SupportPhone | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_OrganisationSettings_OrganisationId` (unique)

## OrganisationModules

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ModuleCode | text | no |
| IsEnabled | boolean | no |
| CustomLabel | text | yes |
| ParentCode | text | yes |
| SortOrder | integer | no |
| AllowedActions | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_OrganisationModules_OrganisationId`; `IX_OrganisationModules_OrganisationId_ModuleCode` (unique)

## OrganisationConfigurationSnapshots

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Reason | text | no |
| SnapshotJson | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_OrganisationConfigurationSnapshots_OrganisationId`

## SubscriptionPlans

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| Description | text | yes |
| Price | numeric(18,4) | no |
| Currency | text | no |
| BillingType | integer | no |
| DurationDays | integer | yes |
| MaxUsers | integer | no |
| MaxBranches | integer | no |
| MaxWarehouses | integer | no |
| MaxProducts | integer | no |
| StorageLimitMb | integer | no |
| EnabledModulesJson | text | no |
| EnabledFeaturesJson | text | no |
| SupportLevel | text | no |
| TrialDays | integer | no |
| GraceDays | integer | no |
| AutoRenew | boolean | no |
| RenewalRules | text | yes |
| IsFree | boolean | no |
| IsLifetime | boolean | no |
| IsSystem | boolean | no |
| IsActive | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| ProductSeatsJson | text | no |

**Indexes:** `IX_SubscriptionPlans_Code` (unique)

## OrganisationSubscriptions

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| PlanId | uuid | no |
| StartDate | timestamp with time zone | no |
| EndDate | timestamp with time zone | yes |
| GraceDays | integer | no |
| Status | integer | no |
| IsCurrent | boolean | no |
| LicenceKeyId | uuid | yes |
| MaxUsers | integer | no |
| MaxBranches | integer | no |
| MaxWarehouses | integer | no |
| MaxProducts | integer | no |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| ProductSeatsJson | text | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `PlanId` → `SubscriptionPlans` (cascade)

**Indexes:** `IX_OrganisationSubscriptions_OrganisationId`; `IX_OrganisationSubscriptions_PlanId`

## LicenceKeys

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| LicenceNumber | text | no |
| OrganisationId | uuid | no |
| PlanId | uuid | no |
| StartDate | timestamp with time zone | no |
| ExpiryDate | timestamp with time zone | yes |
| AllowedUsers | integer | no |
| AllowedBranches | integer | no |
| AllowedWarehouses | integer | no |
| AllowedModulesJson | text | no |
| Status | integer | no |
| Token | text | no |
| TokenHash | text | no |
| GeneratedByName | text | yes |
| ActivatedAt | timestamp with time zone | yes |
| ActivatedBy | uuid | yes |
| RevokedAt | timestamp with time zone | yes |
| RevocationReason | text | yes |
| ReissuedFromId | uuid | yes |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| ProductSeatsJson | text | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `PlanId` → `SubscriptionPlans` (cascade)

**Indexes:** `IX_LicenceKeys_LicenceNumber` (unique); `IX_LicenceKeys_OrganisationId`; `IX_LicenceKeys_PlanId`; `IX_LicenceKeys_TokenHash` (unique)

## LicenceActivations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| LicenceKeyId | uuid | yes |
| OrganisationId | uuid | no |
| Success | boolean | no |
| Message | text | no |
| IpAddress | text | yes |
| Mode | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

## Payments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| OrganisationId | uuid | no |
| PlanId | uuid | yes |
| LicenceKeyId | uuid | yes |
| Amount | numeric(18,4) | no |
| Currency | text | no |
| PaymentDate | timestamp with time zone | no |
| Method | text | no |
| Reference | text | yes |
| Status | integer | no |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Payments_OrganisationId`

## AuditLogs

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| OrganisationId | uuid | yes |
| UserId | uuid | yes |
| UserName | text | yes |
| Action | text | no |
| EntityType | text | no |
| EntityId | text | yes |
| Changes | text | yes |
| IpAddress | text | yes |
| IsPrivilegedAccess | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_AuditLogs_OrganisationId_CreatedAt`

## BackupRecords

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| OrganisationId | uuid | yes |
| Type | integer | no |
| FileName | text | no |
| StoragePath | text | no |
| SizeBytes | bigint | no |
| Checksum | text | yes |
| Status | integer | no |
| Error | text | yes |
| VerifiedAt | timestamp with time zone | yes |
| VerificationPassed | boolean | yes |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

# Identity & organisation

## Users

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| OrganisationId | uuid | yes |
| UserType | integer | no |
| Username | text | no |
| NormalizedUsername | text | no |
| Email | text | no |
| NormalizedEmail | text | no |
| PasswordHash | text | no |
| FullName | text | no |
| Mobile | text | yes |
| IsActive | boolean | no |
| IsOrganisationOwner | boolean | no |
| EmailConfirmed | boolean | no |
| AccessFailedCount | integer | no |
| LockoutEnd | timestamp with time zone | yes |
| LastLoginAt | timestamp with time zone | yes |
| MustChangePassword | boolean | no |
| SecurityStamp | text | no |
| ProfileImageUrl | text | yes |
| BranchId | uuid | yes |
| DepartmentId | uuid | yes |
| IsDeleted | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Users_NormalizedEmail` (unique); `IX_Users_NormalizedUsername` (unique); `IX_Users_OrganisationId`

## Roles

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| Description | text | yes |
| IsSystem | boolean | no |
| HierarchyLevel | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Roles_OrganisationId`; `IX_Roles_OrganisationId_Code` (unique)

## UserRoles

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | no |
| RoleId | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `RoleId` → `Roles` (cascade); `UserId` → `Users` (cascade)

**Indexes:** `IX_UserRoles_OrganisationId`; `IX_UserRoles_RoleId`; `IX_UserRoles_UserId_RoleId` (unique)

## RolePermissions

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| RoleId | uuid | no |
| ModuleCode | text | no |
| Actions | integer | no |
| DataScope | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `RoleId` → `Roles` (cascade)

**Indexes:** `IX_RolePermissions_OrganisationId`; `IX_RolePermissions_RoleId_ModuleCode` (unique)

## UserPermissions

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | no |
| ModuleCode | text | no |
| Allow | integer | no |
| Deny | integer | no |
| DataScope | integer | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `UserId` → `Users` (cascade)

**Indexes:** `IX_UserPermissions_OrganisationId`; `IX_UserPermissions_UserId_ModuleCode` (unique)

## UserWarehouses

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | no |
| WarehouseId | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `UserId` → `Users` (cascade); `WarehouseId` → `Warehouses` (cascade)

**Indexes:** `IX_UserWarehouses_OrganisationId`; `IX_UserWarehouses_UserId_WarehouseId` (unique); `IX_UserWarehouses_WarehouseId`

## Branches

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| Address | text | yes |
| City | text | yes |
| State | text | yes |
| Phone | text | yes |
| Email | text | yes |
| Gstin | text | yes |
| IsHeadOffice | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Branches_OrganisationId`; `IX_Branches_OrganisationId_Code` (unique)

## Departments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| ParentId | uuid | yes |
| BranchId | uuid | yes |
| ManagerEmployeeId | uuid | yes |
| Description | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `BranchId` → `Branches` (set null); `OrganisationId` → `Organisations` (restrict); `ParentId` → `Departments` (restrict)

**Indexes:** `IX_Departments_BranchId`; `IX_Departments_OrganisationId`; `IX_Departments_OrganisationId_Code` (unique); `IX_Departments_ParentId`

## Designations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| Description | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Designations_OrganisationId`; `IX_Designations_OrganisationId_Code` (unique)

## EmployeeProfiles

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | yes |
| EmployeeCode | text | no |
| FullName | text | no |
| Email | text | yes |
| Mobile | text | yes |
| DepartmentId | uuid | yes |
| DesignationId | uuid | yes |
| BranchId | uuid | yes |
| ReportingManagerId | uuid | yes |
| JoiningDate | timestamp with time zone | yes |
| PhotoUrl | text | yes |
| Address | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `BranchId` → `Branches` (set null); `DepartmentId` → `Departments` (set null); `DesignationId` → `Designations` (set null); `OrganisationId` → `Organisations` (restrict); `ReportingManagerId` → `EmployeeProfiles` (set null); `UserId` → `Users` (set null)

**Indexes:** `IX_EmployeeProfiles_BranchId`; `IX_EmployeeProfiles_DepartmentId`; `IX_EmployeeProfiles_DesignationId`; `IX_EmployeeProfiles_OrganisationId`; `IX_EmployeeProfiles_OrganisationId_EmployeeCode` (unique); `IX_EmployeeProfiles_ReportingManagerId`; `IX_EmployeeProfiles_UserId`

## RefreshTokens

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | no |
| SessionId | uuid | no |
| TokenHash | text | no |
| ExpiresAt | timestamp with time zone | no |
| RevokedAt | timestamp with time zone | yes |
| ReplacedByHash | text | yes |
| CreatedByIp | text | yes |
| UserAgent | text | yes |
| LastUsedAt | timestamp with time zone | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Foreign keys:** `UserId` → `Users` (cascade)

**Indexes:** `IX_RefreshTokens_SessionId`; `IX_RefreshTokens_TokenHash` (unique); `IX_RefreshTokens_UserId`

## LoginHistories

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | yes |
| OrganisationId | uuid | yes |
| Username | text | no |
| Success | boolean | no |
| FailureReason | text | yes |
| IpAddress | text | yes |
| UserAgent | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_LoginHistories_OrganisationId_CreatedAt`

## UserTokens

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | no |
| Purpose | text | no |
| TokenHash | text | no |
| ExpiresAt | timestamp with time zone | no |
| UsedAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_UserTokens_TokenHash` (unique)

## UserPreferences

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | no |
| Theme | text | no |
| ThemeColor | text | yes |
| SidebarCollapsed | boolean | no |
| DashboardWidgetsJson | text | no |
| TableDensity | text | no |
| Language | text | no |
| DateFormat | text | yes |
| NotificationPrefsJson | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Foreign keys:** `UserId` → `Users` (cascade)

**Indexes:** `IX_UserPreferences_UserId` (unique)

# Inventory & stock ledger

## Categories

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| ParentId | uuid | yes |
| ImageUrl | text | yes |
| Description | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ParentId` → `Categories` (restrict)

**Indexes:** `IX_Categories_OrganisationId`; `IX_Categories_OrganisationId_Code` (unique); `IX_Categories_ParentId`

## Brands

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| Manufacturer | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Brands_OrganisationId`; `IX_Brands_OrganisationId_Code` (unique)

## Units

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| DecimalPlaces | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Units_OrganisationId`; `IX_Units_OrganisationId_Code` (unique)

## UnitConversions

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| FromUnitId | uuid | no |
| ToUnitId | uuid | no |
| Factor | numeric(18,4) | no |
| ProductId | uuid | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `FromUnitId` → `Units` (restrict); `OrganisationId` → `Organisations` (restrict); `ToUnitId` → `Units` (restrict)

**Indexes:** `IX_UnitConversions_FromUnitId`; `IX_UnitConversions_OrganisationId`; `IX_UnitConversions_ToUnitId`

## Products

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Sku | text | no |
| Barcode | text | yes |
| Name | text | no |
| Description | text | yes |
| ProductType | integer | no |
| CategoryId | uuid | yes |
| SubCategoryId | uuid | yes |
| BrandId | uuid | yes |
| Manufacturer | text | yes |
| UnitId | uuid | no |
| HsnCode | text | yes |
| GstRate | numeric(18,4) | no |
| PurchasePrice | numeric(18,4) | no |
| SellingPrice | numeric(18,4) | no |
| WholesalePrice | numeric(18,4) | no |
| Mrp | numeric(18,4) | no |
| MinimumStock | numeric(18,4) | no |
| MaximumStock | numeric(18,4) | no |
| ReorderLevel | numeric(18,4) | no |
| ReorderQuantity | numeric(18,4) | no |
| ImageUrl | text | yes |
| TrackBatch | boolean | no |
| TrackSerial | boolean | no |
| TrackExpiry | boolean | no |
| WarrantyMonths | integer | no |
| ShelfLifeDays | integer | no |
| ParentProductId | uuid | yes |
| VariantAttributesJson | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |
| CessRate | numeric(18,4) | no |

**Foreign keys:** `BrandId` → `Brands` (restrict); `CategoryId` → `Categories` (restrict); `OrganisationId` → `Organisations` (restrict); `ParentProductId` → `Products` (restrict); `SubCategoryId` → `Categories` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_Products_BrandId`; `IX_Products_CategoryId`; `IX_Products_OrganisationId`; `IX_Products_OrganisationId_Barcode`; `IX_Products_OrganisationId_Code` (unique); `IX_Products_OrganisationId_Sku` (unique); `IX_Products_ParentProductId`; `IX_Products_SubCategoryId`; `IX_Products_UnitId`

## ProductImages

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductId | uuid | no |
| Url | text | no |
| IsPrimary | boolean | no |
| SortOrder | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (cascade)

**Indexes:** `IX_ProductImages_OrganisationId`; `IX_ProductImages_ProductId`

## ProductBarcodes

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductId | uuid | no |
| Barcode | text | no |
| Symbology | text | no |
| PackQuantity | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (cascade)

**Indexes:** `IX_ProductBarcodes_OrganisationId`; `IX_ProductBarcodes_OrganisationId_Barcode` (unique); `IX_ProductBarcodes_ProductId`

## ProductComponents

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductId | uuid | no |
| ComponentProductId | uuid | no |
| Quantity | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `ComponentProductId` → `Products` (restrict); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (cascade)

**Indexes:** `IX_ProductComponents_ComponentProductId`; `IX_ProductComponents_OrganisationId`; `IX_ProductComponents_ProductId`

## Warehouses

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| BranchId | uuid | yes |
| WarehouseType | text | no |
| Address | text | yes |
| City | text | yes |
| ManagerEmployeeId | uuid | yes |
| IsDefault | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `BranchId` → `Branches` (set null); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Warehouses_BranchId`; `IX_Warehouses_OrganisationId`; `IX_Warehouses_OrganisationId_Code` (unique)

## WarehouseLocations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| WarehouseId | uuid | no |
| ParentId | uuid | yes |
| LocationType | integer | no |
| Code | text | no |
| Name | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (cascade)

**Indexes:** `IX_WarehouseLocations_OrganisationId`; `IX_WarehouseLocations_WarehouseId_Code`

## StockBalances

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductId | uuid | no |
| WarehouseId | uuid | no |
| Quantity | numeric(18,4) | no |
| ReservedQuantity | numeric(18,4) | no |
| AverageCost | numeric(18,4) | no |
| TotalValue | numeric(18,4) | no |
| LastMovementAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockBalances_OrganisationId`; `IX_StockBalances_OrganisationId_ProductId_WarehouseId` (unique); `IX_StockBalances_ProductId`; `IX_StockBalances_WarehouseId`

## StockTransactions

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| TransactionDate | timestamp with time zone | no |
| TransactionType | integer | no |
| ProductId | uuid | no |
| WarehouseId | uuid | no |
| LocationId | uuid | yes |
| CounterWarehouseId | uuid | yes |
| Quantity | numeric(18,4) | no |
| UnitCost | numeric(18,4) | no |
| TotalCost | numeric(18,4) | no |
| BalanceAfter | numeric(18,4) | no |
| ValueAfter | numeric(18,4) | no |
| BatchId | uuid | yes |
| BatchNo | text | yes |
| SerialNumbers | text | yes |
| ReferenceType | text | no |
| ReferenceId | uuid | yes |
| ReferenceNumber | text | yes |
| ReferenceLineId | uuid | yes |
| PostingKey | text | no |
| Reason | text | yes |
| ReversalOfId | uuid | yes |
| IsReversed | boolean | no |
| BranchId | uuid | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockTransactions_OrganisationId`; `IX_StockTransactions_OrganisationId_PostingKey` (unique); `IX_StockTransactions_OrganisationId_ProductId_WarehouseId_Tran~`; `IX_StockTransactions_ProductId`; `IX_StockTransactions_ReferenceType_ReferenceId`; `IX_StockTransactions_WarehouseId`

## StockBatches

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductId | uuid | no |
| WarehouseId | uuid | no |
| BatchNo | text | no |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| UnitCost | numeric(18,4) | no |
| QuantityReceived | numeric(18,4) | no |
| QuantityAvailable | numeric(18,4) | no |
| ReceivedAt | timestamp with time zone | no |
| SourceTransactionId | uuid | yes |
| IsRecalled | boolean | no |
| RecallReason | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockBatches_OrganisationId`; `IX_StockBatches_OrganisationId_ProductId_WarehouseId_BatchNo`; `IX_StockBatches_ProductId`; `IX_StockBatches_WarehouseId`

## ProductSerialNumbers

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductId | uuid | no |
| WarehouseId | uuid | yes |
| SerialNo | text | no |
| Imei | text | yes |
| Status | integer | no |
| BatchNo | text | yes |
| WarrantyExpiry | timestamp with time zone | yes |
| InwardTransactionId | uuid | yes |
| OutwardTransactionId | uuid | yes |
| CustomerId | uuid | yes |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict)

**Indexes:** `IX_ProductSerialNumbers_OrganisationId`; `IX_ProductSerialNumbers_OrganisationId_ProductId_SerialNo` (unique); `IX_ProductSerialNumbers_ProductId`

## StockReservations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductId | uuid | no |
| WarehouseId | uuid | no |
| Quantity | numeric(18,4) | no |
| Status | integer | no |
| ReferenceType | text | no |
| ReferenceId | uuid | yes |
| ReferenceNumber | text | yes |
| ExpiresAt | timestamp with time zone | yes |
| Notes | text | yes |
| ReleasedAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockReservations_OrganisationId`; `IX_StockReservations_ProductId`; `IX_StockReservations_WarehouseId`

## StockEntries

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| EntryType | integer | no |
| SupplierId | uuid | yes |
| EmployeeId | uuid | yes |
| IssuedTo | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockEntries_BranchId`; `IX_StockEntries_OrganisationId`; `IX_StockEntries_OrganisationId_Number` (unique); `IX_StockEntries_OrganisationId_Status_DocumentDate`; `IX_StockEntries_SupplierId`; `IX_StockEntries_WarehouseId`

## StockEntryItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `StockEntries` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_StockEntryItems_DocumentId`; `IX_StockEntryItems_OrganisationId`; `IX_StockEntryItems_ProductId`; `IX_StockEntryItems_UnitId`

## StockAdjustments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| AdjustmentType | integer | no |
| Reason | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockAdjustments_BranchId`; `IX_StockAdjustments_OrganisationId`; `IX_StockAdjustments_OrganisationId_Number` (unique); `IX_StockAdjustments_OrganisationId_Status_DocumentDate`; `IX_StockAdjustments_WarehouseId`

## StockAdjustmentItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `StockAdjustments` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_StockAdjustmentItems_DocumentId`; `IX_StockAdjustmentItems_OrganisationId`; `IX_StockAdjustmentItems_ProductId`; `IX_StockAdjustmentItems_UnitId`

## StockTransfers

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ToWarehouseId | uuid | yes |
| DispatchedAt | timestamp with time zone | yes |
| ReceivedAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `ToWarehouseId` → `Warehouses` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockTransfers_BranchId`; `IX_StockTransfers_OrganisationId`; `IX_StockTransfers_OrganisationId_Number` (unique); `IX_StockTransfers_OrganisationId_Status_DocumentDate`; `IX_StockTransfers_ToWarehouseId`; `IX_StockTransfers_WarehouseId`

## StockTransferItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `StockTransfers` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_StockTransferItems_DocumentId`; `IX_StockTransferItems_OrganisationId`; `IX_StockTransferItems_ProductId`; `IX_StockTransferItems_UnitId`

## StockAudits

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| IsCycleCount | boolean | no |
| CategoryId | uuid | yes |
| VarianceValue | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_StockAudits_BranchId`; `IX_StockAudits_OrganisationId`; `IX_StockAudits_OrganisationId_Number` (unique); `IX_StockAudits_OrganisationId_Status_DocumentDate`; `IX_StockAudits_WarehouseId`

## StockAuditItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `StockAudits` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_StockAuditItems_DocumentId`; `IX_StockAuditItems_OrganisationId`; `IX_StockAuditItems_ProductId`; `IX_StockAuditItems_UnitId`

## DocumentSequences

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DocumentType | text | no |
| Prefix | text | no |
| FinancialYear | integer | no |
| LastNumber | bigint | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_DocumentSequences_OrganisationId`; `IX_DocumentSequences_OrganisationId_DocumentType_FinancialYear` (unique)

## Budgets

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| DepartmentId | uuid | yes |
| CategoryId | uuid | yes |
| PeriodStart | timestamp with time zone | no |
| PeriodEnd | timestamp with time zone | no |
| Amount | numeric(18,4) | no |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Budgets_OrganisationId`

# Purchase

## Suppliers

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| ContactPerson | text | yes |
| Email | text | yes |
| Phone | text | yes |
| Mobile | text | yes |
| Gstin | text | yes |
| Pan | text | yes |
| Address | text | yes |
| City | text | yes |
| State | text | yes |
| PinCode | text | yes |
| Country | text | yes |
| BankName | text | yes |
| BankAccountNo | text | yes |
| Ifsc | text | yes |
| PaymentTermsDays | integer | no |
| OpeningBalance | numeric(18,4) | no |
| Rating | numeric(18,4) | no |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Suppliers_OrganisationId`; `IX_Suppliers_OrganisationId_Code` (unique)

## PurchaseRequisitions

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| RequiredBy | timestamp with time zone | yes |
| Purpose | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| SupplierId | uuid | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_PurchaseRequisitions_BranchId`; `IX_PurchaseRequisitions_OrganisationId`; `IX_PurchaseRequisitions_OrganisationId_Number` (unique); `IX_PurchaseRequisitions_OrganisationId_Status_DocumentDate`; `IX_PurchaseRequisitions_SupplierId`; `IX_PurchaseRequisitions_WarehouseId`

## PurchaseRequisitionItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `PurchaseRequisitions` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_PurchaseRequisitionItems_DocumentId`; `IX_PurchaseRequisitionItems_OrganisationId`; `IX_PurchaseRequisitionItems_ProductId`; `IX_PurchaseRequisitionItems_UnitId`

## PurchaseQuotations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ValidUntil | timestamp with time zone | yes |
| DeliveryDays | integer | no |
| IsSelected | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| SupplierId | uuid | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_PurchaseQuotations_BranchId`; `IX_PurchaseQuotations_OrganisationId`; `IX_PurchaseQuotations_OrganisationId_Number` (unique); `IX_PurchaseQuotations_OrganisationId_Status_DocumentDate`; `IX_PurchaseQuotations_SupplierId`; `IX_PurchaseQuotations_WarehouseId`

## PurchaseQuotationItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `PurchaseQuotations` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_PurchaseQuotationItems_DocumentId`; `IX_PurchaseQuotationItems_OrganisationId`; `IX_PurchaseQuotationItems_ProductId`; `IX_PurchaseQuotationItems_UnitId`

## PurchaseOrders

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ExpectedDate | timestamp with time zone | yes |
| PaymentTerms | text | yes |
| ShippingAddress | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| SupplierId | uuid | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_PurchaseOrders_BranchId`; `IX_PurchaseOrders_OrganisationId`; `IX_PurchaseOrders_OrganisationId_Number` (unique); `IX_PurchaseOrders_OrganisationId_Status_DocumentDate`; `IX_PurchaseOrders_SupplierId`; `IX_PurchaseOrders_WarehouseId`

## PurchaseOrderItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `PurchaseOrders` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_PurchaseOrderItems_DocumentId`; `IX_PurchaseOrderItems_OrganisationId`; `IX_PurchaseOrderItems_ProductId`; `IX_PurchaseOrderItems_UnitId`

## GoodsReceipts

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| SupplierInvoiceNo | text | yes |
| VehicleNo | text | yes |
| InvoicedQuantity | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| SupplierId | uuid | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_GoodsReceipts_BranchId`; `IX_GoodsReceipts_OrganisationId`; `IX_GoodsReceipts_OrganisationId_Number` (unique); `IX_GoodsReceipts_OrganisationId_Status_DocumentDate`; `IX_GoodsReceipts_SupplierId`; `IX_GoodsReceipts_WarehouseId`

## GoodsReceiptItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| RejectedQuantity | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `GoodsReceipts` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_GoodsReceiptItems_DocumentId`; `IX_GoodsReceiptItems_OrganisationId`; `IX_GoodsReceiptItems_ProductId`; `IX_GoodsReceiptItems_UnitId`

## PurchaseInvoices

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| SupplierInvoiceNo | text | yes |
| DueDate | timestamp with time zone | yes |
| PaidAmount | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| SupplierId | uuid | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_PurchaseInvoices_BranchId`; `IX_PurchaseInvoices_OrganisationId`; `IX_PurchaseInvoices_OrganisationId_Number` (unique); `IX_PurchaseInvoices_OrganisationId_Status_DocumentDate`; `IX_PurchaseInvoices_SupplierId`; `IX_PurchaseInvoices_WarehouseId`

## PurchaseInvoiceItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `PurchaseInvoices` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_PurchaseInvoiceItems_DocumentId`; `IX_PurchaseInvoiceItems_OrganisationId`; `IX_PurchaseInvoiceItems_ProductId`; `IX_PurchaseInvoiceItems_UnitId`

## PurchaseReturns

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ReturnReason | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| SupplierId | uuid | yes |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `OrganisationId` → `Organisations` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_PurchaseReturns_BranchId`; `IX_PurchaseReturns_OrganisationId`; `IX_PurchaseReturns_OrganisationId_Number` (unique); `IX_PurchaseReturns_OrganisationId_Status_DocumentDate`; `IX_PurchaseReturns_SupplierId`; `IX_PurchaseReturns_WarehouseId`

## PurchaseReturnItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `PurchaseReturns` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_PurchaseReturnItems_DocumentId`; `IX_PurchaseReturnItems_OrganisationId`; `IX_PurchaseReturnItems_ProductId`; `IX_PurchaseReturnItems_UnitId`

## SupplierPayments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| SupplierId | uuid | no |
| PurchaseInvoiceId | uuid | yes |
| PaymentDate | timestamp with time zone | no |
| Amount | numeric(18,4) | no |
| Mode | text | no |
| Reference | text | yes |
| Notes | text | yes |
| IsCancelled | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| AccountId | uuid | yes |

**Foreign keys:** `AccountId` → `Accounts` (restrict); `OrganisationId` → `Organisations` (restrict); `PurchaseInvoiceId` → `PurchaseInvoices` (restrict); `SupplierId` → `Suppliers` (restrict)

**Indexes:** `IX_SupplierPayments_AccountId`; `IX_SupplierPayments_OrganisationId`; `IX_SupplierPayments_OrganisationId_Number` (unique); `IX_SupplierPayments_PurchaseInvoiceId`; `IX_SupplierPayments_SupplierId`

# Sales

## Customers

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| CustomerType | text | no |
| ContactPerson | text | yes |
| Email | text | yes |
| Phone | text | yes |
| Mobile | text | yes |
| Gstin | text | yes |
| Pan | text | yes |
| BillingAddress | text | yes |
| ShippingAddress | text | yes |
| City | text | yes |
| State | text | yes |
| PinCode | text | yes |
| CreditLimit | numeric(18,4) | no |
| CreditDays | integer | no |
| OpeningBalance | numeric(18,4) | no |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Customers_OrganisationId`; `IX_Customers_OrganisationId_Code` (unique)

## SalesQuotations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ValidUntil | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CustomerId | uuid | yes |
| Channel | integer | no |
| PriceList | text | no |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `CustomerId` → `Customers` (restrict); `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_SalesQuotations_BranchId`; `IX_SalesQuotations_CustomerId`; `IX_SalesQuotations_OrganisationId`; `IX_SalesQuotations_OrganisationId_Number` (unique); `IX_SalesQuotations_OrganisationId_Status_DocumentDate`; `IX_SalesQuotations_WarehouseId`

## SalesQuotationItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `SalesQuotations` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_SalesQuotationItems_DocumentId`; `IX_SalesQuotationItems_OrganisationId`; `IX_SalesQuotationItems_ProductId`; `IX_SalesQuotationItems_UnitId`

## SalesOrders

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DeliveryDate | timestamp with time zone | yes |
| ShippingAddress | text | yes |
| ExternalOrderNo | text | yes |
| FulfilmentStatus | integer | no |
| Carrier | text | yes |
| TrackingNumber | text | yes |
| ShippedAt | timestamp with time zone | yes |
| DeliveredAt | timestamp with time zone | yes |
| PackageCount | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CustomerId | uuid | yes |
| Channel | integer | no |
| PriceList | text | no |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `CustomerId` → `Customers` (restrict); `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_SalesOrders_BranchId`; `IX_SalesOrders_CustomerId`; `IX_SalesOrders_OrganisationId`; `IX_SalesOrders_OrganisationId_Number` (unique); `IX_SalesOrders_OrganisationId_Status_DocumentDate`; `IX_SalesOrders_WarehouseId`

## SalesOrderItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `SalesOrders` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_SalesOrderItems_DocumentId`; `IX_SalesOrderItems_OrganisationId`; `IX_SalesOrderItems_ProductId`; `IX_SalesOrderItems_UnitId`

## SalesInvoices

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DueDate | timestamp with time zone | yes |
| PaidAmount | numeric(18,4) | no |
| BillingAddress | text | yes |
| ShippingAddress | text | yes |
| PlaceOfSupply | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CustomerId | uuid | yes |
| Channel | integer | no |
| PriceList | text | no |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `CustomerId` → `Customers` (restrict); `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_SalesInvoices_BranchId`; `IX_SalesInvoices_CustomerId`; `IX_SalesInvoices_OrganisationId`; `IX_SalesInvoices_OrganisationId_Number` (unique); `IX_SalesInvoices_OrganisationId_Status_DocumentDate`; `IX_SalesInvoices_WarehouseId`

## SalesInvoiceItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `SalesInvoices` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_SalesInvoiceItems_DocumentId`; `IX_SalesInvoiceItems_OrganisationId`; `IX_SalesInvoiceItems_ProductId`; `IX_SalesInvoiceItems_UnitId`

## DeliveryChallans

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| VehicleNo | text | yes |
| Transporter | text | yes |
| ShippingAddress | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CustomerId | uuid | yes |
| Channel | integer | no |
| PriceList | text | no |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `CustomerId` → `Customers` (restrict); `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_DeliveryChallans_BranchId`; `IX_DeliveryChallans_CustomerId`; `IX_DeliveryChallans_OrganisationId`; `IX_DeliveryChallans_OrganisationId_Number` (unique); `IX_DeliveryChallans_OrganisationId_Status_DocumentDate`; `IX_DeliveryChallans_WarehouseId`

## DeliveryChallanItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `DeliveryChallans` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_DeliveryChallanItems_DocumentId`; `IX_DeliveryChallanItems_OrganisationId`; `IX_DeliveryChallanItems_ProductId`; `IX_DeliveryChallanItems_UnitId`

## SalesReturns

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ReturnReason | text | yes |
| CreditNoteNumber | text | yes |
| RefundedAmount | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| Number | text | no |
| DocumentDate | timestamp with time zone | no |
| Status | integer | no |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| SourceDocumentId | uuid | yes |
| SourceDocumentType | text | yes |
| SourceDocumentNumber | text | yes |
| Reference | text | yes |
| Remarks | text | yes |
| SubTotal | numeric(18,4) | no |
| DiscountTotal | numeric(18,4) | no |
| TaxTotal | numeric(18,4) | no |
| OtherCharges | numeric(18,4) | no |
| GrandTotal | numeric(18,4) | no |
| PostedAt | timestamp with time zone | yes |
| PostedBy | uuid | yes |
| CancelledAt | timestamp with time zone | yes |
| CancellationReason | text | yes |
| CustomerId | uuid | yes |
| Channel | integer | no |
| PriceList | text | no |
| CessTotal | numeric(18,4) | no |
| CgstTotal | numeric(18,4) | no |
| IgstTotal | numeric(18,4) | no |
| IsInterState | boolean | no |
| PartyGstin | text | yes |
| PlaceOfSupplyCode | text | yes |
| SgstTotal | numeric(18,4) | no |
| SupplierStateCode | text | yes |

**Foreign keys:** `BranchId` → `Branches` (restrict); `CustomerId` → `Customers` (restrict); `OrganisationId` → `Organisations` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_SalesReturns_BranchId`; `IX_SalesReturns_CustomerId`; `IX_SalesReturns_OrganisationId`; `IX_SalesReturns_OrganisationId_Number` (unique); `IX_SalesReturns_OrganisationId_Status_DocumentDate`; `IX_SalesReturns_WarehouseId`

## SalesReturnItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| DocumentId | uuid | no |
| LineNo | integer | no |
| ProductId | uuid | no |
| Description | text | yes |
| UnitId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Rate | numeric(18,4) | no |
| DiscountPercent | numeric(18,4) | no |
| DiscountAmount | numeric(18,4) | no |
| TaxPercent | numeric(18,4) | no |
| TaxAmount | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ProcessedQuantity | numeric(18,4) | no |
| BatchNo | text | yes |
| ManufacturingDate | timestamp with time zone | yes |
| ExpiryDate | timestamp with time zone | yes |
| SerialNumbers | text | yes |
| LocationId | uuid | yes |
| SourceLineId | uuid | yes |
| SystemQuantity | numeric(18,4) | yes |
| Direction | integer | no |
| UnitCost | numeric(18,4) | no |
| CessAmount | numeric(18,4) | no |
| CessRate | numeric(18,4) | no |
| CgstAmount | numeric(18,4) | no |
| CgstRate | numeric(18,4) | no |
| HsnCode | text | yes |
| IgstAmount | numeric(18,4) | no |
| IgstRate | numeric(18,4) | no |
| SgstAmount | numeric(18,4) | no |
| SgstRate | numeric(18,4) | no |
| TaxableValue | numeric(18,4) | no |

**Foreign keys:** `DocumentId` → `SalesReturns` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `UnitId` → `Units` (restrict)

**Indexes:** `IX_SalesReturnItems_DocumentId`; `IX_SalesReturnItems_OrganisationId`; `IX_SalesReturnItems_ProductId`; `IX_SalesReturnItems_UnitId`

## CustomerPayments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| CustomerId | uuid | no |
| SalesInvoiceId | uuid | yes |
| PaymentDate | timestamp with time zone | no |
| Amount | numeric(18,4) | no |
| Mode | text | no |
| Reference | text | yes |
| Notes | text | yes |
| IsCancelled | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| AccountId | uuid | yes |

**Foreign keys:** `AccountId` → `Accounts` (restrict); `CustomerId` → `Customers` (restrict); `OrganisationId` → `Organisations` (restrict); `SalesInvoiceId` → `SalesInvoices` (restrict)

**Indexes:** `IX_CustomerPayments_AccountId`; `IX_CustomerPayments_CustomerId`; `IX_CustomerPayments_OrganisationId`; `IX_CustomerPayments_OrganisationId_Number` (unique); `IX_CustomerPayments_SalesInvoiceId`

# Assets

## AssetCategories

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| Code | text | no |
| Kind | integer | no |
| DepreciationMethod | integer | no |
| UsefulLifeYears | numeric(18,4) | no |
| SalvagePercent | numeric(18,4) | no |
| DepreciationRatePercent | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_AssetCategories_OrganisationId`; `IX_AssetCategories_OrganisationId_Code` (unique)

## Assets

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| AssetCode | text | no |
| Name | text | no |
| CategoryId | uuid | no |
| ProductId | uuid | yes |
| Make | text | yes |
| Model | text | yes |
| SerialNumber | text | yes |
| Imei | text | yes |
| Specification | text | yes |
| PurchaseDate | timestamp with time zone | yes |
| PurchaseCost | numeric(18,4) | no |
| SupplierId | uuid | yes |
| InvoiceNumber | text | yes |
| WarrantyExpiry | timestamp with time zone | yes |
| AmcVendor | text | yes |
| AmcStart | timestamp with time zone | yes |
| AmcExpiry | timestamp with time zone | yes |
| AmcCost | numeric(18,4) | no |
| LicenceKey | text | yes |
| LicenceSeats | integer | no |
| LicenceExpiry | timestamp with time zone | yes |
| BranchId | uuid | yes |
| WarehouseId | uuid | yes |
| DepartmentId | uuid | yes |
| Location | text | yes |
| AssignedEmployeeId | uuid | yes |
| Status | integer | no |
| CurrentValue | numeric(18,4) | no |
| AccumulatedDepreciation | numeric(18,4) | no |
| LastDepreciationDate | timestamp with time zone | yes |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `AssignedEmployeeId` → `EmployeeProfiles` (set null); `CategoryId` → `AssetCategories` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Assets_AssignedEmployeeId`; `IX_Assets_CategoryId`; `IX_Assets_OrganisationId`; `IX_Assets_OrganisationId_AssetCode` (unique)

## AssetAssignments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| AssetId | uuid | no |
| EmployeeId | uuid | yes |
| DepartmentId | uuid | yes |
| AssignedAt | timestamp with time zone | no |
| ExpectedReturnDate | timestamp with time zone | yes |
| ReturnedAt | timestamp with time zone | yes |
| ReturnCondition | text | yes |
| Remarks | text | yes |
| IsActive | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `AssetId` → `Assets` (restrict); `EmployeeId` → `EmployeeProfiles` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_AssetAssignments_AssetId`; `IX_AssetAssignments_EmployeeId`; `IX_AssetAssignments_OrganisationId`

## AssetTransfers

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| AssetId | uuid | no |
| FromBranchId | uuid | yes |
| ToBranchId | uuid | yes |
| FromLocation | text | yes |
| ToLocation | text | yes |
| FromDepartmentId | uuid | yes |
| ToDepartmentId | uuid | yes |
| TransferDate | timestamp with time zone | no |
| Reason | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `AssetId` → `Assets` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_AssetTransfers_AssetId`; `IX_AssetTransfers_OrganisationId`

## AssetMaintenances

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| AssetId | uuid | no |
| MaintenanceType | integer | no |
| Status | integer | no |
| Vendor | text | yes |
| ScheduledDate | timestamp with time zone | no |
| CompletedDate | timestamp with time zone | yes |
| Cost | numeric(18,4) | no |
| Description | text | yes |
| Resolution | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `AssetId` → `Assets` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_AssetMaintenances_AssetId`; `IX_AssetMaintenances_OrganisationId`

## AssetDepreciations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| AssetId | uuid | no |
| PeriodStart | timestamp with time zone | no |
| PeriodEnd | timestamp with time zone | no |
| Method | integer | no |
| OpeningValue | numeric(18,4) | no |
| Amount | numeric(18,4) | no |
| ClosingValue | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `AssetId` → `Assets` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_AssetDepreciations_AssetId_PeriodEnd` (unique); `IX_AssetDepreciations_OrganisationId`

## AssetDisposals

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| AssetId | uuid | no |
| DisposalDate | timestamp with time zone | no |
| Method | text | no |
| BookValue | numeric(18,4) | no |
| SaleAmount | numeric(18,4) | no |
| Reason | text | yes |
| Status | integer | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `AssetId` → `Assets` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_AssetDisposals_AssetId`; `IX_AssetDisposals_OrganisationId`

# Manufacturing

## BillOfMaterials

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| ProductId | uuid | no |
| OutputQuantity | numeric(18,4) | no |
| LabourCost | numeric(18,4) | no |
| OverheadCost | numeric(18,4) | no |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict)

**Indexes:** `IX_BillOfMaterials_OrganisationId`; `IX_BillOfMaterials_OrganisationId_Code` (unique); `IX_BillOfMaterials_ProductId`

## BillOfMaterialItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| BillOfMaterialId | uuid | no |
| ProductId | uuid | no |
| Quantity | numeric(18,4) | no |
| ScrapPercent | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `BillOfMaterialId` → `BillOfMaterials` (cascade); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict)

**Indexes:** `IX_BillOfMaterialItems_BillOfMaterialId`; `IX_BillOfMaterialItems_OrganisationId`; `IX_BillOfMaterialItems_ProductId`

## ProductionOrders

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| JobType | integer | no |
| BillOfMaterialId | uuid | yes |
| ProductId | uuid | no |
| CustomerId | uuid | yes |
| PlannedQuantity | numeric(18,4) | no |
| ProducedQuantity | numeric(18,4) | no |
| ScrapQuantity | numeric(18,4) | no |
| RejectedQuantity | numeric(18,4) | no |
| WarehouseId | uuid | no |
| OutputWarehouseId | uuid | no |
| Status | integer | no |
| StartDate | timestamp with time zone | yes |
| DueDate | timestamp with time zone | yes |
| CompletedAt | timestamp with time zone | yes |
| MaterialCost | numeric(18,4) | no |
| LabourCost | numeric(18,4) | no |
| OverheadCost | numeric(18,4) | no |
| TotalCost | numeric(18,4) | no |
| UnitCost | numeric(18,4) | no |
| QuotedPrice | numeric(18,4) | no |
| Specifications | text | yes |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `BillOfMaterialId` → `BillOfMaterials` (restrict); `CustomerId` → `Customers` (restrict); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict)

**Indexes:** `IX_ProductionOrders_BillOfMaterialId`; `IX_ProductionOrders_CustomerId`; `IX_ProductionOrders_OrganisationId`; `IX_ProductionOrders_OrganisationId_Number` (unique); `IX_ProductionOrders_ProductId`

## ProductionMaterials

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductionOrderId | uuid | no |
| ProductId | uuid | no |
| RequiredQuantity | numeric(18,4) | no |
| IssuedQuantity | numeric(18,4) | no |
| IssuedCost | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `ProductionOrderId` → `ProductionOrders` (cascade)

**Indexes:** `IX_ProductionMaterials_OrganisationId`; `IX_ProductionMaterials_ProductId`; `IX_ProductionMaterials_ProductionOrderId`

## ProductionOutputs

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductionOrderId | uuid | no |
| Quantity | numeric(18,4) | no |
| UnitCost | numeric(18,4) | no |
| BatchNo | text | yes |
| OutputDate | timestamp with time zone | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductionOrderId` → `ProductionOrders` (restrict)

**Indexes:** `IX_ProductionOutputs_OrganisationId`; `IX_ProductionOutputs_ProductionOrderId`

## QualityInspections

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductionOrderId | uuid | yes |
| GoodsReceiptId | uuid | yes |
| ProductId | uuid | no |
| InspectedQuantity | numeric(18,4) | no |
| PassedQuantity | numeric(18,4) | no |
| RejectedQuantity | numeric(18,4) | no |
| Result | integer | no |
| Inspector | text | yes |
| InspectionDate | timestamp with time zone | no |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict)

**Indexes:** `IX_QualityInspections_OrganisationId`; `IX_QualityInspections_ProductId`

## ProductionScraps

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductionOrderId | uuid | no |
| ProductId | uuid | yes |
| Quantity | numeric(18,4) | no |
| Reason | text | yes |
| ScrapDate | timestamp with time zone | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductionOrderId` → `ProductionOrders` (restrict)

**Indexes:** `IX_ProductionScraps_OrganisationId`; `IX_ProductionScraps_ProductionOrderId`

# Operations, reports & integration

## TaskItems

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Title | text | no |
| Description | text | yes |
| Priority | integer | no |
| Status | integer | no |
| DueDate | timestamp with time zone | yes |
| DepartmentId | uuid | yes |
| CompletedAt | timestamp with time zone | yes |
| ChecklistJson | text | no |
| ReminderSentAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_TaskItems_OrganisationId`

## TaskAssignments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| TaskItemId | uuid | no |
| UserId | uuid | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `TaskItemId` → `TaskItems` (cascade); `UserId` → `Users` (cascade)

**Indexes:** `IX_TaskAssignments_OrganisationId`; `IX_TaskAssignments_TaskItemId`; `IX_TaskAssignments_UserId`

## TaskComments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| TaskItemId | uuid | no |
| UserId | uuid | no |
| UserName | text | no |
| Comment | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `TaskItemId` → `TaskItems` (cascade)

**Indexes:** `IX_TaskComments_OrganisationId`; `IX_TaskComments_TaskItemId`

## Attachments

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| EntityType | text | no |
| EntityId | uuid | no |
| FileName | text | no |
| StoragePath | text | no |
| ContentType | text | no |
| SizeBytes | bigint | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Attachments_EntityType_EntityId`; `IX_Attachments_OrganisationId`

## Notifications

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| OrganisationId | uuid | yes |
| UserId | uuid | no |
| Type | integer | no |
| Title | text | no |
| Message | text | no |
| Link | text | yes |
| IsRead | boolean | no |
| ReadAt | timestamp with time zone | yes |
| DedupKey | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |

**Indexes:** `IX_Notifications_DedupKey`; `IX_Notifications_UserId_IsRead`

## NotificationTemplates

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Channel | text | no |
| Subject | text | no |
| Body | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_NotificationTemplates_OrganisationId`

## ApprovalWorkflows

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DocumentType | text | no |
| Name | text | no |
| IsActive | boolean | no |
| MinimumAmount | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_ApprovalWorkflows_OrganisationId`

## ApprovalSteps

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| WorkflowId | uuid | no |
| Level | integer | no |
| Name | text | no |
| RoleId | uuid | yes |
| UserId | uuid | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `WorkflowId` → `ApprovalWorkflows` (cascade)

**Indexes:** `IX_ApprovalSteps_OrganisationId`; `IX_ApprovalSteps_WorkflowId`

## ApprovalRequests

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DocumentType | text | no |
| DocumentId | uuid | no |
| DocumentNumber | text | yes |
| WorkflowId | uuid | no |
| CurrentLevel | integer | no |
| TotalLevels | integer | no |
| Status | integer | no |
| RequestedBy | uuid | no |
| CompletedAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_ApprovalRequests_DocumentType_DocumentId`; `IX_ApprovalRequests_OrganisationId`

## ApprovalHistories

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ApprovalRequestId | uuid | no |
| Level | integer | no |
| Action | integer | no |
| UserId | uuid | no |
| UserName | text | no |
| Comment | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `ApprovalRequestId` → `ApprovalRequests` (cascade); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_ApprovalHistories_ApprovalRequestId`; `IX_ApprovalHistories_OrganisationId`

## ReportTemplates

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Name | text | no |
| ReportCode | text | no |
| ConfigJson | text | no |
| IsShared | boolean | no |
| Schedule | text | no |
| ScheduleFormat | text | no |
| Recipients | text | yes |
| LastRunAt | timestamp with time zone | yes |
| NextRunAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_ReportTemplates_OrganisationId`

## ReportExportJobs

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ReportCode | text | no |
| Format | text | no |
| ParametersJson | text | no |
| Status | integer | no |
| FileName | text | yes |
| StoragePath | text | yes |
| Error | text | yes |
| RowCount | integer | no |
| CompletedAt | timestamp with time zone | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_ReportExportJobs_OrganisationId`

## IntegrationSettings

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Provider | text | no |
| IsEnabled | boolean | no |
| Host | text | no |
| Port | integer | no |
| CompanyName | text | yes |
| DetectedProduct | text | yes |
| DetectedVersion | text | yes |
| AutoSync | boolean | no |
| SyncIntervalMinutes | integer | no |
| SyncDirection | text | no |
| LastTestedAt | timestamp with time zone | yes |
| LastTestSuccess | boolean | yes |
| LastTestMessage | text | yes |
| LastSyncAt | timestamp with time zone | yes |
| PurchaseLedger | text | yes |
| SalesLedger | text | yes |
| CgstLedger | text | yes |
| SgstLedger | text | yes |
| IgstLedger | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_IntegrationSettings_OrganisationId`; `IX_IntegrationSettings_OrganisationId_Provider` (unique)

## TallyMappings

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| MappingType | text | no |
| LocalId | uuid | yes |
| LocalName | text | no |
| TallyName | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_TallyMappings_OrganisationId`; `IX_TallyMappings_OrganisationId_MappingType_LocalName` (unique)

## TallySyncLogs

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DocumentType | text | no |
| DocumentId | uuid | yes |
| DocumentNumber | text | yes |
| Direction | text | no |
| Success | boolean | no |
| ContentHash | text | yes |
| RequestXml | text | yes |
| ResponseText | text | yes |
| Error | text | yes |
| IsManual | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_TallySyncLogs_OrganisationId`; `IX_TallySyncLogs_OrganisationId_DocumentType_DocumentId`

# Licensing & GST compliance

## UserLicenceSeats

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| UserId | uuid | no |
| ProductCode | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `UserId` → `Users` (cascade)

**Indexes:** `IX_UserLicenceSeats_OrganisationId`; `IX_UserLicenceSeats_UserId_ProductCode` (unique)

## GstComplianceSettings

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Mode | text | no |
| GspBaseUrl | text | yes |
| ClientId | text | yes |
| ClientSecretEncrypted | text | yes |
| ApiUsername | text | yes |
| ApiPasswordEncrypted | text | yes |
| EInvoiceEnabled | boolean | no |
| EwayBillEnabled | boolean | no |
| EwayBillThreshold | numeric(18,4) | no |
| LastTestedAt | timestamp with time zone | yes |
| LastTestMessage | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_GstComplianceSettings_OrganisationId` (unique)

## EInvoiceRecords

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DocumentType | text | no |
| DocumentId | uuid | no |
| DocumentNumber | text | no |
| Status | text | no |
| Irn | text | yes |
| AckNo | text | yes |
| AckDate | timestamp with time zone | yes |
| SignedQrCode | text | yes |
| SignedInvoice | text | yes |
| RequestJson | text | yes |
| ResponseJson | text | yes |
| Error | text | yes |
| CancelReason | text | yes |
| CancelledAt | timestamp with time zone | yes |
| Source | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_EInvoiceRecords_Irn`; `IX_EInvoiceRecords_OrganisationId`; `IX_EInvoiceRecords_OrganisationId_DocumentType_DocumentId`

## EwayBills

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| DocumentType | text | no |
| DocumentId | uuid | no |
| DocumentNumber | text | no |
| Status | text | no |
| EwbNo | text | yes |
| EwbDate | timestamp with time zone | yes |
| ValidUpto | timestamp with time zone | yes |
| SupplyType | text | no |
| SubSupplyType | text | no |
| DistanceKm | integer | no |
| TransMode | text | no |
| TransporterId | text | yes |
| TransporterName | text | yes |
| TransDocNo | text | yes |
| TransDocDate | timestamp with time zone | yes |
| VehicleNo | text | yes |
| VehicleType | text | no |
| TotalValue | numeric(18,4) | no |
| RequestJson | text | yes |
| ResponseJson | text | yes |
| Error | text | yes |
| CancelReason | text | yes |
| CancelledAt | timestamp with time zone | yes |
| Source | text | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_EwayBills_EwbNo`; `IX_EwayBills_OrganisationId`; `IX_EwayBills_OrganisationId_DocumentType_DocumentId`

# Subcontracting & routing

## SubcontractOrders

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| OrderDate | timestamp with time zone | no |
| SupplierId | uuid | no |
| ProductId | uuid | no |
| BillOfMaterialId | uuid | yes |
| PlannedQuantity | numeric(18,4) | no |
| ReceivedQuantity | numeric(18,4) | no |
| ServiceRate | numeric(18,4) | no |
| WarehouseId | uuid | no |
| JobWorkerWarehouseId | uuid | no |
| DueDate | timestamp with time zone | yes |
| Status | text | no |
| MaterialCost | numeric(18,4) | no |
| ServiceCost | numeric(18,4) | no |
| PurchaseInvoiceId | uuid | yes |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `BillOfMaterialId` → `BillOfMaterials` (restrict); `JobWorkerWarehouseId` → `Warehouses` (restrict); `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `SupplierId` → `Suppliers` (restrict); `WarehouseId` → `Warehouses` (restrict)

**Indexes:** `IX_SubcontractOrders_BillOfMaterialId`; `IX_SubcontractOrders_JobWorkerWarehouseId`; `IX_SubcontractOrders_OrganisationId`; `IX_SubcontractOrders_OrganisationId_Number` (unique); `IX_SubcontractOrders_ProductId`; `IX_SubcontractOrders_SupplierId`; `IX_SubcontractOrders_WarehouseId`

## SubcontractMaterials

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| SubcontractOrderId | uuid | no |
| ProductId | uuid | no |
| QuantityPerUnit | numeric(18,4) | no |
| RequiredQuantity | numeric(18,4) | no |
| SentQuantity | numeric(18,4) | no |
| ConsumedQuantity | numeric(18,4) | no |
| ReturnedQuantity | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductId` → `Products` (restrict); `SubcontractOrderId` → `SubcontractOrders` (cascade)

**Indexes:** `IX_SubcontractMaterials_OrganisationId`; `IX_SubcontractMaterials_ProductId`; `IX_SubcontractMaterials_SubcontractOrderId`

## SubcontractMovements

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| SubcontractOrderId | uuid | no |
| Number | text | no |
| MovementType | text | no |
| MovementDate | timestamp with time zone | no |
| LinesJson | text | no |
| Quantity | numeric(18,4) | no |
| Value | numeric(18,4) | no |
| VehicleNo | text | yes |
| Remarks | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `SubcontractOrderId` → `SubcontractOrders` (cascade)

**Indexes:** `IX_SubcontractMovements_OrganisationId`; `IX_SubcontractMovements_OrganisationId_Number` (unique); `IX_SubcontractMovements_SubcontractOrderId`

## WorkCenters

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| CostPerHour | numeric(18,4) | no |
| CapacityHoursPerDay | numeric(18,4) | no |
| Description | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_WorkCenters_OrganisationId`; `IX_WorkCenters_OrganisationId_Code` (unique)

## BomOperations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| BillOfMaterialId | uuid | no |
| Sequence | integer | no |
| Name | text | no |
| WorkCenterId | uuid | yes |
| SetupMinutes | numeric(18,4) | no |
| RunMinutesPerUnit | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `BillOfMaterialId` → `BillOfMaterials` (cascade); `OrganisationId` → `Organisations` (restrict); `WorkCenterId` → `WorkCenters` (set null)

**Indexes:** `IX_BomOperations_BillOfMaterialId`; `IX_BomOperations_OrganisationId`; `IX_BomOperations_WorkCenterId`

## ProductionOperations

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| ProductionOrderId | uuid | no |
| Sequence | integer | no |
| Name | text | no |
| WorkCenterId | uuid | yes |
| PlannedMinutes | numeric(18,4) | no |
| ActualMinutes | numeric(18,4) | no |
| CompletedQuantity | numeric(18,4) | no |
| Status | text | no |
| StartedAt | timestamp with time zone | yes |
| CompletedAt | timestamp with time zone | yes |
| Operator | text | yes |
| Cost | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ProductionOrderId` → `ProductionOrders` (cascade); `WorkCenterId` → `WorkCenters` (set null)

**Indexes:** `IX_ProductionOperations_OrganisationId`; `IX_ProductionOperations_ProductionOrderId`; `IX_ProductionOperations_WorkCenterId`

# Finance

## Accounts

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| AccountType | text | no |
| ParentId | uuid | yes |
| IsGroup | boolean | no |
| IsSystem | boolean | no |
| SystemCode | text | yes |
| OpeningBalance | numeric(18,4) | no |
| IsBank | boolean | no |
| IsCash | boolean | no |
| BankName | text | yes |
| BankAccountNo | text | yes |
| Ifsc | text | yes |
| Description | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict); `ParentId` → `Accounts` (restrict)

**Indexes:** `IX_Accounts_OrganisationId`; `IX_Accounts_OrganisationId_Code` (unique); `IX_Accounts_OrganisationId_SystemCode`; `IX_Accounts_ParentId`

## JournalEntries

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| EntryDate | timestamp with time zone | no |
| VoucherType | text | no |
| Narration | text | yes |
| SourceType | text | yes |
| SourceId | uuid | yes |
| SourceNumber | text | yes |
| Status | text | no |
| ReversalOfId | uuid | yes |
| TotalDebit | numeric(18,4) | no |
| TotalCredit | numeric(18,4) | no |
| PostingKey | text | yes |
| IsAutomatic | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_JournalEntries_OrganisationId`; `IX_JournalEntries_OrganisationId_EntryDate`; `IX_JournalEntries_OrganisationId_Number` (unique); `IX_JournalEntries_OrganisationId_PostingKey` (unique); `IX_JournalEntries_SourceType_SourceId`

## JournalLines

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| JournalEntryId | uuid | no |
| AccountId | uuid | no |
| Debit | numeric(18,4) | no |
| Credit | numeric(18,4) | no |
| PartyType | text | yes |
| PartyId | uuid | yes |
| Narration | text | yes |
| ClearedDate | timestamp with time zone | yes |
| BankReference | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `AccountId` → `Accounts` (restrict); `JournalEntryId` → `JournalEntries` (cascade); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_JournalLines_AccountId`; `IX_JournalLines_JournalEntryId`; `IX_JournalLines_OrganisationId`; `IX_JournalLines_OrganisationId_AccountId`; `IX_JournalLines_PartyType_PartyId`

## FinanceSettings

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| LockDate | timestamp with time zone | yes |
| AutoPostDocuments | boolean | no |
| DefaultBankAccountId | uuid | yes |
| DefaultCashAccountId | uuid | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_FinanceSettings_OrganisationId` (unique)

# CRM

## Leads

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| Name | text | no |
| CompanyName | text | yes |
| Email | text | yes |
| Mobile | text | yes |
| Source | text | no |
| Status | text | no |
| OwnerUserId | uuid | yes |
| ExpectedValue | numeric(18,4) | no |
| Requirement | text | yes |
| Address | text | yes |
| City | text | yes |
| State | text | yes |
| NextFollowUpAt | timestamp with time zone | yes |
| LostReason | text | yes |
| ConvertedCustomerId | uuid | yes |
| ConvertedOpportunityId | uuid | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Leads_OrganisationId`; `IX_Leads_OrganisationId_Number` (unique); `IX_Leads_OrganisationId_Status`

## Opportunities

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| Name | text | no |
| CustomerId | uuid | yes |
| LeadId | uuid | yes |
| Stage | text | no |
| Probability | numeric(18,4) | no |
| ExpectedValue | numeric(18,4) | no |
| ExpectedCloseDate | timestamp with time zone | yes |
| OwnerUserId | uuid | yes |
| SalesQuotationId | uuid | yes |
| SalesOrderId | uuid | yes |
| LostReason | text | yes |
| ClosedAt | timestamp with time zone | yes |
| Notes | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `CustomerId` → `Customers` (restrict); `LeadId` → `Leads` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Opportunities_CustomerId`; `IX_Opportunities_LeadId`; `IX_Opportunities_OrganisationId`; `IX_Opportunities_OrganisationId_Number` (unique)

## CrmActivities

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| EntityType | text | no |
| EntityId | uuid | no |
| ActivityType | text | no |
| Subject | text | no |
| Notes | text | yes |
| ActivityDate | timestamp with time zone | no |
| Outcome | text | yes |
| NextFollowUpAt | timestamp with time zone | yes |
| OwnerUserId | uuid | yes |
| IsDone | boolean | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_CrmActivities_EntityType_EntityId`; `IX_CrmActivities_OrganisationId`

# HRMS & payroll

## LeaveTypes

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Code | text | no |
| Name | text | no |
| AnnualQuota | numeric(18,4) | no |
| IsPaid | boolean | no |
| CarryForward | boolean | no |
| MaxCarryForward | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_LeaveTypes_OrganisationId`; `IX_LeaveTypes_OrganisationId_Code` (unique)

## LeaveApplications

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Number | text | no |
| EmployeeId | uuid | no |
| LeaveTypeId | uuid | no |
| FromDate | timestamp with time zone | no |
| ToDate | timestamp with time zone | no |
| HalfDay | boolean | no |
| Days | numeric(18,4) | no |
| Reason | text | yes |
| Status | text | no |
| DecidedBy | uuid | yes |
| DecidedAt | timestamp with time zone | yes |
| DecisionComment | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `EmployeeId` → `EmployeeProfiles` (restrict); `LeaveTypeId` → `LeaveTypes` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_LeaveApplications_EmployeeId`; `IX_LeaveApplications_LeaveTypeId`; `IX_LeaveApplications_OrganisationId`; `IX_LeaveApplications_OrganisationId_Number` (unique)

## AttendanceRecords

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| EmployeeId | uuid | no |
| AttendanceDate | timestamp with time zone | no |
| Status | text | no |
| CheckIn | timestamp with time zone | yes |
| CheckOut | timestamp with time zone | yes |
| WorkHours | numeric(18,4) | no |
| IsPaidLeave | boolean | no |
| Remarks | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `EmployeeId` → `EmployeeProfiles` (cascade); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_AttendanceRecords_EmployeeId_AttendanceDate` (unique); `IX_AttendanceRecords_OrganisationId`

## SalaryStructures

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| EmployeeId | uuid | no |
| EffectiveFrom | timestamp with time zone | no |
| Basic | numeric(18,4) | no |
| Hra | numeric(18,4) | no |
| SpecialAllowance | numeric(18,4) | no |
| OtherAllowance | numeric(18,4) | no |
| PfApplicable | boolean | no |
| EsiApplicable | boolean | no |
| ProfessionalTax | numeric(18,4) | no |
| TdsMonthly | numeric(18,4) | no |
| OtherDeduction | numeric(18,4) | no |
| BankAccountNo | text | yes |
| Ifsc | text | yes |
| Pan | text | yes |
| Uan | text | yes |
| EsiNumber | text | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `EmployeeId` → `EmployeeProfiles` (restrict); `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_SalaryStructures_EmployeeId`; `IX_SalaryStructures_OrganisationId`

## PayrollRuns

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| Year | integer | no |
| Month | integer | no |
| Status | text | no |
| TotalGross | numeric(18,4) | no |
| TotalDeductions | numeric(18,4) | no |
| TotalNet | numeric(18,4) | no |
| TotalEmployerContribution | numeric(18,4) | no |
| JournalEntryId | uuid | yes |
| PaymentJournalId | uuid | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_PayrollRuns_OrganisationId`; `IX_PayrollRuns_OrganisationId_Year_Month` (unique)

## Payslips

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| PayrollRunId | uuid | no |
| EmployeeId | uuid | no |
| MonthDays | numeric(18,4) | no |
| PaidDays | numeric(18,4) | no |
| LopDays | numeric(18,4) | no |
| Basic | numeric(18,4) | no |
| Hra | numeric(18,4) | no |
| SpecialAllowance | numeric(18,4) | no |
| OtherAllowance | numeric(18,4) | no |
| Gross | numeric(18,4) | no |
| PfEmployee | numeric(18,4) | no |
| PfEmployer | numeric(18,4) | no |
| EsiEmployee | numeric(18,4) | no |
| EsiEmployer | numeric(18,4) | no |
| ProfessionalTax | numeric(18,4) | no |
| Tds | numeric(18,4) | no |
| OtherDeduction | numeric(18,4) | no |
| TotalDeductions | numeric(18,4) | no |
| NetPay | numeric(18,4) | no |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |

**Foreign keys:** `EmployeeId` → `EmployeeProfiles` (restrict); `OrganisationId` → `Organisations` (restrict); `PayrollRunId` → `PayrollRuns` (cascade)

**Indexes:** `IX_Payslips_EmployeeId`; `IX_Payslips_OrganisationId`; `IX_Payslips_PayrollRunId`

# Other

## Holidaies

| Column | Type | Null |
|---|---|---|
| Id | uuid | no |
| HolidayDate | timestamp with time zone | no |
| Name | text | no |
| IsOptional | boolean | no |
| BranchId | uuid | yes |
| CreatedAt | timestamp with time zone | no |
| CreatedBy | uuid | yes |
| UpdatedAt | timestamp with time zone | yes |
| UpdatedBy | uuid | yes |
| OrganisationId | uuid | no |
| IsActive | boolean | no |
| IsDeleted | boolean | no |
| DeletedAt | timestamp with time zone | yes |

**Foreign keys:** `OrganisationId` → `Organisations` (restrict)

**Indexes:** `IX_Holidaies_OrganisationId`; `IX_Holidaies_OrganisationId_HolidayDate`
