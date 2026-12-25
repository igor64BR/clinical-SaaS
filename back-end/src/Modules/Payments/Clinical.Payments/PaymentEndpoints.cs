using Clinical.Identity.Contracts;
using Clinical.Notifications.Contracts;
using Clinical.Patients.Contracts;
using Clinical.Payments.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace Clinical.Payments;

public static class PaymentEndpoints
{
    public const int MaxLedgerDays = 31;
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 100;
    private const int MaxPage = 100_000;
    private const long MaxAmountCents = 10_000_000_00;

    public static IEndpointRouteBuilder MapPaymentEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/payments").WithTags("Payments");

        group.MapGet("/appointments/{appointmentId:guid}", GetChargeAsync)
            .RequirePermission(Permissions.PaymentsRead)
            .Produces<ChargeResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/appointments/{appointmentId:guid}/payments", RegisterPaymentAsync)
            .RequirePermission(Permissions.PaymentsWrite)
            .Produces<ChargeResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapPost("/payments/{paymentId:guid}/refunds", RefundAsync)
            .RequirePermission(Permissions.PaymentsWrite)
            .Produces<ChargeResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesValidationProblem(StatusCodes.Status422UnprocessableEntity);

        group.MapGet("/ledger", LedgerAsync)
            .RequirePermission(Permissions.PaymentsRead)
            .Produces<LedgerResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/refunds/pending", PendingRefundsAsync)
            .RequirePermission(Permissions.PaymentsRead)
            .Produces<PendingRefundsResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/refunds/pending/count", PendingRefundCountAsync)
            .RequirePermission(Permissions.PaymentsRead)
            .Produces<PendingRefundCountResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return routes;
    }

    private static async Task<IResult> GetChargeAsync(Guid appointmentId, ChargeService charges, CancellationToken cancellationToken)
    {
        if (charges.Scope is not { } scope || await charges.FindAppointmentAsync(scope, appointmentId, cancellationToken) is not { } appointment)
        {
            return Results.NotFound();
        }

        return await charges.GetOrCreateAsync(scope, appointment, cancellationToken) is { } charge
            ? Results.Ok(await charges.ToResponseAsync(scope.TenantId, charge, cancellationToken))
            : PaymentResults.Unprocessable("service_unavailable", "appointment", "The service of this appointment has no active catalog entry.");
    }

    private static async Task<IResult> RegisterPaymentAsync(Guid appointmentId, RegisterPaymentRequest request, ChargeService charges, CancellationToken cancellationToken)
    {
        if (charges.Scope is not { } scope || await charges.FindAppointmentAsync(scope, appointmentId, cancellationToken) is not { } appointment)
        {
            return Results.NotFound();
        }

        if (Validate(request) is { } invalid)
        {
            return invalid;
        }

        if (appointment.IsCancelledOrExpired)
        {
            return PaymentResults.Unprocessable("appointment_not_payable", "appointment", "A cancelled or expired appointment cannot receive a new payment.");
        }

        if (await charges.GetOrCreateAsync(scope, appointment, cancellationToken) is not { } created)
        {
            return PaymentResults.Unprocessable("service_unavailable", "appointment", "The service of this appointment has no active catalog entry.");
        }

        _ = PaymentWire.TryParseMethod(request.Method, out var method);
        return await charges.InChargeLockAsync(created.Id, async charge =>
        {
            if (charge is null)
            {
                return Results.NotFound();
            }

            var error = charge.TryRegisterPayment(method, request.AmountCents, Clean(request.Note), Clean(request.ReceiptReference), scope.UserId, charges.Now(), out var payment);
            if (error == PaymentError.ExceedsBalance)
            {
                return PaymentResults.Unprocessable("exceeds_balance", "amountCents", "The amount is above the open balance of the charge.");
            }

            charges.AddNew(payment!);
            await charges.SaveAsync(cancellationToken);
            await charges.EnqueueReceiptAsync(charge, NotificationTypes.PaymentReceipt, payment!.Id, payment.AmountCents, payment.Method, cancellationToken);
            return Results.Created($"/api/payments/appointments/{appointmentId}", await charges.ToResponseAsync(scope.TenantId, charge, cancellationToken));
        }, cancellationToken);
    }

    private static async Task<IResult> RefundAsync(Guid paymentId, RefundRequest request, ChargeService charges, CancellationToken cancellationToken)
    {
        if (charges.Scope is not { } scope
            || await charges.FindPaymentAsync(paymentId, cancellationToken) is not { } found
            || await charges.FindChargeOfUnitAsync(scope, found.ChargeId, cancellationToken) is not { } owner)
        {
            return Results.NotFound();
        }

        if (request.AmountCents <= 0 || request.AmountCents > MaxAmountCents)
        {
            return PaymentResults.Unprocessable("invalid_amount", "amountCents", "The amount must be positive.");
        }

        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Trim().Length > PaymentsDbContext.MaxReasonLength)
        {
            return PaymentResults.Unprocessable("invalid_reason", "reason", $"A reason of up to {PaymentsDbContext.MaxReasonLength} characters is required.");
        }

        return await charges.InChargeLockAsync(owner.Id, async charge =>
        {
            var payment = charge?.Payments.FirstOrDefault(entity => entity.Id == paymentId);
            if (charge is null || payment is null)
            {
                return Results.NotFound();
            }

            var error = payment.TryRefund(request.AmountCents, request.Reason, scope.UserId, charges.Now(), out var refund);
            if (error == RefundError.ExceedsPaid)
            {
                return PaymentResults.Unprocessable("exceeds_paid", "amountCents", "The amount is above what is left to refund on this payment.");
            }

            charges.AddNew(refund!);
            await charges.SaveAsync(cancellationToken);
            await charges.EnqueueReceiptAsync(charge, NotificationTypes.RefundReceipt, refund!.Id, refund.AmountCents, payment.Method, cancellationToken);
            return Results.Created($"/api/payments/appointments/{charge.AppointmentId}", await charges.ToResponseAsync(scope.TenantId, charge, cancellationToken));
        }, cancellationToken);
    }

    private static async Task<IResult> LedgerAsync(
        Guid unitId,
        DateTimeOffset from,
        DateTimeOffset to,
        int? page,
        int? pageSize,
        ChargeService charges,
        CancellationToken cancellationToken)
    {
        if (from.Year is < 2000 or > 2100 || to.Year is < 2000 or > 2100 || to <= from || to - from > TimeSpan.FromDays(MaxLedgerDays))
        {
            return PaymentResults.Invalid("to", $"Window must be ordered and at most {MaxLedgerDays} days.");
        }

        if (charges.Scope is not { } scope || scope.UnitId != unitId)
        {
            return Results.NotFound();
        }

        var size = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
        var number = Math.Clamp(page ?? 1, 1, MaxPage);
        return Results.Ok(await charges.LedgerAsync(scope, from.ToUniversalTime(), to.ToUniversalTime(), number, size, cancellationToken));
    }

    private static async Task<IResult> PendingRefundsAsync(Guid unitId, ChargeService charges, PendingRefundService pending, CancellationToken cancellationToken)
    {
        if (charges.Scope is not { } scope || scope.UnitId != unitId)
        {
            return Results.NotFound();
        }

        var items = await pending.ListAsync(scope, cancellationToken);
        return Results.Ok(new PendingRefundsResponse(items.Count, items.Sum(item => item.DueCents), items));
    }

    private static async Task<IResult> PendingRefundCountAsync(Guid unitId, ChargeService charges, PendingRefundService pending, CancellationToken cancellationToken)
    {
        if (charges.Scope is not { } scope || scope.UnitId != unitId)
        {
            return Results.NotFound();
        }

        return Results.Ok(new PendingRefundCountResponse((await pending.ListAsync(scope, cancellationToken)).Count));
    }

    private static IResult? Validate(RegisterPaymentRequest request)
    {
        if (!PaymentWire.TryParseMethod(request.Method, out _))
        {
            return PaymentResults.Unprocessable("invalid_method", "method", "Unknown payment method.");
        }

        if (request.AmountCents <= 0 || request.AmountCents > MaxAmountCents)
        {
            return PaymentResults.Unprocessable("invalid_amount", "amountCents", "The amount must be positive.");
        }

        if (request.Note?.Trim().Length > PaymentsDbContext.MaxNoteLength)
        {
            return PaymentResults.Unprocessable("invalid_note", "note", $"The note has at most {PaymentsDbContext.MaxNoteLength} characters.");
        }

        return request.ReceiptReference?.Trim().Length > PaymentsDbContext.MaxReferenceLength
            ? PaymentResults.Unprocessable("invalid_reference", "receiptReference", $"The receipt reference has at most {PaymentsDbContext.MaxReferenceLength} characters.")
            : null;
    }

    private static string? Clean(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
