CREATE OR ALTER PROCEDURE dbo.TrollHuntingGroups_Delete
    @Id UNIQUEIDENTIFIER
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.TrollHuntingGroups WHERE Id = @Id;
END;
GO
