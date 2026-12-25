// Copyright © Erickson Lopez. MIT License.
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Dapr;
using Dapr.Client;

namespace EricksonLopez.Result.Dapr;

/// <summary>
/// Provides extension methods on <see cref="DaprClient"/> for converting state store operations
/// into strongly-typed <see cref="Result"/> and <see cref="Result{TValue}"/> instances.
/// </summary>
public static class DaprResultStateExtensions
{
    /// <summary>
    /// Asynchronously retrieves state from a Dapr state store, mapping missing keys to <see cref="Error.NotFound(string, string)"/>.
    /// Accurately detects missing keys for both reference types and value types by inspecting the returned Dapr ETag alongside the value.
    /// </summary>
    /// <typeparam name="T">The type of state value.</typeparam>
    /// <param name="daprClient">The Dapr client instance.</param>
    /// <param name="storeName">The name of the state store component.</param>
    /// <param name="key">The key of the state to retrieve.</param>
    /// <param name="consistencyMode">The optional consistency mode.</param>
    /// <param name="metadata">Optional metadata for the state store operation.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A result containing the state value on success, or a mapped domain error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="daprClient"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storeName"/> or <paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    public static async Task<Result<T>> GetStateWithResultAsync<T>(
        this DaprClient daprClient,
        string storeName,
        string key,
        ConsistencyMode? consistencyMode = null,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        var stateAndETag = await GetStateAndETagWithResultAsync<T>(
            daprClient, storeName, key, consistencyMode, metadata, cancellationToken).ConfigureAwait(false);

