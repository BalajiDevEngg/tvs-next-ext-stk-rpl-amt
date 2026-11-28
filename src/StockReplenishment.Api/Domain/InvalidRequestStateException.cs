namespace StockReplenishment.Api.Domain;

public sealed class InvalidRequestStateException(string message) : Exception(message);
