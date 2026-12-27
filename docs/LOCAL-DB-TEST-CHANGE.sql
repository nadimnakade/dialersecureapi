-- Local CIP database change made to support the 19 Dec 2026 API screen test.
-- Deploy this only where the procedure is missing.
CREATE PROCEDURE dbo.USP_CIP_GET_EMPLOYEE_ACTIVE_STATUS_API
    @UserKey INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT CAST(CASE WHEN EXISTS (
        SELECT 1
        FROM dbo.TBL_CIP_EMPLOYEE_MASTER
        WHERE EMP_CODE = @UserKey
          AND IS_DELETED = 0
          AND LAST_WORKING_DATE IS NULL
    ) THEN 1 ELSE 0 END AS BIT) AS IsActive;
END;
