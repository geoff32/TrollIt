CREATE OR ALTER PROCEDURE dbo.TrollGroups_SetMemberRole
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @MemberUserId UNIQUEIDENTIFIER,
    @Role NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    IF @Role NOT IN (N'member', N'administrator')
        THROW 50003, 'The requested member role is invalid.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @UserId AND Role = N'owner'
    )
        THROW 50003, 'Only the group owner can change member roles.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @MemberUserId AND Role <> N'owner'
    )
        THROW 50005, 'The target member does not exist or is the owner.', 1;

    UPDATE dbo.TrollGroupMembers
    SET Role = @Role
    WHERE GroupId = @GroupId AND UserId = @MemberUserId;
END;
