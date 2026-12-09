namespace BookingTicket.Domain.Exceptions;

public sealed class AppNotFoundException(string message) : Exception(message);

public sealed class AppConflictException(string message) : Exception(message);

public sealed class AppValidationException(string message) : Exception(message);
