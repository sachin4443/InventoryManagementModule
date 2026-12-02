import { Navigate, Route, Routes, useLocation, useParams } from 'react-router-dom'
import type { ReactNode } from 'react'
import { useAuth } from '../contexts/AuthContext'
import AppLayout from '../layouts/AppLayout'
import { Spinner } from '../components/ui'
import { ForgotPasswordPage, LoginPage, ResetPasswordPage, SetupPage, VerifyEmailPage } from '../pages/auth/AuthPages'
import RootDashboard from '../pages/rootadmin/RootDashboard'
import { OrganisationCreatePage, OrganisationDetailPage, OrganisationsPage } from '../pages/rootadmin/Organisations'
import { AuditPage, BackupsPage, BusinessTypesPage, LicencesPage, ModulesCatalogPage, PaymentsPage as RootPaymentsPage, PlansPage, PlatformSettingsPage, PlatformUsersPage, TemplatesPage } from '../pages/rootadmin/RootPages'
import OrgDashboard from '../pages/organisation/Dashboard'
import { ApprovalWorkflowsPage, ApprovalsPage, BrandingPage, CommunicationPage, EmployeesPage, OrgSettingsPage, RolesPage, SubscriptionPage, TasksPage } from '../pages/organisation/OrgAdmin'
import { ProfilePage } from '../pages/profile/ProfilePage'
import { MasterPage } from '../pages/inventory/MasterPage'
import { MASTER_CONFIGS } from '../pages/inventory/masterConfigs'
import { AssetAssignmentsPage, AssetsPage, BatchesPage, DepreciationPage, DisposalsPage, ProductsPage, ReorderPage, ReservationsPage, StockBalancesPage, StockLedgerPage } from '../pages/inventory/InventoryPages'
import { DocumentEditorPage, DocumentListPage, DocumentViewPage, PaymentsPage, QuotationComparePage } from '../pages/purchase/Documents'
import { BarcodePage, PosPage } from '../pages/sales/SalesPages'
import { BomPage, ProductionOrdersPage } from '../pages/manufacturing/Manufacturing'
import { ReportBuilderPage, ReportsPage, TallyPage } from '../pages/reports/Reports'
import { BankReconciliationPage, ChartOfAccountsPage, FinanceSettingsPage, FinancialStatementsPage, VouchersPage } from '../pages/erp/Finance'
import { GstDashboardPage, GstSettingsPage } from '../pages/erp/Gst'
import { MrpPage, SubcontractingPage, WorkCentresPage } from '../pages/erp/Manufacturing'
import { ActivitiesPage, LeadsPage, OpportunitiesPage } from '../pages/erp/Crm'
import { AttendancePage, HrSetupPage, LeavesPage, PayrollPage, SelfServicePage } from '../pages/erp/Hr'
import { LicenceSeatsPage, ProcessFlowsPage } from '../pages/erp/Admin'

function RequireAuth({ platform, children }: { platform: boolean; children: ReactNode }) {
  const { user, loading, isPlatform } = useAuth()
  const location = useLocation()
  if (loading) return <div className="vh-100 d-flex align-items-center justify-content-center"><Spinner /></div>
  if (!user) return <Navigate to={`/login?next=${encodeURIComponent(location.pathname)}`} replace />
  if (platform && !isPlatform) return <Navigate to="/app" replace />
  if (!platform && isPlatform) return <Navigate to="/root" replace />
  return <>{children}</>
}

/** Blocks routes for modules the user cannot view (the backend enforces this too). */
function Guard({ module, children }: { module: string; children: ReactNode }) {
  const { can } = useAuth()
  if (!can(module) && !(module === 'pos' && can('pos', 'Add'))) return <div className="alert alert-warning">You do not have access to this module, or it is not enabled for your organisation / subscription.</div>
  return <>{children}</>
}

function MasterRoute({ name }: { name: string }) {
  const cfg = MASTER_CONFIGS[name]
  return <Guard module={cfg.module}><MasterPage key={name} cfg={cfg} /></Guard>
}

