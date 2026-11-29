CREATE OR ALTER PROCEDURE dbo.Users_Create
    @Id UNIQUEIDENTIFIER,
    @TrollNumber NVARCHAR(20),
    @NormalizedTrollNumber NVARCHAR(20),
    @DisplayName NVARCHAR(32),
    @PasswordHash NVARCHAR(512),
    @RestrictedPasswordProtected NVARCHAR(MAX),
    @CreatedAt DATETIME2,
    @ProfileJson NVARCHAR(MAX),
    @ProfileCharacteristicsJson NVARCHAR(MAX),
    @ProfileName NVARCHAR(32),
    @ProfileRace NVARCHAR(64),
    @ProfileShortRaceName NVARCHAR(32),
    @ProfileLevel INT,
    @ProfileX INT,
    @ProfileY INT,
    @ProfileZ INT,
    @ExhaustionValue INT,
    @ExhaustionBonusMalus INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.Users
            (Id, TrollNumber, NormalizedTrollNumber, DisplayName, PasswordHash, RestrictedPasswordProtected, CreatedAt)
        VALUES
            (@Id, @TrollNumber, @NormalizedTrollNumber, @DisplayName, @PasswordHash, @RestrictedPasswordProtected, @CreatedAt);

        INSERT INTO dbo.TrollProfiles
            (UserId, Name, Race, ShortRaceName, Level, X, Y, Z, ExhaustionValue, ExhaustionBonusMalus, ProfileJson)
        VALUES
            (@Id, @ProfileName, @ProfileRace, @ProfileShortRaceName, @ProfileLevel, @ProfileX, @ProfileY, @ProfileZ,
             @ExhaustionValue, @ExhaustionBonusMalus, @ProfileJson);

        INSERT INTO dbo.TrollProfileCharacteristics (UserId, Name, Value, BonusMalus, MagicalBonusMalus)
        SELECT @Id, Name, Value, BonusMalus, MagicalBonusMalus
        FROM OPENJSON(@ProfileCharacteristicsJson)
        WITH
        (
            Name NVARCHAR(32) '$.name',
            Value FLOAT '$.value',
            BonusMalus FLOAT '$.bonusMalus',
            MagicalBonusMalus FLOAT '$.magicalBonusMalus'
        );

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
