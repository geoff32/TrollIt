CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_Delete
    @HuntingGroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER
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

    IF EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroupGroups AS links
        LEFT JOIN dbo.TrollGroupMembers AS managers WITH (UPDLOCK, HOLDLOCK)
            ON managers.GroupId = links.GroupId
           AND managers.UserId = @UserId
           AND managers.Role IN (N'owner', N'administrator')
        WHERE links.HuntingGroupId = @HuntingGroupId
          AND managers.UserId IS NULL
    )
        THROW 50002, 'The user cannot manage every linked sharing group.', 1;

    IF NOT EXISTS
    (
        SELECT 1
        FROM dbo.TrollHuntingGroupGroups AS links
        WHERE links.HuntingGroupId = @HuntingGroupId
    )
    AND NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollHuntingGroups
        WHERE Id = @HuntingGroupId AND CreatedByUserId = @UserId
    )
        THROW 50002, 'Only the creator can delete a private hunting group.', 1;

    DELETE FROM dbo.TrollHuntingGroups WHERE Id = @HuntingGroupId;
    COMMIT TRANSACTION;
END;
GO
