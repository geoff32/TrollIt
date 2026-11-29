CREATE OR ALTER PROCEDURE dbo.TrollGroups_TransferOwnership
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @NewOwnerUserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @UserId AND Role = N'owner'
    )
        THROW 50003, 'Only the group owner can transfer ownership.', 1;

    IF NOT EXISTS
    (
        SELECT 1 FROM dbo.TrollGroupMembers
        WHERE GroupId = @GroupId AND UserId = @NewOwnerUserId
    )
        THROW 50005, 'The new owner is not a member of this group.', 1;

    BEGIN TRANSACTION;

    UPDATE dbo.TrollGroupMembers
    SET Role = N'administrator'
    WHERE GroupId = @GroupId AND UserId = @UserId;

    UPDATE dbo.TrollGroupMembers
    SET Role = N'owner'
    WHERE GroupId = @GroupId AND UserId = @NewOwnerUserId;

    UPDATE dbo.TrollGroups SET OwnerUserId = @NewOwnerUserId WHERE Id = @GroupId;

    COMMIT TRANSACTION;
END;