function DocGuard({ children }: { children: ReactNode }) {
  const { type = '' } = useParams()
  return <Guard module={type}>{children}</Guard>
}

export default function AppRoutes() {
  return (
    <Routes>
      <Route path="/setup" element={<SetupPage />} />
      <Route path="/login" element={<LoginPage />} />
      <Route path="/forgot-password" element={<ForgotPasswordPage />} />
      <Route path="/reset-password" element={<ResetPasswordPage />} />
      <Route path="/verify-email" element={<VerifyEmailPage />} />

      <Route path="/root" element={<RequireAuth platform><AppLayout /></RequireAuth>}>
        <Route index element={<RootDashboard />} />
        <Route path="organisations" element={<OrganisationsPage />} />
        <Route path="organisations/new" element={<OrganisationCreatePage />} />
        <Route path="organisations/:id" element={<OrganisationDetailPage />} />
        <Route path="plans" element={<PlansPage />} />
        <Route path="licences" element={<LicencesPage />} />
        <Route path="payments" element={<RootPaymentsPage />} />
        <Route path="templates" element={<TemplatesPage />} />
        <Route path="modules" element={<ModulesCatalogPage />} />
        <Route path="business-types" element={<BusinessTypesPage />} />
        <Route path="users" element={<PlatformUsersPage />} />
        <Route path="audit" element={<AuditPage />} />
        <Route path="backups" element={<BackupsPage />} />
        <Route path="settings" element={<PlatformSettingsPage />} />
        <Route path="profile" element={<ProfilePage />} />
      </Route>

      <Route path="/app" element={<RequireAuth platform={false}><AppLayout /></RequireAuth>}>
        <Route index element={<OrgDashboard />} />
        <Route path="profile" element={<ProfilePage />} />
        <Route path="products" element={<Guard module="products"><ProductsPage /></Guard>} />
        {Object.keys(MASTER_CONFIGS).map((k) => <Route key={k} path={k} element={<MasterRoute name={k} />} />)}
        <Route path="stock" element={<Guard module="stock-balances"><StockBalancesPage /></Guard>} />
        <Route path="stock-ledger" element={<Guard module="stock-ledger"><StockLedgerPage /></Guard>} />
        <Route path="batches" element={<Guard module="batches"><BatchesPage /></Guard>} />
        <Route path="reservations" element={<Guard module="stock-reservations"><ReservationsPage /></Guard>} />
        <Route path="reorder" element={<Guard module="reorder"><ReorderPage /></Guard>} />
        <Route path="barcodes" element={<Guard module="barcodes"><BarcodePage /></Guard>} />
        <Route path="pos" element={<Guard module="pos"><PosPage /></Guard>} />
        <Route path="documents/:type" element={<DocGuard><DocumentListPage /></DocGuard>} />
        <Route path="documents/:type/new" element={<DocGuard><DocumentEditorPage /></DocGuard>} />
        <Route path="documents/:type/:id" element={<DocGuard><DocumentViewPage /></DocGuard>} />
        <Route path="documents/:type/:id/edit" element={<DocGuard><DocumentEditorPage /></DocGuard>} />
        <Route path="quotation-compare/:id" element={<Guard module="purchase-quotations"><QuotationComparePage /></Guard>} />
        <Route path="supplier-payments" element={<Guard module="supplier-payments"><PaymentsPage kind="supplier" /></Guard>} />
        <Route path="customer-payments" element={<Guard module="customer-payments"><PaymentsPage kind="customer" /></Guard>} />
        <Route path="assets" element={<Guard module="assets"><AssetsPage /></Guard>} />
        <Route path="software-licences" element={<Guard module="software-licences"><AssetsPage software /></Guard>} />
        <Route path="asset-assignments" element={<Guard module="asset-assignments"><AssetAssignmentsPage /></Guard>} />
        <Route path="asset-depreciation" element={<Guard module="asset-depreciation"><DepreciationPage /></Guard>} />
        <Route path="asset-disposals" element={<Guard module="asset-disposals"><DisposalsPage /></Guard>} />
        <Route path="bom" element={<Guard module="bom"><BomPage /></Guard>} />
        <Route path="production" element={<Guard module="production-orders"><ProductionOrdersPage /></Guard>} />
        <Route path="job-orders" element={<Guard module="job-orders"><ProductionOrdersPage jobOrders /></Guard>} />
        <Route path="quality" element={<MasterRoute name="quality-inspections" />} />
        <Route path="tasks" element={<Guard module="tasks"><TasksPage /></Guard>} />
        <Route path="approvals" element={<Guard module="approvals"><ApprovalsPage /></Guard>} />
        <Route path="approval-workflows" element={<Guard module="approval-workflows"><ApprovalWorkflowsPage /></Guard>} />
        <Route path="reports" element={<Guard module="reports"><ReportsPage /></Guard>} />
        <Route path="report-builder" element={<Guard module="report-builder"><ReportBuilderPage /></Guard>} />
        <Route path="tally" element={<Guard module="tally"><TallyPage /></Guard>} />
        <Route path="employees" element={<Guard module="employees"><EmployeesPage /></Guard>} />
        <Route path="roles" element={<Guard module="roles"><RolesPage /></Guard>} />
        <Route path="settings" element={<Guard module="org-settings"><OrgSettingsPage /></Guard>} />
        <Route path="branding" element={<Guard module="branding"><BrandingPage /></Guard>} />
        <Route path="communication" element={<Guard module="communication-settings"><CommunicationPage /></Guard>} />
        <Route path="subscription" element={<SubscriptionPage />} />
        <Route path="audit-logs" element={<Guard module="audit-logs"><AuditPage endpoint="/audit-logs" title="Audit logs" /></Guard>} />
        <Route path="backups" element={<Guard module="backups"><BackupsPage platform={false} /></Guard>} />
        <Route path="flows" element={<ProcessFlowsPage />} />
        <Route path="licence-seats" element={<Guard module="licence-seats"><LicenceSeatsPage /></Guard>} />
        <Route path="gst" element={<Guard module="gst-compliance"><GstDashboardPage /></Guard>} />
        <Route path="gst-settings" element={<Guard module="gst-settings"><GstSettingsPage /></Guard>} />
        <Route path="subcontracting" element={<Guard module="subcontract-orders"><SubcontractingPage /></Guard>} />
        <Route path="work-centres" element={<Guard module="work-centres"><WorkCentresPage /></Guard>} />
        <Route path="mrp" element={<Guard module="mrp"><MrpPage /></Guard>} />
        <Route path="finance/accounts" element={<Guard module="chart-of-accounts"><ChartOfAccountsPage /></Guard>} />
        <Route path="finance/vouchers" element={<Guard module="vouchers"><VouchersPage /></Guard>} />
        <Route path="finance/reports" element={<Guard module="finance-reports"><FinancialStatementsPage /></Guard>} />
        <Route path="finance/bank-reconciliation" element={<Guard module="bank-reconciliation"><BankReconciliationPage /></Guard>} />
        <Route path="finance/settings" element={<Guard module="finance-settings"><FinanceSettingsPage /></Guard>} />
        <Route path="crm/leads" element={<Guard module="crm-leads"><LeadsPage /></Guard>} />
        <Route path="crm/opportunities" element={<Guard module="crm-opportunities"><OpportunitiesPage /></Guard>} />
        <Route path="crm/activities" element={<Guard module="crm-activities"><ActivitiesPage /></Guard>} />
        <Route path="hr/setup" element={<Guard module="hr-setup"><HrSetupPage /></Guard>} />
        <Route path="hr/attendance" element={<Guard module="attendance"><AttendancePage /></Guard>} />
        <Route path="hr/leaves" element={<Guard module="leave-applications"><LeavesPage /></Guard>} />
        <Route path="hr/payroll" element={<Guard module="payroll"><PayrollPage /></Guard>} />
        <Route path="hr/me" element={<Guard module="hr-self-service"><SelfServicePage /></Guard>} />
      </Route>
      <Route path="*" element={<Navigate to="/login" replace />} />
    </Routes>
  )
}
