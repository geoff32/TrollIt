CREATE OR ALTER PROCEDURE dbo.TrollGroups_RemoveMember
    @GroupId UNIQUEIDENTIFIER,
    @MemberUserId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @UserId
          AND Role IN (N'administrator', N'owner')
    )
        THROW 50003, 'The user cannot remove group members.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @MemberUserId
    )
        THROW 50005, 'The target is not a member of this group.', 1;

    IF EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @MemberUserId AND Role = N'owner'
    )
        THROW 50003, 'The group owner cannot be removed.', 1;

    DELETE FROM dbo.TrollGroupMembers
    WHERE GroupId = @GroupId AND UserId = @MemberUserId;
END;
