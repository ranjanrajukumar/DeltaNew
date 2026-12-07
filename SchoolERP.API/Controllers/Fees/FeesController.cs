using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using SchoolERP.API.Extensions;
using SchoolERP.API.Filters;
using SchoolERP.Application.Common.Exceptions;
using SchoolERP.Application.Common.Interfaces;
using SchoolERP.Application.Interfaces.Services;
using SchoolERP.Contracts.DTOs.Fees;

namespace SchoolERP.API.Controllers;

/// <summary>/api/fees: fee charges, payments, receipts, refunds, discounts/fines and late fines (finance/fees.routes.js; admin and accountant).</summary>
[ApiController]
[Route("api/fees")]
[RequireRole("admin", "accountant")]
public sealed class FeesController(IFeesService fees, ICurrentUser user) : ControllerBase
{
    /// <summary>?studentId=&amp;classId=&amp;status=paid|partial|overdue|unpaid : fee charges with balance and status.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? studentId, [FromQuery] string? classId, [FromQuery] string? status, CancellationToken ct) =>
        Ok(await fees.ListAsync(QueryValue.Id(studentId), QueryValue.Id(classId), status, ct));

    /// <summary>{ studentId, title, amount, dueDate? } : a one-off fee charge for a student.</summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await fees.CreateAsync(request.OrEmpty(), ct) });

    /// <summary>{ classId, structureId? } : bills the class's fee structure to every active student.</summary>
    [HttpPost("generate")]
    public async Task<IActionResult> Generate([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeGenerateRequestDto? request, CancellationToken ct) =>
        Ok(await fees.GenerateForClassAsync(request.OrEmpty(), ct));

    /// <summary>?studentId= : payment history with refunded and refundable amounts.</summary>
    [HttpGet("payments")]
    public async Task<IActionResult> PaymentHistory([FromQuery] string? studentId, CancellationToken ct) =>
        Ok(await fees.PaymentHistoryAsync(QueryValue.Id(studentId), ct));

    /// <summary>{ amount, reason } : refunds part or all of a payment.</summary>
    [HttpPost("payments/{paymentId:int}/refund")]
    public async Task<IActionResult> Refund(int paymentId, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeRefundRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await fees.RefundAsync(paymentId, request.OrEmpty(), user.Id, ct) });

    /// <summary>{ amount } : a flat late fee on every overdue fee not yet charged one.</summary>
    [HttpPost("late-fines")]
    public async Task<IActionResult> LateFines([FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeLateFinesRequestDto? request, CancellationToken ct) =>
        Ok(await fees.ApplyLateFinesAsync(request.OrEmpty(), user.Id, ct));

    /// <summary>?feeId= : discounts and fines, newest first.</summary>
    [HttpGet("adjustments")]
    public async Task<IActionResult> Adjustments([FromQuery] string? feeId, CancellationToken ct) =>
        Ok(await fees.AdjustmentsAsync(QueryValue.Id(feeId), ct));

    /// <summary>{ kind: discount|fine, amount, reason }</summary>
    [HttpPost("{id:int}/adjustments")]
    public async Task<IActionResult> Adjust(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeAdjustmentRequestDto? request, CancellationToken ct) =>
        StatusCode(201, new { id = await fees.AdjustAsync(id, request.OrEmpty(), user.Id, ct) });

    /// <summary>Everything a printed receipt needs.</summary>
    [HttpGet("receipts/{paymentId:int}")]
    public async Task<IActionResult> Receipt(int paymentId, CancellationToken ct) =>
        Ok(await fees.ReceiptAsync(paymentId, ct) ?? throw HttpException.NotFound("Receipt not found"));

    /// <summary>{ title?, amount?, dueDate? } : the student never changes; the amount only while nothing is paid.</summary>
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeeRequestDto? request, CancellationToken ct) =>
        await fees.UpdateAsync(id, request.OrEmpty(), ct) ? Ok(new { ok = true }) : throw HttpException.NotFound("Fee not found");

    /// <summary>Only a fee with no payment history can be deleted.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await fees.DeleteAsync(id, ct) ? Ok(new { ok = true }) : throw HttpException.NotFound("Fee not found");

    /// <summary>Payments recorded against one fee charge.</summary>
    [HttpGet("{id:int}/payments")]
    public async Task<IActionResult> Payments(int id, CancellationToken ct) => Ok(await fees.PaymentsOfFeeAsync(id, ct));

    /// <summary>{ amount, method, paidOn? } : records a payment; returns { id, receiptNo }.</summary>
    [HttpPost("{id:int}/payments")]
    public async Task<IActionResult> Pay(int id, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] FeePaymentRequestDto? request, CancellationToken ct)
    {
        var payment = await fees.RecordPaymentAsync(id, request.OrEmpty(), user.Id, ct);
        return StatusCode(201, new { id = payment.Id, receiptNo = payment.ReceiptNo });
    }
}
