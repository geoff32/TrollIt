namespace TrollIt.Infrastructure.Mountyhall;

public sealed record TrollView(
    IReadOnlyList<TrollViewEntity> Entities,
    TrollViewOrigin Origin,
    DateTime RetrievedAt);

public sealed record TrollViewEntity(
    int Id,
    string? Name,
    int X,
    int Y,
    int N,
    string Category)
{
    public string? Race { get; init; }
    public string? ShortRaceName { get; init; }
    public int? Level { get; init; }
    public string? Family { get; init; }
    public string? MonsterBaseName { get; init; }
    public string? GuildName { get; init; }
    public string? DiplomaticRelation { get; init; }
}

public sealed record TrollViewOrigin(double HorizontalSight, int X, int Y, int N);
