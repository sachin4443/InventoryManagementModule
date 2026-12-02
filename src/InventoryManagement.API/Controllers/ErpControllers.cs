using System.Text.Json;
using InventoryManagement.API.Infrastructure;
using InventoryManagement.Application.Abstractions;
using InventoryManagement.Application.Services;
using InventoryManagement.Domain.Entities;
using InventoryManagement.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.API.Controllers;

public record ReasonBody(string Reason);

[ApiController, Authorize]
[Route("api/v1/licence-seats")]
public class LicenceSeatsController(LicenceSeatService seats) : ControllerBase
{
    [HttpGet] public Task<object> Get(CancellationToken ct) => seats.GetAsync(ct);
    [HttpPut] public async Task<IActionResult> Set(LicenceSeatService.SeatAssignment input, CancellationToken ct) { await seats.SetAsync(input, ct); return Ok(); }
}

[ApiController, Authorize]
[Route("api/v1/gst")]
public class GstController(GstComplianceService gst) : ControllerBase
{
    [HttpGet("settings")] public Task<object> Settings(CancellationToken ct) => gst.GetSettingsAsync(ct);
    [HttpPut("settings")] public async Task<IActionResult> SaveSettings(JsonElement body, CancellationToken ct) { await gst.SaveSettingsAsync(body, ct); return Ok(); }
    [HttpPost("settings/test")] public Task<object> Test(CancellationToken ct) => gst.TestAsync(ct);
    [HttpGet("dashboard")] public Task<object> Dashboard(CancellationToken ct) => gst.DashboardAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("{type}/{id:guid}")] public Task<object> Status(string type, Guid id, CancellationToken ct) => gst.StatusAsync(type, id, ct);

    /// <summary>Downloads the NIC e-invoice JSON (for manual upload on the IRP / offline tool).</summary>
    [HttpGet("{type}/{id:guid}/einvoice-json")]
    public async Task<IActionResult> EInvoiceJson(string type, Guid id, CancellationToken ct)
    {
        var (payload, errors) = await gst.BuildEInvoiceAsync(type, id, ct);
        if (errors.Count > 0) return BadRequest(new { message = "E-invoice data is incomplete.", errors });
        return File(System.Text.Encoding.UTF8.GetBytes(payload.ToJsonString(new JsonSerializerOptions { WriteIndented = true })), "application/json", $"einvoice-{id:N}.json");
    }
    [HttpPost("{type}/{id:guid}/irn")] public Task<object> GenerateIrn(string type, Guid id, CancellationToken ct) => gst.GenerateIrnAsync(type, id, ct);
    [HttpPost("{type}/{id:guid}/irn/manual")] public Task<object> RecordIrn(string type, Guid id, GstComplianceService.ManualIrnInput input, CancellationToken ct) => gst.RecordIrnAsync(type, id, input, ct);
    [HttpPost("{type}/{id:guid}/irn/cancel")] public Task<object> CancelIrn(string type, Guid id, ReasonBody body, CancellationToken ct) => gst.CancelIrnAsync(type, id, body.Reason, ct);

    [HttpPost("{type}/{id:guid}/ewaybill-json")]
    public async Task<IActionResult> EwayJson(string type, Guid id, GstComplianceService.EwbInput input, CancellationToken ct)
    {
        var (payload, errors) = await gst.BuildEwayAsync(type, id, input, ct);
        if (errors.Count > 0) return BadRequest(new { message = "E-way bill data is incomplete.", errors });
        return File(System.Text.Encoding.UTF8.GetBytes(payload.ToJsonString(new JsonSerializerOptions { WriteIndented = true })), "application/json", $"ewaybill-{id:N}.json");
    }
    [HttpPost("{type}/{id:guid}/ewaybill")] public Task<object> GenerateEwb(string type, Guid id, GstComplianceService.EwbInput input, CancellationToken ct) => gst.GenerateEwbAsync(type, id, input, ct);
    [HttpPost("{type}/{id:guid}/ewaybill/manual")] public Task<object> RecordEwb(string type, Guid id, GstComplianceService.ManualEwbInput input, CancellationToken ct) => gst.RecordEwbAsync(type, id, input, ct);
    [HttpPost("{type}/{id:guid}/ewaybill/vehicle")] public Task<object> Vehicle(string type, Guid id, GstComplianceService.VehicleInput input, CancellationToken ct) => gst.UpdateVehicleAsync(type, id, input, ct);
    [HttpPost("{type}/{id:guid}/ewaybill/cancel")] public Task<object> CancelEwb(string type, Guid id, ReasonBody body, CancellationToken ct) => gst.CancelEwbAsync(type, id, body.Reason, ct);
}

