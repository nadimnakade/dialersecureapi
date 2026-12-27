-- Run once against CIP (SQL Server 2012+). This is the offer table shared with
-- CIPAdmin; the Dialer API does not call CIPAdmin's HTTP API.
-- Offer attachments remain on disk, outside any web-served directory.
IF OBJECT_ID(N'dbo.TBL_CIP_OFFERS', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.TBL_CIP_OFFERS (
        OFFER_ID int IDENTITY(1,1) NOT NULL CONSTRAINT PK_TBL_CIP_OFFERS PRIMARY KEY,
        OFFER_TYPE varchar(10) NOT NULL,
        TITLE nvarchar(200) NOT NULL,
        CONTENT_MODE varchar(10) NOT NULL,
        CONTENT_JSON nvarchar(max) NULL,
        ORIGINAL_FILE_NAME nvarchar(255) NULL,
        STORED_FILE_NAME varchar(80) NULL,
        CONTENT_TYPE varchar(100) NULL,
        FILE_SIZE bigint NULL,
        FILES_JSON nvarchar(max) NULL,
        FROM_DATE date NOT NULL,
        TO_DATE date NOT NULL,
        CREATED_BY int NOT NULL,
        UPDATED_BY int NOT NULL,
        CREATED_AT datetime2(0) NOT NULL CONSTRAINT DF_TBL_CIP_OFFERS_CREATED_AT DEFAULT SYSUTCDATETIME(),
        UPDATED_AT datetime2(0) NOT NULL CONSTRAINT DF_TBL_CIP_OFFERS_UPDATED_AT DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_TBL_CIP_OFFERS_TYPE CHECK (OFFER_TYPE IN ('BANK', 'CONTEST')),
        CONSTRAINT CK_TBL_CIP_OFFERS_MODE CHECK (CONTENT_MODE IN ('FILE', 'EDITOR')),
        CONSTRAINT CK_TBL_CIP_OFFERS_DATES CHECK (FROM_DATE <= TO_DATE),
        CONSTRAINT CK_TBL_CIP_OFFERS_CONTENT CHECK (
            (CONTENT_MODE = 'FILE' AND STORED_FILE_NAME IS NOT NULL AND CONTENT_JSON IS NULL)
            OR (CONTENT_MODE = 'EDITOR' AND CONTENT_JSON IS NOT NULL AND STORED_FILE_NAME IS NULL)
        )
    );
END;

-- CIPAdmin stores every uploaded attachment here. Existing single-file rows
-- continue to work through the legacy file columns.
IF COL_LENGTH(N'dbo.TBL_CIP_OFFERS', N'FILES_JSON') IS NULL
    ALTER TABLE dbo.TBL_CIP_OFFERS ADD FILES_JSON nvarchar(max) NULL;

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID(N'dbo.TBL_CIP_OFFERS') AND name = N'IX_TBL_CIP_OFFERS_DATES'
)
    CREATE INDEX IX_TBL_CIP_OFFERS_DATES
        ON dbo.TBL_CIP_OFFERS (FROM_DATE DESC, OFFER_ID DESC);
