CREATE OR ALTER PROCEDURE dbo.TrollGroups_RemoveMember
    @GroupId UNIQUEIDENTIFIER,
    @MemberUserId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF @UserId <> @MemberUserId AND NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK)
        WHERE GroupId = @GroupId AND UserId = @UserId
          AND Role IN (N'administrator', N'owner')
    )
        THROW 50003, 'The user cannot remove group members.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK)
        WHERE GroupId = @GroupId AND UserId = @MemberUserId
    )
        THROW 50005, 'The target is not a member of this group.', 1;

    IF EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK)
        WHERE GroupId = @GroupId AND UserId = @MemberUserId AND Role = N'owner'
    )
        THROW 50003, 'The group owner cannot be removed.', 1;

    DELETE FROM dbo.TrollGroupMembers
    WHERE GroupId = @GroupId AND UserId = @MemberUserId;

    DELETE huntingTrolls
    FROM dbo.TrollHuntingGroupTrolls AS huntingTrolls
    WHERE huntingTrolls.UserId = @MemberUserId
      AND EXISTS
      (
          SELECT 1
          FROM dbo.TrollHuntingGroupGroups AS links
          WHERE links.HuntingGroupId = huntingTrolls.HuntingGroupId
            AND links.GroupId = @GroupId
      )
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.TrollHuntingGroupGroups AS links
          INNER JOIN dbo.TrollGroupMembers AS memberships
              ON memberships.GroupId = links.GroupId
             AND memberships.UserId = @MemberUserId
          WHERE links.HuntingGroupId = huntingTrolls.HuntingGroupId
      );

    COMMIT TRANSACTION;
END;
