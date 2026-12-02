namespace Clinical.Audit.Contracts;

public interface IAccessDeniedRecorder
{
    Task RecordAsync(AccessDeniedEntry entry, CancellationToken cancellationToken);
}
