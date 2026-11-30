IF COL_LENGTH(N'dbo.TrollProfiles', N'RetrievedAt') IS NULL
BEGIN
    ALTER TABLE dbo.TrollProfiles
    ADD RetrievedAt DATETIME2 NOT NULL
        CONSTRAINT DF_TrollProfiles_RetrievedAt DEFAULT SYSUTCDATETIME();
END;
