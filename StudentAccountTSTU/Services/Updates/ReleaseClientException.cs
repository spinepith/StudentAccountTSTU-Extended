using System;

namespace StudentAccountTSTU.Services.Updates;

internal enum ReleaseClientError {
    RateLimited,
    Timeout,
    Network,
    Http,
    InvalidResponse
}

internal sealed class ReleaseClientException : Exception {
    internal ReleaseClientError Error { get; }

    internal ReleaseClientException(ReleaseClientError error, string message, Exception? innerException = null)
        : base(message, innerException) => Error = error;
}
