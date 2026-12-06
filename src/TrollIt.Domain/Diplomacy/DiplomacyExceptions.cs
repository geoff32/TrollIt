namespace TrollIt.Domain.Diplomacy;

public sealed class InvalidTrollDiplomacyRelationException()
    : Exception("Chaque relation doit cibler un troll (T) ou une guilde (G), avoir un numéro positif et être alliée ou ennemie.");

public sealed class DuplicateTrollDiplomacyTargetException()
    : Exception("Une cible ne peut apparaître qu’une seule fois dans la diplomatie personnalisée.");
