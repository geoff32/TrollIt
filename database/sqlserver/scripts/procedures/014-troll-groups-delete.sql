CREATE OR ALTER PROCEDURE dbo.TrollGroups_Delete
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    DELETE huntingTrolls
    FROM dbo.TrollHuntingGroupTrolls AS huntingTrolls
    INNER JOIN dbo.TrollHuntingGroupGroups AS targetLink
        ON targetLink.HuntingGroupId = huntingTrolls.HuntingGroupId
       AND targetLink.GroupId = @GroupId
    WHERE NOT EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroupGroups AS otherLinks
        INNER JOIN dbo.TrollGroupMembers AS memberships
            ON memberships.GroupId = otherLinks.GroupId
           AND memberships.UserId = huntingTrolls.UserId
        WHERE otherLinks.HuntingGroupId = huntingTrolls.HuntingGroupId
          AND otherLinks.GroupId <> @GroupId
    );

    DELETE huntingGroups
    FROM dbo.TrollHuntingGroups AS huntingGroups
    WHERE EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroupGroups AS targetLink
        WHERE targetLink.HuntingGroupId = huntingGroups.Id
          AND targetLink.GroupId = @GroupId
    )
      AND NOT EXISTS
      (
          SELECT 1
          FROM dbo.TrollHuntingGroupGroups AS otherLinks
          WHERE otherLinks.HuntingGroupId = huntingGroups.Id
            AND otherLinks.GroupId <> @GroupId
      );

    DELETE FROM dbo.TrollHuntingGroupGroups WHERE GroupId = @GroupId;
    DELETE FROM dbo.TrollGroups WHERE Id = @GroupId;
    COMMIT TRANSACTION;
END;