        return stateAndETag.IsSuccess
            ? Result<T>.Success(stateAndETag.Value.Value)
            : Result<T>.Failure(stateAndETag.Error);
    }

    /// <summary>
    /// Asynchronously retrieves state and its optimistic concurrency ETag from a Dapr state store,
    /// mapping missing keys to <see cref="Error.NotFound(string, string)"/>.
    /// </summary>
    /// <typeparam name="T">The type of state value.</typeparam>
    /// <param name="daprClient">The Dapr client instance.</param>
    /// <param name="storeName">The name of the state store component.</param>
    /// <param name="key">The key of the state to retrieve.</param>
    /// <param name="consistencyMode">The optional consistency mode.</param>
    /// <param name="metadata">Optional metadata for the state store operation.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A result containing the <c>(Value, ETag)</c> pair on success, or a mapped domain error on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="daprClient"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storeName"/> or <paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    public static async Task<Result<(T Value, string ETag)>> GetStateAndETagWithResultAsync<T>(
        this DaprClient daprClient,
        string storeName,
        string key,
        ConsistencyMode? consistencyMode = null,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(daprClient);
        if (string.IsNullOrWhiteSpace(storeName))
        {
            throw new ArgumentException("Store name cannot be null or whitespace.", nameof(storeName));
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Key cannot be null or whitespace.", nameof(key));
        }

        try
        {
            var (value, etag) = await daprClient.GetStateAndETagAsync<T>(
                storeName, key, consistencyMode, metadata, cancellationToken).ConfigureAwait(false);

            if (value is null || (string.IsNullOrEmpty(etag) && EqualityComparer<T>.Default.Equals(value, default!)))
            {
                return Result<(T Value, string ETag)>.Failure(
                    Error.NotFound(DaprErrorCodes.StateNotFound, "The requested state store entry was not found."));
            }

            return Result<(T Value, string ETag)>.Success((value, etag ?? string.Empty));
        }
        catch (DaprException)
        {
            return Result<(T Value, string ETag)>.Failure(
                Error.Unavailable(DaprErrorCodes.SidecarUnavailable, "The Dapr sidecar or state store is currently unavailable."));
        }
        catch (HttpRequestException)
        {
            return Result<(T Value, string ETag)>.Failure(
                Error.Unavailable(DaprErrorCodes.SidecarUnavailable, "The Dapr sidecar or state store is currently unavailable."));
        }
    }

    /// <summary>
    /// Asynchronously saves state to a Dapr state store with optimistic concurrency checking via ETag.
    /// </summary>
    /// <typeparam name="T">The type of state value to persist.</typeparam>
    /// <param name="daprClient">The Dapr client instance.</param>
    /// <param name="storeName">The name of the state store component.</param>
    /// <param name="key">The key of the state entry to save.</param>
    /// <param name="value">The state value to persist.</param>
    /// <param name="etag">The optimistic concurrency ETag expected in the store.</param>
    /// <param name="stateOptions">Optional state consistency and concurrency options.</param>
    /// <param name="metadata">Optional metadata passed to the state store operation.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains the saved value on success, or a conflict or unavailability <see cref="Error"/> on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="daprClient"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storeName"/> or <paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Major Code Smell", "S107:Methods should not have too many parameters", Justification = "Mirrors DaprClient.TrySaveStateAsync signature with etag and options")]
    public static async Task<Result<T>> SaveStateWithResultAsync<T>(
        this DaprClient daprClient,
        string storeName,
        string key,
        T value,
        string etag,
        StateOptions? stateOptions = null,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(daprClient);
        if (string.IsNullOrWhiteSpace(storeName))
        {
            throw new ArgumentException("Store name cannot be null or whitespace.", nameof(storeName));
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Key cannot be null or whitespace.", nameof(key));
        }

        try
        {
            bool success = await daprClient.TrySaveStateAsync(
                storeName, key, value, etag, stateOptions, metadata, cancellationToken).ConfigureAwait(false);

            if (!success)
            {
                return Result<T>.Failure(
                    Error.Conflict(DaprErrorCodes.EtagMismatch, "Optimistic concurrency ETag conflict occurred while saving state.")
                        .WithRetryability(ErrorRetryability.Transient));
            }

            return Result<T>.Success(value);
        }
        catch (DaprException)
        {
            return Result<T>.Failure(
                Error.Unavailable(DaprErrorCodes.SidecarUnavailable, "The Dapr sidecar or state store is currently unavailable."));
        }
        catch (HttpRequestException)
        {
            return Result<T>.Failure(
                Error.Unavailable(DaprErrorCodes.SidecarUnavailable, "The Dapr sidecar or state store is currently unavailable."));
        }
    }

    /// <summary>
    /// Asynchronously deletes state from a Dapr state store with optimistic concurrency checking via ETag.
    /// </summary>
    /// <param name="daprClient">The Dapr client instance.</param>
    /// <param name="storeName">The name of the state store component.</param>
    /// <param name="key">The key of the state entry to delete.</param>
    /// <param name="etag">The optimistic concurrency ETag expected in the store.</param>
    /// <param name="stateOptions">Optional state consistency and concurrency options.</param>
    /// <param name="metadata">Optional metadata passed to the state store operation.</param>
    /// <param name="cancellationToken">A token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="Task{TResult}"/> representing the asynchronous operation. The task result contains a successful <see cref="Result"/>, or a conflict or unavailability <see cref="Error"/> on failure.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="daprClient"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="storeName"/> or <paramref name="key"/> is <see langword="null"/>, empty, or consists only of white-space characters.</exception>
    public static async Task<Result> DeleteStateWithResultAsync(
        this DaprClient daprClient,
        string storeName,
        string key,
        string etag,
        StateOptions? stateOptions = null,
        IReadOnlyDictionary<string, string>? metadata = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(daprClient);
        if (string.IsNullOrWhiteSpace(storeName))
        {
            throw new ArgumentException("Store name cannot be null or whitespace.", nameof(storeName));
        }

        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Key cannot be null or whitespace.", nameof(key));
        }

        try
        {
            bool success = await daprClient.TryDeleteStateAsync(
                storeName, key, etag, stateOptions, metadata, cancellationToken).ConfigureAwait(false);

            if (!success)
            {
                return Result.Failure(
                    Error.Conflict(DaprErrorCodes.EtagMismatch, "Optimistic concurrency ETag conflict occurred while deleting state.")
                        .WithRetryability(ErrorRetryability.Transient));
            }

            return Result.Success();
        }
        catch (DaprException)
        {
            return Result.Failure(
                Error.Unavailable(DaprErrorCodes.SidecarUnavailable, "The Dapr sidecar or state store is currently unavailable."));
        }
        catch (HttpRequestException)
        {
            return Result.Failure(
                Error.Unavailable(DaprErrorCodes.SidecarUnavailable, "The Dapr sidecar or state store is currently unavailable."));
        }
    }
}
