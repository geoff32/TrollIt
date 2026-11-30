CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_GetForUser
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT huntingGroups.Id, huntingGroups.Name, huntingGroups.CreatedAt, huntingGroups.Type,
           CONVERT(BIT, CASE
               WHEN huntingGroups.Type = N'private' AND huntingGroups.CreatedByUserId = @UserId THEN 1
               WHEN huntingGroups.Type = N'shared' AND EXISTS
               (
                   SELECT 1
                   FROM dbo.TrollHuntingGroupGroups AS links
                   WHERE links.HuntingGroupId = huntingGroups.Id
               )
               AND NOT EXISTS
               (
                   SELECT 1
                   FROM dbo.TrollHuntingGroupGroups AS links
                   LEFT JOIN dbo.TrollGroupMembers AS manager
                       ON manager.GroupId = links.GroupId
                      AND manager.UserId = @UserId
                      AND manager.Role IN (N'owner', N'administrator')
                   WHERE links.HuntingGroupId = huntingGroups.Id
                     AND manager.UserId IS NULL
               ) THEN 1
               ELSE 0
           END) AS CanManage
    FROM dbo.TrollHuntingGroups AS huntingGroups
    WHERE huntingGroups.CreatedByUserId = @UserId
       OR EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroupGroups AS links
        INNER JOIN dbo.TrollGroupMembers AS memberships
            ON memberships.GroupId = links.GroupId
        WHERE links.HuntingGroupId = huntingGroups.Id
          AND memberships.UserId = @UserId
    )
    ORDER BY huntingGroups.Name;

    SELECT links.HuntingGroupId, groups.Id AS GroupId, groups.Name AS GroupName
    FROM dbo.TrollHuntingGroupGroups AS links
    INNER JOIN dbo.TrollGroups AS groups ON groups.Id = links.GroupId
    INNER JOIN dbo.TrollGroupMembers AS memberships ON memberships.GroupId = groups.Id
    WHERE memberships.UserId = @UserId
      AND EXISTS
      (
          SELECT 1
          FROM dbo.TrollHuntingGroups AS huntingGroups
          WHERE huntingGroups.Id = links.HuntingGroupId
            AND EXISTS
            (
                SELECT 1
                FROM dbo.TrollHuntingGroupGroups AS visibleLinks
                INNER JOIN dbo.TrollGroupMembers AS visibleMemberships
                    ON visibleMemberships.GroupId = visibleLinks.GroupId
                WHERE visibleLinks.HuntingGroupId = huntingGroups.Id
                  AND visibleMemberships.UserId = @UserId
            )
      )
    ORDER BY links.HuntingGroupId, groups.Name;

    SELECT members.HuntingGroupId, members.UserId
    FROM dbo.TrollHuntingGroupTrolls AS members
    INNER JOIN dbo.TrollHuntingGroups AS huntingGroups
        ON huntingGroups.Id = members.HuntingGroupId
    WHERE (huntingGroups.Type = N'private' AND huntingGroups.CreatedByUserId = @UserId
           AND EXISTS
           (
               SELECT 1
               FROM dbo.TrollGroupMembers AS trollMemberships
               INNER JOIN dbo.TrollGroupMembers AS viewerMemberships
                   ON viewerMemberships.GroupId = trollMemberships.GroupId
                  AND viewerMemberships.UserId = @UserId
               WHERE trollMemberships.UserId = members.UserId
           ))
       OR (huntingGroups.Type = N'shared'
           AND EXISTS
           (
               SELECT 1
               FROM dbo.TrollHuntingGroupGroups AS links
               INNER JOIN dbo.TrollGroupMembers AS trollMemberships
                   ON trollMemberships.GroupId = links.GroupId
                  AND trollMemberships.UserId = members.UserId
               INNER JOIN dbo.TrollGroupMembers AS viewerMemberships
                   ON viewerMemberships.GroupId = links.GroupId
                  AND viewerMemberships.UserId = @UserId
               WHERE links.HuntingGroupId = members.HuntingGroupId
           ))
    ORDER BY members.HuntingGroupId, members.UserId;
END;
GO
