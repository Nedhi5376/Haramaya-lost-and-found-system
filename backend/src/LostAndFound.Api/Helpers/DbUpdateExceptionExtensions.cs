using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Helpers;

/// <summary>
/// Distinguishes real uniqueness conflicts from other database failures so services do not mask 500s as 409s.
/// </summary>
public static class DbUpdateExceptionExtensions
{
    public static bool IsUniqueConstraintViolation(this DbUpdateException exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
        {
            if (current is SqliteException sqlite && sqlite.SqliteErrorCode == 19 &&
                sqlite.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
                return true;

            if (current.Message.Contains("UNIQUE constraint failed", StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
