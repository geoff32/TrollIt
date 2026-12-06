CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_Load
    @HuntingGroupId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, Name, Type, CreatedByUserId, CreatedAt
    FROM dbo.TrollHuntingGroups WITH (UPDLOCK, HOLDLOCK)
    WHERE Id = @HuntingGroupId;

    SELECT GroupId
    FROM dbo.TrollHuntingGroupGroups
    WHERE HuntingGroupId = @HuntingGroupId;

    SELECT UserId
    FROM dbo.TrollHuntingGroupTrolls
    WHERE HuntingGroupId = @HuntingGroupId;
END;
GO
