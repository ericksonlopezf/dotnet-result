# Security Policy

## Supported Versions

The following versions of `EricksonLopez.Result` are currently supported with security updates:

| Version | Status |
|---|---|
| 4.0.x | ✅ Upcoming / Candidate (Active) |
| 3.0.x | ✅ Supported (Published Baseline) |
| 2.0.x | ⚠️ Maintenance |
| 1.0.x | ❌ End of Life |
| < 1.0.0 | ❌ End of Life |

## Reporting a Vulnerability

We take the security of `EricksonLopez.Result` seriously. If you believe you have found a security vulnerability in any of our packages, please report it to us as soon as possible.

**Do NOT report security vulnerabilities through public GitHub issues.**

Instead, please send an email to:
📧 **[ericksonlopezf@gmail.com](mailto:ericksonlopezf@gmail.com)**

Please include:
- A description of the vulnerability.
- Steps to reproduce or proof-of-concept code.
- Impact assessment.

### Disclosure Policy

- We will acknowledge receipt of your vulnerability report within 48 hours.
- We will provide an estimated timeline for remediation.
- Once a fix is released, we will publicly credit you in the release notes (unless you prefer to remain anonymous).

## Supply Chain Security

`EricksonLopez.Result` implements multiple supply chain security measures:

### Sigstore Provenance Attestation

All NuGet packages are built with [Sigstore](https://www.sigstore.dev/) provenance attestations via `actions/attest-build-provenance@v2` (SLSA v1.0 predicate format), providing cryptographic proof that packages were built from this repository's CI pipeline. Consumers can verify via:

```bash
gh attestation verify <package.nupkg> --repo ericksonlopezf/dotnet-result
```

### NuGet Trusted Publishing (OIDC)

Package publishing to NuGet.org uses OpenID Connect (OIDC) authentication via `NuGet/login@v1` instead of static API keys, eliminating the risk of long-lived credential exposure.

### Strong Name Signing

All assemblies are signed with a strong name key (`EricksonLopez.Result.snk`). Only the 160-byte `RSA1` public key blob is committed to the repository (`EricksonLopez.Result.snk`, matching `<PublicKey>` in `Directory.Build.props`) and builds use OSS public signing (`<PublicSign>true</PublicSign>`) by default. When the private key is provided via the GitHub secret `SNK_KEY` (base64-encoded) in CI, full strong-name signing (`PublicSign=false`) is used at build time.

### NuGet Dependency Auditing

All projects run NuGet security audits during restore (`NuGetAudit=true`, `NuGetAuditLevel=low`) to detect vulnerable transitive dependencies.

## Information Disclosure Risks

### `ResultExceptionBehavior` Custom `errorFactory` + `IncludeDescription = true` (PII / Secret Exposure)

**Severity: Low — opt-in configuration only**

By default (`v4.0.0+`), `ResultExceptionBehavior<TRequest, TResponse>` (in `EricksonLopez.Result.MediatR`) catches unhandled non-fatal exceptions and maps them to a generic, opaque failure without exposing either `ex.Message` or the runtime CLR exception type name:

```csharp
Error.Unexpected(
    code: "Handler.UnexpectedException",
    description: "An unexpected handler error occurred.")
```

However, if a caller supplies a custom `errorFactory` that embeds `ex.Message` or `ex.ToString()`, `Exception.Message` may contain **sensitive information** including:

- Connection strings (e.g., `SqlException`: `"Login failed for user 'sa' at server 'prod-db-01'"`)
- File system paths (e.g., `FileNotFoundException`: `"Could not find file 'C:\secrets\appsettings.prod.json'"`)
- PII (e.g., validation errors with user data embedded in the message)
- Internal infrastructure names (hostnames, service names, queue names)

**If `IncludeDescription = true` is also set in `ResultHttpOptions`**, that custom description will be included in the HTTP response body (via ProblemDetails `detail` field).

#### Mitigations

1. **Defaults are secure-by-default**:
   - `ResultHttpOptions.IncludeDescription = false`
   - `ResultHttpOptions.IncludeTraceId = false`
   - `ResultHttpOptions.IncludeMetadata = false` (use `ConfigureAllowedMetadataKey(...)` to expose specific safe keys; sensitive keys such as `password`, `token`, `secret`, `apiKey`, and `connectionString` are always redacted)
   - `ResultTraceOptions.IncludeErrorDescriptionInStatus = false`

2. **`RESULT009` and `RESULT010` Roslyn analyzers**:
   - `RESULT009` (`IncludeDescriptionSecurityAnalyzer`) warns at compile time when `IncludeDescription = true` is assigned without an `IsDevelopment()` environment guard.
   - `RESULT010` (`ResultExceptionBehaviorMessageAnalyzer`) warns at compile time when a custom `errorFactory` passes `ex.Message`, `ex.StackTrace`, or `ex.ToString()` into an `Error`.

3. **Use environment guards** when enabling descriptions in development:
   ```csharp
   builder.Services.AddResultProblemDetails(options =>
   {
       options.IncludeDescriptionInDevelopment(builder.Environment);
   });
   ```

4. **Custom error factory in `ResultExceptionBehavior`**: Keep descriptions static and sanitized:
   ```csharp
   builder.Services.AddResultExceptionBehavior(ex =>
       Error.Unexpected("Handler.Unexpected", "An unexpected error occurred."));
   ```

### `Error.Description` and `Error.Metadata` as General PII Surfaces

Any `Error.Description` or `Error.Metadata` entry set by application code can carry user data or system internals. Keep `IncludeDescription = false` and `IncludeMetadata = false` in production HTTP pipelines, and prefer `ConfigureAllowedMetadataKey(...)` over blanket metadata exposure.


### `ErrorType` and `Severity` Implementation Detail Exposure

**Severity: Low**

When `ErrorDetailDto` is serialized to a `ProblemDetails` response (typically via `ResultEndpointFilter`), the `ErrorType` and `Severity` properties are included by default. Depending on how your application models errors, exposing these properties may reveal internal implementation details to external clients.

For example, returning an `ErrorType.Infrastructure` or `ErrorType.Domain` gives clients insight into the backend architecture and where the failure occurred. This is a deliberate tradeoff between usability (providing structured, typed errors to clients) and opacity. If your security requirements mandate complete opacity for internal failures, you should map internal errors to a generic `ErrorType.Unexpected` before returning them to the HTTP layer.
