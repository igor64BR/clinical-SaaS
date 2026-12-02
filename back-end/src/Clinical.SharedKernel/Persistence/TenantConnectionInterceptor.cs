using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Clinical.SharedKernel.Persistence;

/// <summary>Sets <c>app.tenant_id</c> and <c>app.user_id</c> on every opened connection so Postgres RLS sees the current scope.</summary>
public sealed class TenantConnectionInterceptor(ITenantContext tenantContext) : DbConnectionInterceptor
{
    internal const string Sql =
        "SELECT set_config('app.tenant_id', @tenant_id, false), set_config('app.user_id', @user_id, false)";

    public override void ConnectionOpened(DbConnection connection, ConnectionEndEventData eventData)
    {
        using var command = CreateCommand(connection);
        command.ExecuteNonQuery();
    }

    public override async Task ConnectionOpenedAsync(
        DbConnection connection,
        ConnectionEndEventData eventData,
        CancellationToken cancellationToken = default)
    {
        await using var command = CreateCommand(connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private DbCommand CreateCommand(DbConnection connection)
    {
        var command = connection.CreateCommand();
        command.CommandText = Sql;
        AddParameter(command, "tenant_id", tenantContext.TenantId?.ToString() ?? string.Empty);
        AddParameter(command, "user_id", tenantContext.UserId?.ToString() ?? string.Empty);
        return command;
    }

    private static void AddParameter(DbCommand command, string name, string value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
