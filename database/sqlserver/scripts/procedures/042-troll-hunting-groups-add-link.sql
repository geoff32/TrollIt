CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_AddLink
    @HuntingGroupId UNIQUEIDENTIFIER,
    @GroupId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.TrollHuntingGroupGroups (HuntingGroupId, GroupId)
    VALUES (@HuntingGroupId, @GroupId);
END;
GO
