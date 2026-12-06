CREATE OR ALTER PROCEDURE dbo.TrollGroupMembers_GetForUserAndTrolls
    @UserId UNIQUEIDENTIFIER,
    @TrollUserIdsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT GroupId, UserId, Role
    FROM dbo.TrollGroupMembers WITH (UPDLOCK, HOLDLOCK)
    WHERE UserId = @UserId
       OR UserId IN
       (
           SELECT trollUserIds.UserId
           FROM OPENJSON(@TrollUserIdsJson) WITH (UserId UNIQUEIDENTIFIER '$') AS trollUserIds
       );
END;
GO
