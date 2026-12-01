CREATE OR ALTER PROCEDURE dbo.TrollProfileEquipment_Refresh
    @UserId UNIQUEIDENTIFIER,
    @EquipmentPayload NVARCHAR(MAX),
    @RetrievedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        IF NOT EXISTS (SELECT 1 FROM dbo.TrollProfiles WHERE UserId = @UserId)
            THROW 50003, 'Troll profile was not found.', 1;

        IF ISJSON(@EquipmentPayload) <> 1
            THROW 50004, 'The equipment payload is invalid.', 1;

        DELETE FROM dbo.TrollProfileEquipment WHERE UserId = @UserId;

        UPDATE dbo.TrollProfileEquipmentSnapshots
        SET RetrievedAt = @RetrievedAt
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.TrollProfileEquipmentSnapshots (UserId, RetrievedAt)
            VALUES (@UserId, @RetrievedAt);
        END;

        INSERT INTO dbo.TrollProfileEquipment
        (
            UserId, EquipmentOrdinal, EquipmentId, EquipmentPosition, EquipmentType, IsIdentified,
            Name, Magic, Description, Weight, Solidity
        )
        SELECT
            @UserId, TRY_CONVERT(INT, item.[key]), parsed.Id, parsed.EquipmentPosition,
            parsed.Type, parsed.IsIdentified, parsed.Name, parsed.Magic,
            parsed.Description, parsed.Weight, parsed.Solidity
        FROM OPENJSON(@EquipmentPayload) AS item
        CROSS APPLY OPENJSON(item.value)
        WITH
        (
            Id NVARCHAR(32) '$.id',
            EquipmentPosition INT '$.equipmentPosition',
            Type NVARCHAR(128) '$.type',
            IsIdentified BIT '$.isIdentified',
            Name NVARCHAR(512) '$.name',
            Magic NVARCHAR(MAX) '$.magic',
            Description NVARCHAR(MAX) '$.description',
            Weight NVARCHAR(64) '$.weight',
            Solidity NVARCHAR(64) '$.solidity'
        ) AS parsed;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
