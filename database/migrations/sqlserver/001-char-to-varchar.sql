/*
    Migration manuelle pour les bases existantes SQL Server.
    Passe les colonnes CHAR en VARCHAR (correctif Sonar S6962 / CHAR).
    Idempotent : ne modifie que les colonnes encore en CHAR.
    Les contraintes dépendantes (UNIQUE, PK, CHECK) sont supprimées puis recréées.
*/
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

-- dbo.TrollGroups.InviteCodeHash : CHAR(64) -> VARCHAR(64)
IF EXISTS
(
    SELECT 1 FROM sys.columns c
    JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID(N'dbo.TrollGroups') AND c.name = N'InviteCodeHash' AND t.name = N'char'
)
BEGIN
    IF EXISTS
    (
        SELECT 1 FROM sys.key_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.TrollGroups') AND name = N'UQ_TrollGroups_InviteCodeHash'
    )
        ALTER TABLE dbo.TrollGroups DROP CONSTRAINT UQ_TrollGroups_InviteCodeHash;

    ALTER TABLE dbo.TrollGroups ALTER COLUMN InviteCodeHash VARCHAR(64) NOT NULL;

    ALTER TABLE dbo.TrollGroups ADD CONSTRAINT UQ_TrollGroups_InviteCodeHash UNIQUE (InviteCodeHash);
END;

-- dbo.TrollGroupInvitations.InviteCodeHash : CHAR(64) -> VARCHAR(64)
IF EXISTS
(
    SELECT 1 FROM sys.columns c
    JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID(N'dbo.TrollGroupInvitations') AND c.name = N'InviteCodeHash' AND t.name = N'char'
)
BEGIN
    IF EXISTS
    (
        SELECT 1 FROM sys.key_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.TrollGroupInvitations') AND name = N'UQ_TrollGroupInvitations_InviteCodeHash'
    )
        ALTER TABLE dbo.TrollGroupInvitations DROP CONSTRAINT UQ_TrollGroupInvitations_InviteCodeHash;

    ALTER TABLE dbo.TrollGroupInvitations ALTER COLUMN InviteCodeHash VARCHAR(64) NOT NULL;

    ALTER TABLE dbo.TrollGroupInvitations ADD CONSTRAINT UQ_TrollGroupInvitations_InviteCodeHash UNIQUE (InviteCodeHash);
END;

-- dbo.TrollDiplomacy.TargetType : CHAR(1) -> VARCHAR(1)
IF EXISTS
(
    SELECT 1 FROM sys.columns c
    JOIN sys.types t ON t.user_type_id = c.user_type_id
    WHERE c.object_id = OBJECT_ID(N'dbo.TrollDiplomacy') AND c.name = N'TargetType' AND t.name = N'char'
)
BEGIN
    IF EXISTS
    (
        SELECT 1 FROM sys.check_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.TrollDiplomacy') AND name = N'CK_TrollDiplomacy_TargetType'
    )
        ALTER TABLE dbo.TrollDiplomacy DROP CONSTRAINT CK_TrollDiplomacy_TargetType;

    IF EXISTS
    (
        SELECT 1 FROM sys.key_constraints
        WHERE parent_object_id = OBJECT_ID(N'dbo.TrollDiplomacy') AND name = N'PK_TrollDiplomacy'
    )
        ALTER TABLE dbo.TrollDiplomacy DROP CONSTRAINT PK_TrollDiplomacy;

    ALTER TABLE dbo.TrollDiplomacy ALTER COLUMN TargetType VARCHAR(1) NOT NULL;

    ALTER TABLE dbo.TrollDiplomacy ADD CONSTRAINT PK_TrollDiplomacy PRIMARY KEY (UserId, TargetType, TargetId);

    ALTER TABLE dbo.TrollDiplomacy ADD CONSTRAINT CK_TrollDiplomacy_TargetType CHECK (TargetType IN ('T', 'G'));
END;

COMMIT TRANSACTION;
GO
