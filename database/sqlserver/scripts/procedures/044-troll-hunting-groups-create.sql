CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_Create
    @Id UNIQUEIDENTIFIER,
    @Name NVARCHAR(64),
    @Type NVARCHAR(16),
    @CreatedByUserId UNIQUEIDENTIFIER,
    @CreatedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.TrollHuntingGroups (Id, Name, Type, CreatedByUserId, CreatedAt)
    VALUES (@Id, @Name, @Type, @CreatedByUserId, @CreatedAt);
END;
GO
