namespace StockReplenishment.Api.StockChecks;

public sealed class StockServiceUnavailableException(string message) : Exception(message);
