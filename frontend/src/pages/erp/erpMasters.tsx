import { toast } from '../../utils/notify'
import { api } from '../../api/client'
import type { FieldDef } from '../../components/forms'
import { applyServerErrors } from '../../components/forms'
import { StatusBadge } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney } from '../../utils/format'
import { activeColumn, type MasterConfig } from '../inventory/MasterPage'

const opts = (xs: string[]) => xs.map((v) => ({ value: v, label: v }))
export const LEAD_SOURCES = ['Website', 'Referral', 'Walk-in', 'Phone', 'Email', 'Social media', 'Exhibition', 'Partner', 'Other']
export const ACTIVITY_TYPES = ['Call', 'Meeting', 'Email', 'Visit', 'Demo', 'Note']
const STATES = ['Andhra Pradesh', 'Assam', 'Bihar', 'Chhattisgarh', 'Delhi', 'Goa', 'Gujarat', 'Haryana', 'Himachal Pradesh', 'Jharkhand', 'Karnataka', 'Kerala', 'Madhya Pradesh', 'Maharashtra', 'Odisha', 'Punjab', 'Rajasthan', 'Tamil Nadu', 'Telangana', 'Uttar Pradesh', 'Uttarakhand', 'West Bengal']

/** Master-data screens of the ERP modules (served by the generic /masters API). */
export const ERP_MASTERS: Record<string, MasterConfig> = {
  'work-centres': {
    resource: 'work-centres', module: 'work-centres', title: 'Work centres', singular: 'Work centre', subtitle: 'Machines / lines / departments with hourly cost and daily capacity – used for routing and labour costing',
    fields: [{ name: 'code', label: 'Code', help: 'Leave blank to auto-generate', col: 4 }, { name: 'name', label: 'Name', required: true, col: 8 },
      { name: 'costPerHour', label: 'Cost per hour', type: 'number', min: 0, col: 6 }, { name: 'capacityHoursPerDay', label: 'Capacity (hours/day)', type: 'number', min: 0, max: 24, col: 6 },
      { name: 'description', label: 'Description', type: 'textarea', col: 12 }, { name: 'isActive', label: 'Active', type: 'checkbox' }],
    defaults: { costPerHour: 0, capacityHoursPerDay: 8 },
    columns: [{ key: 'code', label: 'Code' }, { key: 'name', label: 'Name' }, { key: 'costPerHour', label: 'Cost / hour', render: (r) => fmtMoney(r.costPerHour) }, { key: 'capacityHoursPerDay', label: 'Capacity h/day' }, activeColumn],
  },
  leads: {
    resource: 'leads', module: 'crm-leads', title: 'Leads', singular: 'Lead', modalSize: 'xl', subtitle: 'Capture enquiries → log follow-ups → qualify → convert to customer + opportunity',
    fields: [{ name: 'number', label: 'Lead no.', help: 'Auto-generated', col: 3, readOnlyOnEdit: true }, { name: 'name', label: 'Contact name', required: true, col: 5 }, { name: 'companyName', label: 'Company', col: 4 },
      { name: 'mobile', label: 'Mobile', col: 4 }, { name: 'email', label: 'Email', type: 'email', col: 4 }, { name: 'source', label: 'Source', type: 'select', options: opts(LEAD_SOURCES), required: true, col: 4 },
      { name: 'expectedValue', label: 'Expected value', type: 'number', min: 0, col: 4 }, { name: 'nextFollowUpAt', label: 'Next follow-up', type: 'date', col: 4 }, { name: 'ownerUserId', label: 'Owner', type: 'entity', resource: '/tasks/users', labelKey: 'fullName', col: 4 },
      { name: 'requirement', label: 'Requirement', type: 'textarea', col: 12 }, { name: 'address', label: 'Address', col: 6 }, { name: 'city', label: 'City', col: 3 }, { name: 'state', label: 'State', type: 'select', options: opts(STATES), col: 3 }],
    defaults: { source: 'Website', expectedValue: 0 },
    columns: [{ key: 'number', label: 'No.', sortable: true }, { key: 'name', label: 'Contact', sortable: true, render: (r) => <>{r.name}<div className="small text-secondary">{r.companyName}</div></> },
      { key: 'mobile', label: 'Mobile' }, { key: 'source', label: 'Source', hideOnMobile: true }, { key: 'expectedValue', label: 'Value', render: (r) => fmtMoney(r.expectedValue) },
      { key: 'nextFollowUpAt', label: 'Follow-up', render: (r) => r.nextFollowUpAt ? <span className={new Date(r.nextFollowUpAt) < new Date() && !['Converted', 'Lost'].includes(r.status) ? 'text-danger fw-semibold' : ''}>{fmtDate(r.nextFollowUpAt)}</span> : '' },
      { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> }],
  },
  'crm-activities': {
    resource: 'crm-activities', module: 'crm-activities', title: 'Follow-ups & activities', singular: 'Activity', subtitle: 'Calls, meetings, visits and demos against leads, opportunities and customers',
    fields: [{ name: 'entityType', label: 'Related to', type: 'select', options: opts(['Lead', 'Opportunity', 'Customer']), required: true, col: 4 },
      { name: 'entityId', label: 'Record', type: 'entity', resource: 'leads', required: true, col: 8, help: 'Pick the lead (or paste an opportunity / customer id)' },
      { name: 'activityType', label: 'Type', type: 'select', options: opts(ACTIVITY_TYPES), required: true, col: 4 }, { name: 'subject', label: 'Subject', required: true, col: 8 },
      { name: 'activityDate', label: 'Date', type: 'date', required: true, col: 4 }, { name: 'nextFollowUpAt', label: 'Next follow-up', type: 'date', col: 4 }, { name: 'outcome', label: 'Outcome', col: 4 },
      { name: 'notes', label: 'Notes', type: 'textarea', col: 12 }, { name: 'isDone', label: 'Completed', type: 'checkbox' }],
    defaults: { entityType: 'Lead', activityType: 'Call', activityDate: new Date().toISOString(), isDone: true },
    columns: [{ key: 'activityDate', label: 'Date', render: (r) => fmtDateTime(r.activityDate) }, { key: 'activityType', label: 'Type' }, { key: 'subject', label: 'Subject' }, { key: 'entityType', label: 'For' },
      { key: 'outcome', label: 'Outcome', hideOnMobile: true }, { key: 'nextFollowUpAt', label: 'Next follow-up', render: (r) => fmtDate(r.nextFollowUpAt) }, { key: 'isDone', label: 'Done', render: (r) => r.isDone ? '✓' : 'Planned' }],
  },
  holidays: {
    resource: 'holidays', module: 'hr-setup', title: 'Holidays', singular: 'Holiday',
    fields: [{ name: 'holidayDate', label: 'Date', type: 'date', required: true, col: 4 }, { name: 'name', label: 'Holiday', required: true, col: 8 }, { name: 'branchId', label: 'Branch (blank = all)', type: 'entity', resource: 'branches' }, { name: 'isOptional', label: 'Optional / restricted holiday', type: 'checkbox' }],
    columns: [{ key: 'holidayDate', label: 'Date', sortable: true, render: (r) => fmtDate(r.holidayDate) }, { key: 'name', label: 'Holiday' }, { key: 'isOptional', label: 'Type', render: (r) => r.isOptional ? 'Optional' : 'Mandatory' }],
  },
  'leave-types': {
    resource: 'leave-types', module: 'hr-setup', title: 'Leave types', singular: 'Leave type',
    fields: [{ name: 'code', label: 'Code', required: true, col: 4 }, { name: 'name', label: 'Name', required: true, col: 8 }, { name: 'annualQuota', label: 'Annual quota (days, 0 = unlimited)', type: 'number', min: 0, col: 6 },
      { name: 'maxCarryForward', label: 'Max carry forward', type: 'number', min: 0, col: 6 }, { name: 'isPaid', label: 'Paid leave', type: 'checkbox' }, { name: 'carryForward', label: 'Carry forward', type: 'checkbox' }, { name: 'isActive', label: 'Active', type: 'checkbox' }],
    defaults: { isPaid: true, annualQuota: 12 },
    columns: [{ key: 'code', label: 'Code' }, { key: 'name', label: 'Name' }, { key: 'annualQuota', label: 'Quota' }, { key: 'isPaid', label: 'Paid', render: (r) => r.isPaid ? 'Paid' : 'Unpaid (LOP)' }, activeColumn],
  },
  'salary-structures': {
    resource: 'salary-structures', module: 'payroll', title: 'Salary structures', singular: 'Salary structure', modalSize: 'xl', subtitle: 'Monthly CTC components and statutory settings per employee (latest effective structure is used)',
    fields: [{ name: 'employeeId', label: 'Employee', type: 'entity', resource: '/employees', labelKey: 'fullName', required: true, col: 8 }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true, col: 4 },
      { name: 'basic', label: 'Basic', type: 'number', min: 0, required: true, col: 3, section: 'Monthly earnings' }, { name: 'hra', label: 'HRA', type: 'number', min: 0, col: 3 }, { name: 'specialAllowance', label: 'Special allowance', type: 'number', min: 0, col: 3 }, { name: 'otherAllowance', label: 'Other allowance', type: 'number', min: 0, col: 3 },
      { name: 'pfApplicable', label: 'PF applicable (12%, wage ceiling ₹15,000)', type: 'checkbox', col: 6, section: 'Deductions' }, { name: 'esiApplicable', label: 'ESI applicable (gross ≤ ₹21,000)', type: 'checkbox', col: 6 },
      { name: 'professionalTax', label: 'Professional tax / month', type: 'number', min: 0, col: 4 }, { name: 'tdsMonthly', label: 'TDS / month', type: 'number', min: 0, col: 4 }, { name: 'otherDeduction', label: 'Other deduction', type: 'number', min: 0, col: 4 },
      { name: 'pan', label: 'PAN', col: 3, section: 'Statutory & bank' }, { name: 'uan', label: 'UAN', col: 3 }, { name: 'esiNumber', label: 'ESI no.', col: 3 }, { name: 'bankAccountNo', label: 'Bank A/c', col: 3 }, { name: 'ifsc', label: 'IFSC', col: 3 }, { name: 'isActive', label: 'Active', type: 'checkbox' }],
    defaults: { effectiveFrom: new Date().toISOString(), pfApplicable: true, esiApplicable: true, professionalTax: 200, basic: 0, hra: 0, specialAllowance: 0, otherAllowance: 0 },
    columns: [{ key: 'employee', label: 'Employee', render: (r) => r.employee?.fullName }, { key: 'effectiveFrom', label: 'From', render: (r) => fmtDate(r.effectiveFrom) },
      { key: 'basic', label: 'Basic', render: (r) => fmtMoney(r.basic) }, { key: 'gross', label: 'Gross / month', render: (r) => fmtMoney(r.basic + r.hra + r.specialAllowance + r.otherAllowance) },
      { key: 'pf', label: 'PF / ESI', render: (r) => `${r.pfApplicable ? 'PF' : '–'} / ${r.esiApplicable ? 'ESI' : '–'}` }, activeColumn],
  },
}

