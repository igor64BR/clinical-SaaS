using Clinical.Audit.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Clinical.Audit;

/// <summary>
/// Records every authenticated call to <c>/api/platform/*</c>, including the ones authorization refuses (403).
/// Runs around the authorization middleware so the outcome is known. The endpoint hands over target and reason.
/// Fail-closed (LGPD): the response is held in memory until the audit row is stored. If the write fails, the caller
/// gets a 500 and none of the held data leaves the server.
/// Writes record their own audit row inside the write transaction (<see cref="PlatformAuditItems.RecordWriteAsync"/>),
/// so a failed audit rolls the change back; the middleware then skips the success row.
/// Buffering keeps the whole body in memory: platform endpoints must return small JSON only. Never stream, serve
/// files or exports under <c>/api/platform</c>; the guard below fails such responses past <see cref="MaxBufferedBytes"/>.
/// </summary>
internal sealed partial class PlatformAccessMiddleware(RequestDelegate next, ILogger<PlatformAccessMiddleware> logger)
{
    /// <summary>Upper bound of a buffered platform response. Larger bodies are a design error (paginate instead).</summary>
    internal const int MaxBufferedBytes = 1024 * 1024;

    public async Task InvokeAsync(HttpContext context, IPlatformAccessRecorder recorder)
    {
        if (!context.Request.Path.StartsWithSegments(PlatformAuditItems.PathPrefix) || context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var original = context.Features.Get<IHttpResponseBodyFeature>()!;
        var buffer = new CappedBuffer(MaxBufferedBytes);
        context.Features.Set<IHttpResponseBodyFeature>(new StreamResponseBodyFeature(buffer));
        try
        {
            try
            {
                await next(context);
            }
            catch
            {
                await TryRecordAsync(context, recorder, StatusCodes.Status500InternalServerError);
                throw;
            }

            var recorded = context.IsAuditRecorded() && context.Response.StatusCode is >= 200 and < 300;
            if (buffer.Overflowed)
            {
                // The write (if any) already committed with its own row; only unrecorded calls get the error row.
                LogResponseTooLarge(MaxBufferedBytes);
                if (!recorded)
                {
                    await TryRecordAsync(context, recorder, StatusCodes.Status500InternalServerError);
                }

                await WriteFailureAsync(context, original, "Response too large for an audited platform call", MayHaveApplied(context));
                return;
            }

            if (!recorded && !await TryRecordAsync(context, recorder, context.Response.StatusCode))
            {
                await WriteFailureAsync(context, original, "Request could not be audited", MayHaveApplied(context));
                return;
            }

            context.Features.Set(original);
            buffer.Position = 0;
            await buffer.CopyToAsync(context.Response.Body, context.RequestAborted);
        }
        finally
        {
            context.Features.Set(original);
        }
    }

    /// <summary>An unsafe method may have changed state before the failure: say so instead of implying nothing happened.</summary>
    private static string? MayHaveApplied(HttpContext context) =>
        HttpMethods.IsGet(context.Request.Method) || HttpMethods.IsHead(context.Request.Method) || HttpMethods.IsOptions(context.Request.Method)
            ? null
            : "The operation may have been applied. Check the current state before retrying.";

    private static async Task WriteFailureAsync(HttpContext context, IHttpResponseBodyFeature original, string title, string? detail)
    {
        context.Features.Set(original);
        // Drop only endpoint payload headers; keep pipeline headers (CORS, security).
        context.Response.Headers.ContentLength = null;
        context.Response.Headers.ContentType = default;
        context.Response.Headers.Location = default;
        context.Response.Headers.ETag = default;
        context.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await context.Response.WriteAsJsonAsync(
            new ProblemDetails { Status = StatusCodes.Status500InternalServerError, Title = title, Detail = detail },
            context.RequestAborted);
    }

    private async Task<bool> TryRecordAsync(HttpContext context, IPlatformAccessRecorder recorder, int status)
    {
        try
        {
            await RecordAsync(context, recorder, status);
            return true;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogAuditFailed(exception);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Platform access audit could not be stored; request failed closed")]
    private partial void LogAuditFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Error, Message = "Platform response exceeds the {Limit} byte audit buffer; request failed closed")]
    private partial void LogResponseTooLarge(int limit);

    /// <summary>Memory buffer that stops growing at the limit: excess bytes are dropped and the overflow is flagged.</summary>
    internal sealed class CappedBuffer(int limit) : MemoryStream
    {
        public bool Overflowed { get; private set; }

        // Every overload funnels here; the base span overload of a derived MemoryStream calls back into this one.
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (Overflowed || Length + count > limit)
            {
                Overflowed = true;
                return;
            }

            base.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            if (Overflowed || Length + buffer.Length > limit)
            {
                Overflowed = true;
                return;
            }

            base.Write(buffer.ToArray(), 0, buffer.Length);
        }

        public override void WriteByte(byte value) => Write([value]);

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            Write(buffer, offset, count);
            return Task.CompletedTask;
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Write(buffer.Span);
            return ValueTask.CompletedTask;
        }
    }

    private static Task RecordAsync(HttpContext context, IPlatformAccessRecorder recorder, int status) =>
        recorder.RecordAsync(PlatformAuditItems.BuildEntry(context, status), CancellationToken.None);
}

public static class PlatformAccessApplicationBuilderExtensions
{
    /// <summary>Place after authentication and before authorization.</summary>
    public static IApplicationBuilder UsePlatformAccessAudit(this IApplicationBuilder app) => app.UseMiddleware<PlatformAccessMiddleware>();
}
