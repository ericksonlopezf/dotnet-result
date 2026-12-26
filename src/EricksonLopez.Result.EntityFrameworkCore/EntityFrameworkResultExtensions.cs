// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace EricksonLopez.Result.EntityFrameworkCore;

/// <summary>
/// Provides extension methods for Entity Framework Core <see cref="DbContext"/> and <see cref="IQueryable{T}"/>
/// enabling direct, exception-safe conversion of database operations into <see cref="Result{TValue}"/>.
/// </summary>
public static class EntityFrameworkResultExtensions
{
    /// <summary>
    /// Asynchronously saves all changes made in this context to the database, mapping common persistence
    /// exceptions to strongly-typed domain <see cref="Result{TValue}"/> failures.
    /// </summary>
    /// <param name="context">The database context instance.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
    /// <returns>
    /// A task representing the asynchronous save operation. The result contains the number of state entries
    /// written to the database on success, or a mapped domain <see cref="Error"/> on failure.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="context"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled during the database operation.</exception>
    public static async Task<Result<int>> SaveChangesAsyncToResult(
        this DbContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            int recordsWritten = await context.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return Result<int>.Success(recordsWritten);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<int>.Failure(
                Error.Conflict(EntityFrameworkErrorCodes.ConcurrencyConflict, "A database concurrency conflict occurred while saving changes.")
                    .WithRetryability(ErrorRetryability.Transient));
        }
        catch (DbUpdateException dbUpdateEx) when (dbUpdateEx.InnerException is DbException { IsTransient: true })
        {
            return Result<int>.Failure(
                Error.Unavailable(EntityFrameworkErrorCodes.TransientFailure, "A transient database failure occurred while saving changes.")
                    .WithRetryability(ErrorRetryability.Transient));
        }
        catch (DbUpdateException)
        {
            return Result<int>.Failure(
                Error.Failure(EntityFrameworkErrorCodes.UpdateFailed, "A database error occurred while saving changes."));
        }
        catch (DbException dbEx) when (dbEx.IsTransient)
        {
            return Result<int>.Failure(
                Error.Unavailable(EntityFrameworkErrorCodes.TransientFailure, "A transient database failure occurred while saving changes.")
                    .WithRetryability(ErrorRetryability.Transient));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (TimeoutException)
        {
            return Result<int>.Failure(
                Error.Unavailable(EntityFrameworkErrorCodes.Timeout, "The database operation timed out.")
                     .WithRetryability(ErrorRetryability.Transient));
        }
        catch (Exception ex) when (!IsFatalException(ex))
        {
            return Result<int>.Failure(
                Error.Unexpected(EntityFrameworkErrorCodes.Unexpected, "An unexpected database error occurred."));
        }
    }

    /// <summary>
    /// Asynchronously returns the first element of a sequence that satisfies a specified condition,
    /// or a domain <see cref="Result{TValue}"/> failure with the specified <paramref name="notFoundError"/> if no such element is found.
    /// </summary>
    /// <typeparam name="T">The type of the elements of <paramref name="source"/>.</typeparam>
    /// <param name="source">An <see cref="IQueryable{T}"/> to return an element from.</param>
    /// <param name="predicate">A function to test each element for a condition.</param>
    /// <param name="notFoundError">The error to return if no matching element is found.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
    /// <returns>A task that represents the asynchronous operation containing the matching entity or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/>, <paramref name="predicate"/>, or <paramref name="notFoundError"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled during query execution.</exception>
    public static async Task<Result<T>> FirstOrDefaultToResultAsync<T>(
        this IQueryable<T> source,
        Expression<Func<T, bool>> predicate,
        Error notFoundError,
        CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(notFoundError);

        try
        {
            T? entity = await source.FirstOrDefaultAsync(predicate, cancellationToken).ConfigureAwait(false);
            if (entity is null)
            {
                return Result<T>.Failure(notFoundError);
            }

            return Result<T>.Success(entity);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbException dbEx) when (dbEx.IsTransient)
        {
            return Result<T>.Failure(
                Error.Unavailable(EntityFrameworkErrorCodes.TransientFailure, "A transient database failure occurred.")
                    .WithRetryability(ErrorRetryability.Transient));
        }
        catch (Exception ex) when (!IsFatalException(ex))
        {
            return Result<T>.Failure(Error.Unexpected(EntityFrameworkErrorCodes.Unexpected, "An unexpected database error occurred."));
        }
    }

