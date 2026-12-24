/* Apply to an existing MeTVe database created with the earlier schema.sql. */
IF COL_LENGTH('dbo.Channels', 'IsNostalgiaMode') IS NULL
BEGIN
    ALTER TABLE dbo.Channels
    ADD IsNostalgiaMode BIT NOT NULL
        CONSTRAINT DF_Channels_IsNostalgiaMode DEFAULT (1);
END;
GO

IF EXISTS
(
    SELECT Name
    FROM dbo.Channels
    GROUP BY Name
    HAVING COUNT(1) > 1
)
BEGIN
    RAISERROR('Duplicate channel names exist. Resolve them before applying UX_Channels_Name.', 16, 1);
    RETURN;
END;
GO

IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE name = 'UX_Channels_Name'
      AND object_id = OBJECT_ID('dbo.Channels')
)
BEGIN
    CREATE UNIQUE INDEX UX_Channels_Name ON dbo.Channels(Name);
END;
GO
