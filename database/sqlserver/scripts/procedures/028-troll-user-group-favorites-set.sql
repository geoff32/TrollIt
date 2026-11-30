CREATE OR ALTER PROCEDURE dbo.TrollUserGroupFavorites_Set
    @UserId UNIQUEIDENTIFIER,
    @Type NVARCHAR(20) = NULL,
    @Id UNIQUEIDENTIFIER = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF (@Type IS NULL AND @Id IS NOT NULL) OR (@Type IS NOT NULL AND @Id IS NULL)
        THROW 50006, 'A favorite type and id must be provided together.', 1;

    IF @Type = N'group' AND NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers WHERE GroupId = @Id AND UserId = @UserId
    )
        THROW 50002, 'The user cannot favorite this sharing group.', 1;

    IF @Type IN (N'sharedHuntingGroup', N'privateHuntingGroup') AND NOT EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroups AS huntingGroups
        WHERE huntingGroups.Id = @Id
          AND
          (
              (@Type = N'sharedHuntingGroup' AND huntingGroups.Type = N'shared' AND EXISTS
              (
                  SELECT 1
                  FROM dbo.TrollHuntingGroupGroups AS links
                  INNER JOIN dbo.TrollGroupMembers AS memberships ON memberships.GroupId = links.GroupId
                  WHERE links.HuntingGroupId = huntingGroups.Id AND memberships.UserId = @UserId
              ))
              OR (@Type = N'privateHuntingGroup' AND huntingGroups.Type = N'private'
                  AND huntingGroups.CreatedByUserId = @UserId)
          )
    )
        THROW 50002, 'The user cannot favorite this hunting group.', 1;

    IF @Type IS NOT NULL AND @Type NOT IN (N'group', N'sharedHuntingGroup', N'privateHuntingGroup')
        THROW 50006, 'The favorite type is invalid.', 1;

    BEGIN TRANSACTION;

    UPDATE dbo.TrollUserGroupFavorites WITH (UPDLOCK, HOLDLOCK)
    SET GroupId = CASE WHEN @Type = N'group' THEN @Id ELSE NULL END,
        HuntingGroupId = CASE WHEN @Type IN (N'sharedHuntingGroup', N'privateHuntingGroup') THEN @Id ELSE NULL END
    WHERE UserId = @UserId;

    IF @@ROWCOUNT = 0 AND @Type IS NOT NULL
        INSERT INTO dbo.TrollUserGroupFavorites (UserId, GroupId, HuntingGroupId)
        VALUES
        (
            @UserId,
            CASE WHEN @Type = N'group' THEN @Id ELSE NULL END,
            CASE WHEN @Type IN (N'sharedHuntingGroup', N'privateHuntingGroup') THEN @Id ELSE NULL END
        );

    COMMIT TRANSACTION;
END;
GO
