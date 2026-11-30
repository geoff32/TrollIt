CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_Update
    @HuntingGroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Name NVARCHAR(64),
    @GroupIdsJson NVARCHAR(MAX),
    @TrollUserIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroups WITH (UPDLOCK, HOLDLOCK)
        WHERE Id = @HuntingGroupId
    )
        THROW 50004, 'The hunting group does not exist.', 1;

    DECLARE @GroupIds TABLE (Id UNIQUEIDENTIFIER PRIMARY KEY);
    DECLARE @TrollUserIds TABLE (Id UNIQUEIDENTIFIER PRIMARY KEY);

    INSERT INTO @GroupIds (Id)
    SELECT value FROM OPENJSON(@GroupIdsJson);

    INSERT INTO @TrollUserIds (Id)
    SELECT value FROM OPENJSON(@TrollUserIdsJson);

    IF (SELECT COUNT(*) FROM @GroupIds) > 1
        THROW 50006, 'A shared hunting group must be linked to exactly one sharing group.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroupGroups AS currentLinks
        LEFT JOIN dbo.TrollGroupMembers AS managers WITH (UPDLOCK, HOLDLOCK)
            ON managers.GroupId = currentLinks.GroupId
           AND managers.UserId = @UserId
           AND managers.Role IN (N'owner', N'administrator')
        WHERE currentLinks.HuntingGroupId = @HuntingGroupId
          AND managers.UserId IS NULL
    )
        THROW 50002, 'The user cannot manage every linked sharing group.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroups
        WHERE Id = @HuntingGroupId
          AND ((Type = N'private' AND CreatedByUserId <> @UserId)
            OR (Type = N'shared' AND NOT EXISTS
            (
                SELECT 1 FROM dbo.TrollHuntingGroupGroups AS links
                INNER JOIN dbo.TrollGroupMembers AS manager
                    ON manager.GroupId = links.GroupId
                   AND manager.UserId = @UserId
                   AND manager.Role IN (N'owner', N'administrator')
                WHERE links.HuntingGroupId = @HuntingGroupId
            )))
    )
        THROW 50002, 'The user cannot manage this hunting group.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroups
        WHERE Id = @HuntingGroupId AND Type = N'private' AND EXISTS (SELECT 1 FROM @GroupIds)
    )
        THROW 50006, 'A private hunting group cannot be shared.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroups
        WHERE Id = @HuntingGroupId AND Type = N'shared' AND NOT EXISTS (SELECT 1 FROM @GroupIds)
    )
        THROW 50006, 'A shared hunting group must remain linked to its sharing group.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroups
        WHERE Id = @HuntingGroupId
          AND Type = N'private'
          AND EXISTS (SELECT 1 FROM @TrollUserIds WHERE Id = @UserId)
    )
        THROW 50006, 'A private hunting group cannot include the current user.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM @GroupIds AS requested
        LEFT JOIN dbo.TrollGroupMembers AS managers WITH (UPDLOCK, HOLDLOCK)
            ON managers.GroupId = requested.Id
           AND managers.UserId = @UserId
           AND managers.Role IN (N'owner', N'administrator')
        WHERE managers.UserId IS NULL
    )
        THROW 50002, 'The user cannot manage every selected sharing group.', 1;

    IF NOT EXISTS (SELECT 1 FROM @GroupIds)
       AND NOT EXISTS
       (
           SELECT 1
           FROM dbo.TrollHuntingGroups
           WHERE Id = @HuntingGroupId AND CreatedByUserId = @UserId
       )
        THROW 50002, 'Only the creator can make a hunting group private.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM @TrollUserIds AS requested
        WHERE NOT EXISTS
        (
            SELECT 1
            FROM dbo.TrollGroupMembers AS trollMemberships WITH (UPDLOCK, HOLDLOCK)
            WHERE trollMemberships.UserId = requested.Id
              AND
              (
                  (EXISTS
                  (
                      SELECT 1 FROM dbo.TrollHuntingGroups
                      WHERE Id = @HuntingGroupId AND Type = N'private'
                  )
                   AND trollMemberships.GroupId IN
                       (SELECT GroupId FROM dbo.TrollGroupMembers WHERE UserId = @UserId))
                  OR
                  (EXISTS
                  (
                      SELECT 1 FROM dbo.TrollHuntingGroups
                      WHERE Id = @HuntingGroupId AND Type = N'shared'
                  )
                   AND trollMemberships.GroupId IN (SELECT Id FROM @GroupIds))
              )
        )
    )
        THROW 50006, 'Every selected troll must belong to the shared group or be visible to the user.', 1;

    UPDATE dbo.TrollHuntingGroups SET Name = @Name WHERE Id = @HuntingGroupId;

    DELETE FROM dbo.TrollHuntingGroupGroups WHERE HuntingGroupId = @HuntingGroupId;
    INSERT INTO dbo.TrollHuntingGroupGroups (HuntingGroupId, GroupId)
    SELECT @HuntingGroupId, Id FROM @GroupIds;

    DELETE FROM dbo.TrollHuntingGroupTrolls WHERE HuntingGroupId = @HuntingGroupId;
    INSERT INTO dbo.TrollHuntingGroupTrolls (HuntingGroupId, UserId)
    SELECT @HuntingGroupId, Id FROM @TrollUserIds;

    COMMIT TRANSACTION;
END;
GO
