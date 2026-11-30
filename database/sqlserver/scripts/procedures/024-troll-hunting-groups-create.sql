CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_Create
    @Id UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Name NVARCHAR(64),
    @GroupIdsJson NVARCHAR(MAX),
    @TrollUserIdsJson NVARCHAR(MAX),
    @CreatedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @GroupIds TABLE (Id UNIQUEIDENTIFIER PRIMARY KEY);
    DECLARE @TrollUserIds TABLE (Id UNIQUEIDENTIFIER PRIMARY KEY);

    INSERT INTO @GroupIds (Id)
    SELECT value FROM OPENJSON(@GroupIdsJson);

    INSERT INTO @TrollUserIds (Id)
    SELECT value FROM OPENJSON(@TrollUserIdsJson);

    BEGIN TRANSACTION;

    IF (SELECT COUNT(*) FROM @GroupIds) > 1
        THROW 50006, 'A shared hunting group must be linked to exactly one sharing group.', 1;

    IF NOT EXISTS (SELECT 1 FROM @GroupIds)
       AND EXISTS (SELECT 1 FROM @TrollUserIds WHERE Id = @UserId)
        THROW 50006, 'A private hunting group cannot include the current user.', 1;

    IF EXISTS
    (
        SELECT 1
        FROM @GroupIds AS requested
        LEFT JOIN dbo.TrollGroupMembers AS memberships WITH (UPDLOCK, HOLDLOCK)
            ON memberships.GroupId = requested.Id
           AND memberships.UserId = @UserId
           AND memberships.Role IN (N'owner', N'administrator')
        WHERE memberships.UserId IS NULL
    )
        THROW 50002, 'The user cannot manage every selected sharing group.', 1;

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
                  (EXISTS (SELECT 1 FROM @GroupIds)
                   AND trollMemberships.GroupId IN (SELECT Id FROM @GroupIds))
                  OR
                  (NOT EXISTS (SELECT 1 FROM @GroupIds)
                   AND trollMemberships.GroupId IN
                       (SELECT GroupId FROM dbo.TrollGroupMembers WHERE UserId = @UserId))
              )
        )
    )
        THROW 50006, 'Every selected troll must belong to the shared group or be visible to the user.', 1;

    INSERT INTO dbo.TrollHuntingGroups (Id, Name, Type, CreatedByUserId, CreatedAt)
    VALUES (@Id, @Name, CASE WHEN EXISTS (SELECT 1 FROM @GroupIds) THEN N'shared' ELSE N'private' END, @UserId, @CreatedAt);

    INSERT INTO dbo.TrollHuntingGroupGroups (HuntingGroupId, GroupId)
    SELECT @Id, Id FROM @GroupIds;

    INSERT INTO dbo.TrollHuntingGroupTrolls (HuntingGroupId, UserId)
    SELECT @Id, Id FROM @TrollUserIds;

    COMMIT TRANSACTION;
END;
GO
