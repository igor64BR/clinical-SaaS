using Microsoft.AspNetCore.Http;

namespace Clinical.Payments;

/// <summary>Shared problem responses. Bodies carry a stable machine code and never personal data.</summary>
internal static class PaymentResults
{
    public static IResult Unprocessable(string code, string field, string message) =>
        Results.ValidationProblem(
            new Dictionary<string, string[]> { [field] = [message] },
            statusCode: StatusCodes.Status422UnprocessableEntity,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    public static IResult Invalid(string field, string message) =>
        Results.ValidationProblem(new Dictionary<string, string[]> { [field] = [message] });
}
