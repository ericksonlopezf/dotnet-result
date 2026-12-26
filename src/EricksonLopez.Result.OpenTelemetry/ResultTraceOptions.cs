// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.Result.OpenTelemetry;

/// <summary>
/// Configures OpenTelemetry span status and privacy behavior for <see cref="ResultActivityExtensions"/>.
/// </summary>
public sealed class ResultTraceOptions
{
    /// <summary>
    /// Gets or sets a value indicating whether <see cref="Result.Error"/> descriptions are written into
    /// <see cref="System.Diagnostics.Activity.StatusDescription"/>.
    /// </summary>
    /// <value>
    /// <see langword="true"/> to include full error descriptions in activity status descriptions; <see langword="false"/>
    /// to emit only <see cref="Error.Code"/> and prevent PII leakage. The default value is <see langword="false"/>.
    /// </value>
    public bool IncludeErrorDescriptionInStatus { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether 4xx-equivalent domain/client errors (<c>Validation</c>, <c>NotFound</c>,
    /// <c>Conflict</c>, <c>Unauthorized</c>, <c>Forbidden</c>, or <c>Domain</c> with severity below <see cref="ErrorSeverity.Error"/>)
    /// mark server or internal spans with <see cref="System.Diagnostics.ActivityStatusCode.Error"/>.
    /// </summary>
    /// <value>
    /// <see langword="true"/> to record client errors as activity errors; <see langword="false"/> to follow
    /// OpenTelemetry HTTP server semantic conventions. The default value is <see langword="false"/>.
    /// </value>
    public bool RecordClientErrorsAsActivityError { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether successful outcomes explicitly set
    /// <see cref="System.Diagnostics.ActivityStatusCode.Ok"/> instead of leaving span status <c>Unset</c>.
    /// </summary>
    /// <value>
    /// <see langword="true"/> to set <see cref="System.Diagnostics.ActivityStatusCode.Ok"/> on success;
    /// <see langword="false"/> to leave span status unset per OpenTelemetry guidelines. The default value is <see langword="false"/>.
    /// </value>
    public bool SetOkStatusOnSuccess { get; set; }
}
