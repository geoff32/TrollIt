CREATE OR ALTER PROCEDURE dbo.TrollViews_GetByUserId
    @UserId UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ViewJson
    FROM dbo.TrollViews
    WHERE UserId = @UserId;
END;
