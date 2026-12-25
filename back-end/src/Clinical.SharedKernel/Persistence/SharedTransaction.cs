using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinical.SharedKernel.Persistence;

/// <summary>
/// Lets the context of one module join a transaction opened by another module, on the same connection, so a cross module
/// operation (for example the erasure of a patient) commits or rolls back as a whole. The connection already carries the
/// tenant settings of the scope, so RLS keeps applying.
/// </summary>
public static class SharedTransaction
{
    public static async Task JoinAsync(this DatabaseFacade database, DbTransaction transaction, CancellationToken cancellationToken)
    {
        if (database.CurrentTransaction?.GetDbTransaction() == transaction)
        {
            return;
        }

        database.SetDbConnection(transaction.Connection ?? throw new InvalidOperationException("The transaction has no connection."), contextOwnsConnection: false);
        await database.UseTransactionAsync(transaction, cancellationToken);
    }

    /// <summary>Stops using the shared transaction. The owner commits or rolls it back.</summary>
    public static async Task LeaveAsync(this DatabaseFacade database, CancellationToken cancellationToken) =>
        await database.UseTransactionAsync(null, cancellationToken);
}
