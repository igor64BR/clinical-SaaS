using System.ComponentModel.DataAnnotations;
using System.Net.Mail;
using Clinical.Identity.Endpoints;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Clinical.Identity.Recovery;

public sealed record ForgotPasswordRequest([property: Required] string Email);

public sealed record ResetPasswordRequest([property: Required] string Token, [property: Required] string NewPassword);

internal static class PasswordRecoveryEndpoints
{
    public static IEndpointRouteBuilder MapPasswordRecoveryEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth/password").WithTags("Auth");

        group.MapPost("/forgot", ForgotAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthEndpointNames.ForgotLimit)
            .Produces(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        group.MapPost("/reset", ResetAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthEndpointNames.ResetLimit)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);

        return routes;
    }

    private static IResult ForgotAsync(ForgotPasswordRequest request, PasswordResetQueue queue, PasswordResetThrottle throttle)
    {
        var email = request.Email?.Trim();
        if (!IsEmail(email))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["Email is invalid."] });
        }

        // Same answer and same work for every valid address: the lookup, token and e-mail happen in the worker.
        if (throttle.TryAcquire(email!.ToUpperInvariant()))
        {
            queue.Enqueue(email);
        }

        return Results.Accepted();
    }

    private static async Task<IResult> ResetAsync(ResetPasswordRequest request, PasswordResetService service, CancellationToken cancellationToken)
    {
        var token = request.Token?.Trim();
        if (string.IsNullOrEmpty(token) || token.Length > 200 || string.IsNullOrEmpty(request.NewPassword) || request.NewPassword.Length > 256)
        {
            return InvalidLink();
        }

        var result = await service.ResetAsync(token, request.NewPassword, cancellationToken);
        return result.Outcome switch
        {
            ResetOutcome.Reset => Results.NoContent(),
            ResetOutcome.WeakPassword => Results.ValidationProblem(new Dictionary<string, string[]> { ["newPassword"] = [.. result.Errors] }),
            _ => InvalidLink(),
        };
    }

    private static IResult InvalidLink() =>
        Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid or expired link");

    private static bool IsEmail(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 256 && MailAddress.TryCreate(value, out var parsed) && parsed.Address == value;
}
