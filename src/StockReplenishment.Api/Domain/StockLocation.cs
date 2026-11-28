namespace StockReplenishment.Api.Domain;

public sealed class StockLocation
{
    public StockLocation(string code, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Code = code;
        Name = name;
    }

    public int Id { get; private set; }

    public string Code { get; private set; }

    public string Name { get; private set; }
}
