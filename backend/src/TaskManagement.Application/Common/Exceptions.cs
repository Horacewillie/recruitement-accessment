namespace TaskManagement.Application.Common;


public sealed class NotFoundException(string resource) : Exception($"{resource} was not found.");


public sealed class ConcurrencyConflictException(string message) : Exception(message);


public sealed class ConflictException(string message) : Exception(message);


public sealed class AuthenticationFailedException(string message) : Exception(message);
