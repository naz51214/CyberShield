namespace CyberShield.Application.Common;

// Application errors. The API turns each one into the right HTTP status code
// (NotFound -> 404, Conflict -> 409, InvalidCredentials -> 401, Validation -> 400).
public class NotFoundException(string message) : Exception(message);

public class ConflictException(string message) : Exception(message);

public class InvalidCredentialsException() : Exception("Email or password is wrong.");

public class ValidationException(string message) : Exception(message);
