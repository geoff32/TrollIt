CREATE OR ALTER PROCEDURE dbo.TrollViews_Save
    @UserId UNIQUEIDENTIFIER,
    @ViewJson NVARCHAR(MAX),
    @RetrievedAt DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF ISJSON(@ViewJson) <> 1
    BEGIN
        ;THROW 50006, 'Troll view must be valid JSON.', 1;
    END;

    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE dbo.TrollViews WITH (UPDLOCK, SERIALIZABLE)
        SET ViewJson = @ViewJson,
            RetrievedAt = @RetrievedAt
        WHERE UserId = @UserId;

        IF @@ROWCOUNT = 0
        BEGIN
            INSERT INTO dbo.TrollViews (UserId, ViewJson, RetrievedAt)
            VALUES (@UserId, @ViewJson, @RetrievedAt);
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        THROW;
    END CATCH;
END;
