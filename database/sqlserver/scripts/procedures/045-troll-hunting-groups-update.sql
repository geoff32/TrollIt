CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_Update
    @Id UNIQUEIDENTIFIER,
    @Name NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TrollHuntingGroups
    SET Name = @Name
    WHERE Id = @Id;

    DELETE FROM dbo.TrollHuntingGroupGroups WHERE HuntingGroupId = @Id;
    DELETE FROM dbo.TrollHuntingGroupTrolls WHERE HuntingGroupId = @Id;
END;
GO
