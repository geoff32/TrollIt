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
