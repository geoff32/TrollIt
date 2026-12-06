namespace TrollIt.Domain.Auth;

/// <summary>Identifier of a troll account (the MountyHall troll number). Trimmed and never empty.</summary>
public readonly record struct TrollNumber
{
    private readonly string? value;

    private TrollNumber(string value) => this.value = value;

    public string Value => value ?? throw new InvalidUserAccountException();

    public static TrollNumber Parse(string? trollNumber)
    {
        var normalized = trollNumber?.Trim();
        if (string.IsNullOrEmpty(normalized))
        {
            throw new InvalidUserAccountException();
        }

        return new TrollNumber(normalized);
    }

    public override string ToString() => Value;
}
