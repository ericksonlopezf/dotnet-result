// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.Result.EntityFrameworkCore;

/// <summary>
/// Defines canonical, well-known domain error codes for Entity Framework Core persistence operations.
/// </summary>
public static class EntityFrameworkErrorCodes
{
    /// <summary>
    /// Represents the error code emitted when an optimistic concurrency conflict occurs during database updates.
    /// </summary>
    public const string ConcurrencyConflict = "Database.ConcurrencyConflict";

    /// <summary>
    /// Represents the error code emitted when a generic database update constraint or execution failure occurs.
    /// </summary>
    public const string UpdateFailed = "Database.UpdateFailed";

    /// <summary>
    /// Represents the error code emitted when an expected entity does not exist in the database.
    /// </summary>
    public const string EntityNotFound = "Database.EntityNotFound";

    /// <summary>
    /// Represents the error code emitted when a single entity was expected but multiple matching records were found.
    /// </summary>
    public const string MultipleEntitiesFound = "Database.MultipleEntitiesFound";

    /// <summary>
    /// Represents the error code emitted when a database operation times out.
    /// </summary>
    public const string Timeout = "Database.Timeout";

    /// <summary>
    /// Represents the error code emitted when a transient database provider failure occurs (such as connection drop or deadlock).
    /// </summary>
    public const string TransientFailure = "Database.TransientFailure";

    /// <summary>
    /// Represents the error code emitted when an unexpected database exception occurs.
    /// </summary>
    public const string Unexpected = "Database.Unexpected";
}