[ApiController, Authorize]
[Route("api/v1/subcontracting")]
public class SubcontractingController(SubcontractService service) : ControllerBase
{
    [HttpGet] public Task<object> List(CancellationToken ct) => service.ListAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("{id:guid}")] public Task<object> Get(Guid id, CancellationToken ct) => service.GetAsync(id, ct);
    [HttpPost] public Task<SubcontractOrder> Create(SubcontractService.OrderInput input, CancellationToken ct) => service.CreateAsync(input, ct);
    [HttpPost("{id:guid}/dispatch")] public Task<object> Dispatch(Guid id, SubcontractService.DispatchInput input, CancellationToken ct) => service.DispatchAsync(id, input, ct);
    [HttpPost("{id:guid}/receive")] public Task<object> Receive(Guid id, SubcontractService.ReceiptInput input, CancellationToken ct) => service.ReceiveAsync(id, input, ct);
    [HttpPost("{id:guid}/return")] public Task<object> Return(Guid id, SubcontractService.DispatchInput input, CancellationToken ct) => service.ReturnAsync(id, input, ct);
    [HttpPost("{id:guid}/invoice")] public Task<object> Invoice(Guid id, CancellationToken ct) => service.CreateServiceInvoiceAsync(id, ct);
    [HttpPost("{id:guid}/cancel")] public Task<object> Cancel(Guid id, CancellationToken ct) => service.CancelAsync(id, ct);
    [HttpGet("challans/{movementId:guid}/pdf")]
    public async Task<IActionResult> Challan(Guid movementId, CancellationToken ct) { var (c, n) = await service.ChallanPdfAsync(movementId, ct); return File(c, "application/pdf", n); }
}

[ApiController, Authorize]
[Route("api/v1/manufacturing")]
public class ManufacturingPlanningController(ManufacturingPlanningService service) : ControllerBase
{
    [HttpGet("boms/{bomId:guid}/operations")] public Task<object> Operations(Guid bomId, CancellationToken ct) => service.BomOperationsAsync(bomId, ct);
    [HttpPut("boms/{bomId:guid}/operations")] public Task<object> SaveOperations(Guid bomId, List<ManufacturingPlanningService.OperationInput> input, CancellationToken ct) => service.SaveBomOperationsAsync(bomId, input, ct);
    [HttpPost("operations/{id:guid}/progress")] public Task<object> Progress(Guid id, ManufacturingPlanningService.OperationProgress input, CancellationToken ct) => service.ProgressOperationAsync(id, input, ct);
    [HttpGet("work-centre-load")] public Task<object> Load(CancellationToken ct) => service.WorkCentreLoadAsync(ct);
    [HttpGet("mrp")] public Task<List<ManufacturingPlanningService.MrpLine>> Mrp(CancellationToken ct) => service.RunMrpAsync(ct);
    [HttpPost("mrp/apply")] public Task<object> Apply(ManufacturingPlanningService.MrpApplyInput input, CancellationToken ct) => service.ApplyMrpAsync(input, ct);
}

[ApiController, Authorize]
[Route("api/v1/finance")]
public class FinanceController(FinanceService finance, IExportService exporter) : ControllerBase
{
    [HttpGet("accounts")] public Task<object> Accounts(CancellationToken ct) => finance.AccountsTreeAsync(ct);
    [HttpGet("vouchers")] public Task<object> Vouchers(CancellationToken ct) => finance.ListVouchersAsync(QueryBuilder.FromRequest(Request), ct);
    [HttpGet("vouchers/{id:guid}")] public Task<object> Voucher(Guid id, CancellationToken ct) => finance.GetVoucherAsync(id, ct);
    [HttpPost("vouchers")] public async Task<object> Create(VoucherInput input, CancellationToken ct) { var v = await finance.CreateVoucherAsync(input, ct); return new { v.Id, v.Number }; }
    [HttpPost("vouchers/{id:guid}/reverse")] public Task<object> Reverse(Guid id, ReasonBody body, CancellationToken ct) => finance.ReverseVoucherAsync(id, body.Reason, ct);
    [HttpGet("settings")] public Task<object> Settings(CancellationToken ct) => finance.GetSettingsAsync(ct);
    [HttpPut("settings")] public async Task<IActionResult> SaveSettings(FinanceService.SettingsInput input, CancellationToken ct) { await finance.SaveSettingsAsync(input, ct); return Ok(); }
    [HttpGet("bank/{accountId:guid}")]
    public Task<object> Bank(Guid accountId, [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] bool unclearedOnly, CancellationToken ct) => finance.BankLinesAsync(accountId, from, to, unclearedOnly, ct);
    [HttpPost("bank/clear")] public Task<object> Clear(FinanceService.ClearInput input, CancellationToken ct) => finance.ClearAsync(input, ct);

