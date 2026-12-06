CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_AddTroll
    @HuntingGroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.TrollHuntingGroupTrolls (HuntingGroupId, UserId)
    VALUES (@HuntingGroupId, @UserId);
END;
GO
