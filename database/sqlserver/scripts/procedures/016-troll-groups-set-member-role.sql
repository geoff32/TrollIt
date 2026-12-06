CREATE OR ALTER PROCEDURE dbo.TrollGroups_SetMemberRole
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @MemberUserId UNIQUEIDENTIFIER,
    @Role NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TrollGroupMembers
    SET Role = @Role
    WHERE GroupId = @GroupId AND UserId = @MemberUserId;
END;
