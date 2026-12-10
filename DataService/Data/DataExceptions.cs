namespace DataService.Data;

/// <summary>The requested row does not exist. Sent to the caller as gRPC NOT_FOUND.</summary>
public sealed class NotFoundException(string message) : Exception(message);

/// <summary>
/// The write is not allowed in the current state of the data, e.g. the spot is already reserved.
/// Sent to the caller as gRPC FAILED_PRECONDITION.
/// </summary>
public sealed class ConflictException(string message) : Exception(message);