    /// <summary>
    /// Asynchronously returns the single, specific element of a sequence that satisfies a specified condition,
    /// or a domain <see cref="Result{TValue}"/> failure if no such element or multiple elements are found.
    /// </summary>
    /// <typeparam name="T">The type of the elements of <paramref name="source"/>.</typeparam>
    /// <param name="source">An <see cref="IQueryable{T}"/> to return a single element from.</param>
    /// <param name="predicate">A function to test each element for a condition.</param>
    /// <param name="notFoundError">The error to return if no matching element is found.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
    /// <returns>A task containing the matching entity or a failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/>, <paramref name="predicate"/>, or <paramref name="notFoundError"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled during query execution.</exception>
    public static async Task<Result<T>> SingleOrDefaultToResultAsync<T>(
        this IQueryable<T> source,
        Expression<Func<T, bool>> predicate,
        Error notFoundError,
        CancellationToken cancellationToken = default)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);
        ArgumentNullException.ThrowIfNull(notFoundError);

        try
        {
            List<T> items = await source.Where(predicate).Take(2).ToListAsync(cancellationToken).ConfigureAwait(false);
            if (items.Count == 0)
            {
                return Result<T>.Failure(notFoundError);
            }

            if (items.Count > 1)
            {
                return Result<T>.Failure(
                    Error.Conflict(EntityFrameworkErrorCodes.MultipleEntitiesFound, "Sequence contains more than one matching element."));
            }

            return Result<T>.Success(items[0]);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbException dbEx) when (dbEx.IsTransient)
        {
            return Result<T>.Failure(
                Error.Unavailable(EntityFrameworkErrorCodes.TransientFailure, "A transient database failure occurred.")
                    .WithRetryability(ErrorRetryability.Transient));
        }
        catch (Exception ex) when (!IsFatalException(ex))
        {
            return Result<T>.Failure(Error.Unexpected(EntityFrameworkErrorCodes.Unexpected, "An unexpected database error occurred."));
        }
    }

    /// <summary>
    /// Asynchronously creates a <see cref="List{T}"/> from an <see cref="IQueryable{T}"/> wrapped in a <see cref="Result{TValue}"/>.
    /// </summary>
    /// <typeparam name="T">The type of the elements of <paramref name="source"/>.</typeparam>
    /// <param name="source">An <see cref="IQueryable{T}"/> to create a list from.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken"/> to observe while waiting for the task to complete.</param>
    /// <returns>A task containing the materialized list or an unexpected error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="source"/> is <see langword="null"/>.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled during query execution.</exception>
    public static async Task<Result<List<T>>> ToListToResultAsync<T>(
        this IQueryable<T> source,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        try
        {
            List<T> list = await source.ToListAsync(cancellationToken).ConfigureAwait(false);
            return Result<List<T>>.Success(list);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbException dbEx) when (dbEx.IsTransient)
        {
            return Result<List<T>>.Failure(
                Error.Unavailable(EntityFrameworkErrorCodes.TransientFailure, "A transient database failure occurred.")
                    .WithRetryability(ErrorRetryability.Transient));
        }
        catch (Exception ex) when (!IsFatalException(ex))
        {
            return Result<List<T>>.Failure(Error.Unexpected(EntityFrameworkErrorCodes.Unexpected, "An unexpected database error occurred."));
        }
    }

    private static bool IsFatalException(Exception ex)
        => ex is OutOfMemoryException
            or AccessViolationException
            or StackOverflowException
            or AppDomainUnloadedException
            or BadImageFormatException
            or InvalidProgramException;
}
