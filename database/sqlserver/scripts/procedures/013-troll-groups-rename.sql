CREATE OR ALTER PROCEDURE dbo.TrollGroups_Rename
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Name NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.TrollGroups WHERE Id = @GroupId)
        THROW 50004, 'The group does not exist.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @UserId AND Role = N'owner'
    )
        THROW 50003, 'Only the group owner can rename the group.', 1;

    UPDATE dbo.TrollGroups SET Name = @Name WHERE Id = @GroupId;
END;
