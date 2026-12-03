namespace BookingTicket.Application.Common;

public sealed class AppNotFoundException(string message) : Exception(message);
public sealed class AppConflictException(string message) : Exception(message);
public sealed class AppValidationException(string message) : Exception(message);
