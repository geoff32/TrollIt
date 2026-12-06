CREATE OR ALTER PROCEDURE dbo.TrollGroups_RemoveMember
    @GroupId UNIQUEIDENTIFIER,
    @MemberUserId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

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
