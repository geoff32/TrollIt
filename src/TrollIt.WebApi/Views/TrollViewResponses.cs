using TrollIt.Domain.Views;

namespace TrollIt.WebApi.Views;

public sealed record TrollViewResponse(
    IReadOnlyList<TrollViewEntityResponse> Entities,
    TrollViewOriginResponse Origin,
    DateTime RetrievedAt)
{
    public static TrollViewResponse? From(TrollView? view) =>
        view is null
            ? null
            : new(
                view.Entities.Select(TrollViewEntityResponse.From).ToArray(),
                new TrollViewOriginResponse(
                    view.Origin.HorizontalSight,
                    view.Origin.Position.X,
                    view.Origin.Position.Y,
                    view.Origin.Position.N),
                view.RetrievedAt);
}

public sealed record TrollViewEntityResponse(
    int Id,
    string? Name,
    int X,
    int Y,
    int N,
    string Category,
    string? Race,
    string? ShortRaceName,
    int? Level,
    string? Family,
    string? MonsterBaseName,
    string? GuildName,
    string? DiplomaticRelation)
{
    public static TrollViewEntityResponse From(TrollViewEntity entity) =>
        new(
            entity.Id,
            entity.Name,
            entity.Position.X,
            entity.Position.Y,
            entity.Position.N,
            entity.Category,
            entity.Race,
            entity.ShortRaceName,
            entity.Level,
            entity.Family,
            entity.MonsterBaseName,
            entity.GuildName,
            entity.DiplomaticRelation);
}

public sealed record TrollViewOriginResponse(double HorizontalSight, int X, int Y, int N);