export const ACCOUNT_FIELDS: FieldDef[] = [
  { name: 'code', label: 'Code', required: true, col: 4 }, { name: 'name', label: 'Account name', required: true, col: 8 },
  { name: 'accountType', label: 'Type', type: 'select', required: true, options: opts(['Asset', 'Liability', 'Equity', 'Income', 'Expense']), col: 4 },
  { name: 'parentId', label: 'Parent group', type: 'entity', resource: 'accounts', params: { isGroup: true }, required: true, col: 8 },
  { name: 'isGroup', label: 'This is a group (no postings)', type: 'checkbox', col: 4 }, { name: 'isBank', label: 'Bank account', type: 'checkbox', col: 4 }, { name: 'isCash', label: 'Cash account', type: 'checkbox', col: 4 },
  { name: 'openingBalance', label: 'Opening balance (+ debit / − credit)', type: 'number', col: 4 }, { name: 'bankName', label: 'Bank name', col: 4 }, { name: 'bankAccountNo', label: 'Bank account no.', col: 4 },
  { name: 'ifsc', label: 'IFSC', col: 4 }, { name: 'description', label: 'Description', col: 8 }, { name: 'isActive', label: 'Active', type: 'checkbox' },
]

export async function runAction(fn: () => Promise<any>, message: string, after?: () => void) {
  try { const r = await fn(); toast.success(message); after?.(); return r } catch (e) { applyServerErrors(e) }
}

export const apiPost = api.post
