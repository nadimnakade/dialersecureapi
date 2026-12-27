-- Test fixture for the caller app's post-login contest popup.
-- Run in SSMS against the intended CIP database only. While active, this
-- announcement is visible to ALL signed-in callers, not just EMP_CODE 81411.
-- Re-running the script updates the same test offer instead of adding another.
USE [CIP];
GO

SET NOCOUNT ON;

IF OBJECT_ID(N'dbo.TBL_CIP_OFFERS', N'U') IS NULL
    THROW 50000, 'TBL_CIP_OFFERS is missing. Apply OFFERS.sql first.', 1;

DECLARE @Title nvarchar(200) = N'[TEST] Contest popup verification';
DECLARE @EmployeeCode int = 81411;
DECLARE @TodayIndia date = CONVERT(date, DATEADD(minute, 330, GETUTCDATE()));
DECLARE @Content nvarchar(max) = N'[
  {"type":"h2","align":"center","runs":[{"text":"Test contest announcement","bold":true}]},
  {"type":"p","align":"left","runs":[{"text":"This is a test of the post-login popup. No contest, reward, or target is active."}]},
  {"type":"p","align":"left","runs":[{"text":"If you can read this after signing in, the announcement is working. You can also find it later in the Offers menu."}]}
]';

BEGIN TRANSACTION;

IF EXISTS (SELECT 1 FROM dbo.TBL_CIP_OFFERS WITH (UPDLOCK, HOLDLOCK) WHERE TITLE = @Title AND OFFER_TYPE = 'CONTEST')
BEGIN
    UPDATE dbo.TBL_CIP_OFFERS
       SET CONTENT_MODE = 'EDITOR', CONTENT_JSON = @Content,
           ORIGINAL_FILE_NAME = NULL, STORED_FILE_NAME = NULL,
           CONTENT_TYPE = NULL, FILE_SIZE = NULL,
           FROM_DATE = @TodayIndia, TO_DATE = DATEADD(day, 2, @TodayIndia),
           UPDATED_BY = @EmployeeCode, UPDATED_AT = SYSUTCDATETIME()
     WHERE TITLE = @Title AND OFFER_TYPE = 'CONTEST';
END
ELSE
BEGIN
    INSERT dbo.TBL_CIP_OFFERS
        (OFFER_TYPE, TITLE, CONTENT_MODE, CONTENT_JSON,
         FROM_DATE, TO_DATE, CREATED_BY, UPDATED_BY)
    VALUES
        ('CONTEST', @Title, 'EDITOR', @Content,
         @TodayIndia, DATEADD(day, 2, @TodayIndia), @EmployeeCode, @EmployeeCode);
END

SELECT OFFER_ID, OFFER_TYPE, TITLE, CONTENT_MODE, FROM_DATE, TO_DATE
  FROM dbo.TBL_CIP_OFFERS
 WHERE TITLE = @Title AND OFFER_TYPE = 'CONTEST';

COMMIT TRANSACTION;

-- After testing, remove only this fixture (check the returned OFFER_ID first):
-- DELETE FROM dbo.TBL_CIP_OFFERS WHERE OFFER_ID = <returned OFFER_ID>;
