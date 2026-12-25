// Copyright © Erickson Lopez. MIT License.
using System;

namespace EricksonLopez.Result.MassTransit;

/// <summary>
/// Represents a transient domain failure exception thrown inside MassTransit pipelines
/// to trigger configured transport retry and redelivery middleware.
/// </summary>
public sealed class ResultTransientFaultException : Exception
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ResultTransientFaultException"/> class.
    /// </summary>
    public ResultTransientFaultException()
        : base("A transient domain error occurred during message consumption.")
    {
        Error = Error.Unavailable("Consumer.TransientFault", "A transient domain error occurred during message consumption.");
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultTransientFaultException"/> class with a message.
    /// </summary>
    /// <param name="message">The exception message.</param>
    public ResultTransientFaultException(string message)
        : base(message)
    {
        Error = Error.Unavailable("Consumer.TransientFault", string.IsNullOrWhiteSpace(message) ? "A transient domain error occurred." : message);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultTransientFaultException"/> class with a message and inner exception.
    /// </summary>
    /// <param name="message">The exception message.</param>
    /// <param name="innerException">The inner exception.</param>
    public ResultTransientFaultException(string message, Exception innerException)
        : base(message, innerException)
    {
        Error = Error.Unavailable("Consumer.TransientFault", string.IsNullOrWhiteSpace(message) ? "A transient domain error occurred." : message);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResultTransientFaultException"/> class from a domain <see cref="Result.Error"/>.
    /// </summary>
    /// <param name="error">The transient domain error.</param>
    /// <exception cref="ArgumentNullException"><paramref name="error"/> is <see langword="null"/>.</exception>
    public ResultTransientFaultException(Error error)
        : base(error is null ? throw new ArgumentNullException(nameof(error)) : $"Transient consumer failure [{error.Code}].")
    {
        Error = error;
    }

    /// <summary>
    /// Gets the transient domain error that triggered retry.
    /// </summary>
    public Error Error { get; }
}
