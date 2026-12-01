namespace ClinicSpace.Api.Services;

// Services throw these; Infrastructure/ApiExceptionHandler turns them into HTTP responses.
// Controllers stay free of try/catch, and the status-code mapping lives in one place.

public sealed class NotFoundException(string message = "The requested item was not found.") : Exception(message);

public sealed class ConflictException(string message) : Exception(message);

public sealed class ValidationFailedException(IDictionary<string, string[]> errors) : Exception("Validation failed.")
{
    public IDictionary<string, string[]> Errors { get; } = errors;
}