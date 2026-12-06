CREATE OR ALTER PROCEDURE dbo.TrollGroups_Rename
    @GroupId UNIQUEIDENTIFIER,
    @UserId UNIQUEIDENTIFIER,
    @Name NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.TrollGroups SET Name = @Name WHERE Id = @GroupId;
END;
