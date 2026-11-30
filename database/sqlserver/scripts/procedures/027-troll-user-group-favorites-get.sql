CREATE OR ALTER PROCEDURE dbo.TrollUserGroupFavorites_Get
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CONVERT(NVARCHAR(20), N'group') AS Type, favorites.GroupId AS Id
    FROM dbo.TrollUserGroupFavorites AS favorites
    INNER JOIN dbo.TrollGroupMembers AS memberships
        ON memberships.GroupId = favorites.GroupId
       AND memberships.UserId = favorites.UserId
    WHERE favorites.UserId = @UserId
      AND favorites.GroupId IS NOT NULL

    UNION ALL

    SELECT CASE huntingGroups.Type
               WHEN N'shared' THEN N'sharedHuntingGroup'
               ELSE N'privateHuntingGroup'
           END AS Type,
           favorites.HuntingGroupId AS Id
    FROM dbo.TrollUserGroupFavorites AS favorites
    INNER JOIN dbo.TrollHuntingGroups AS huntingGroups
        ON huntingGroups.Id = favorites.HuntingGroupId
       AND huntingGroups.Type IN (N'shared', N'private')
    WHERE favorites.UserId = @UserId
      AND favorites.HuntingGroupId IS NOT NULL
      AND
      (
          (huntingGroups.Type = N'shared' AND EXISTS
          (
              SELECT 1
              FROM dbo.TrollHuntingGroupGroups AS links
              INNER JOIN dbo.TrollGroupMembers AS memberships ON memberships.GroupId = links.GroupId
              WHERE links.HuntingGroupId = favorites.HuntingGroupId
                AND memberships.UserId = favorites.UserId
          ))
          OR (huntingGroups.Type = N'private' AND huntingGroups.CreatedByUserId = favorites.UserId)
      );
END;
GO