    public class StatementForm { public IFormFile? File { get; set; } }
    [HttpPost("bank/{accountId:guid}/statement"), Consumes("multipart/form-data")]
    public async Task<object> Statement(Guid accountId, [FromForm] StatementForm form, CancellationToken ct)
    {
        if (form.File is null) return BadRequest(new { message = "Upload a CSV / Excel bank statement." });
        await using var stream = form.File.OpenReadStream();
        var rows = exporter.ReadTable(stream, form.File.FileName);
        return await finance.ImportStatementAsync(accountId, rows, ct);
    }
}

[ApiController, Authorize]
[Route("api/v1/crm")]
public class CrmController(CrmService crm) : ControllerBase
{
    [HttpGet("pipeline")] public Task<object> Pipeline(CancellationToken ct) => crm.PipelineAsync(ct);
    [HttpPost("leads/{id:guid}/status")] public Task<object> LeadStatus(Guid id, CrmService.LeadStatusInput input, CancellationToken ct) => crm.SetLeadStatusAsync(id, input, ct);
    [HttpPost("leads/{id:guid}/convert")] public Task<object> Convert(Guid id, CrmService.ConvertInput input, CancellationToken ct) => crm.ConvertLeadAsync(id, input, ct);
    [HttpPost("opportunities/{id:guid}/stage")] public Task<object> Stage(Guid id, CrmService.StageInput input, CancellationToken ct) => crm.SetStageAsync(id, input, ct);
    [HttpPost("opportunities/{id:guid}/quotation")] public Task<object> Quotation(Guid id, List<LineInput> lines, CancellationToken ct) => crm.CreateQuotationAsync(id, lines, ct);
    [HttpGet("activities/{entityType}/{entityId:guid}")] public Task<object> Activities(string entityType, Guid entityId, CancellationToken ct) => crm.ActivitiesForAsync(entityType, entityId, ct);
}

[ApiController, Authorize]
[Route("api/v1/hr")]
public class HrController(HrService hr) : ControllerBase
{
    [HttpGet("me")] public Task<object> Me(CancellationToken ct) => hr.MeAsync(ct);
    [HttpPost("me/check")] public Task<object> Check(CancellationToken ct) => hr.CheckInOutAsync(ct);
    [HttpGet("me/leaves")] public Task<object> MyLeaves(CancellationToken ct) => hr.ListLeavesAsync(QueryBuilder.FromRequest(Request), true, ct);
    [HttpGet("leaves")] public Task<object> Leaves(CancellationToken ct) => hr.ListLeavesAsync(QueryBuilder.FromRequest(Request), false, ct);
    [HttpGet("leaves/balance/{employeeId:guid}")] public async Task<object> Balance(Guid employeeId, [FromQuery] int? year, CancellationToken ct) => await hr.BalancesAsync(employeeId, year ?? DateTime.UtcNow.Year, ct);
    [HttpPost("leaves")] public async Task<object> Apply(HrService.LeaveInput input, CancellationToken ct) { var l = await hr.ApplyLeaveAsync(input, ct); return new { l.Id, l.Number, l.Days, l.Status }; }
    [HttpPost("leaves/{id:guid}/decide")] public Task<object> Decide(Guid id, HrService.DecisionInput input, CancellationToken ct) => hr.DecideLeaveAsync(id, input, ct);
    [HttpPost("leaves/{id:guid}/cancel")] public Task<object> CancelLeave(Guid id, CancellationToken ct) => hr.CancelLeaveAsync(id, ct);
    [HttpGet("attendance")] public Task<object> Register([FromQuery] int year, [FromQuery] int month, [FromQuery] Guid? employeeId, CancellationToken ct) => hr.RegisterAsync(year, month, employeeId, ct);
    [HttpPost("attendance")] public Task<object> Mark(HrService.MarkInput input, CancellationToken ct) => hr.MarkAsync(input, ct);
    [HttpGet("payroll")] public Task<object> Runs(CancellationToken ct) => hr.ListRunsAsync(ct);
    [HttpGet("payroll/{id:guid}")] public Task<object> Run(Guid id, CancellationToken ct) => hr.GetRunAsync(id, ct);
    [HttpPost("payroll")] public Task<object> Process(HrService.PayrollInput input, CancellationToken ct) => hr.ProcessAsync(input, ct);
    [HttpPost("payroll/{id:guid}/post")] public Task<object> Post(Guid id, CancellationToken ct) => hr.PostAsync(id, ct);
    public record PayInput(Guid? BankAccountId);
    [HttpPost("payroll/{id:guid}/pay")] public Task<object> Pay(Guid id, PayInput input, CancellationToken ct) => hr.MarkPaidAsync(id, input.BankAccountId, ct);
    [HttpGet("payslips/{id:guid}/pdf")]
    public async Task<IActionResult> Payslip(Guid id, CancellationToken ct) { var (c, n) = await hr.PayslipPdfAsync(id, ct); return File(c, "application/pdf", n); }
}
