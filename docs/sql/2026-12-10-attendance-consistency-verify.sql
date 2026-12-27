/* Read-only verification after deploying 2026-12-10-attendance-consistency.sql */
USE [CIP];
GO
SET NOCOUNT ON;
GO

/* Confirm that both definitions contain calendar-date grouping. */
SELECT
    o.name AS ProcedureName,
    o.modify_date AS ModifiedOn,
    CASE WHEN m.definition LIKE '%GROUP BY a.EAM_EMP_CODE, CAST(a.EAM_CREATED_ON AS DATE)%'
         THEN 'PASS' ELSE 'FAIL' END AS DailyGrouping
FROM sys.objects o
INNER JOIN sys.sql_modules m ON m.object_id = o.object_id
WHERE o.name IN ('USP_GET_ATTENDANCE_API', 'USP_GET_EMPLOYEE_ATTENDANCE_ALL');
GO

/* Known discrepancy from the screenshots: Ankita, 18-20 November 2026. */
DECLARE @Ankita INT;
SELECT TOP (1) @Ankita = EMP_CODE
FROM dbo.TBL_CIP_EMPLOYEE_MASTER
WHERE EMP_NAME = 'Ankita Dattatraya Talekar';

SELECT
    a.EAM_EMP_CODE,
    CAST(a.EAM_CREATED_ON AS DATE) AS AttendanceDate,
    MIN(a.EAM_CREATED_ON) AS ExpectedPunchIn,
    CASE WHEN COUNT(*) > 1 THEN MAX(a.EAM_CREATED_ON) END AS ExpectedPunchOut,
    COUNT(*) AS RawPunchCount
FROM dbo.TBL_CIP_ATTENDANCE_MASTER a
WHERE a.EAM_EMP_CODE = @Ankita
  AND a.EAM_CREATED_ON >= '20261118'
  AND a.EAM_CREATED_ON < '20261121'
GROUP BY a.EAM_EMP_CODE, CAST(a.EAM_CREATED_ON AS DATE)
ORDER BY AttendanceDate;

EXEC dbo.USP_GET_ATTENDANCE_API
    @UserKey = @Ankita,
    @Month = 11,
    @Year = 2026;
GO

/* Admin result. Filter Ankita in the SSMS result grid. */
EXEC dbo.USP_GET_EMPLOYEE_ATTENDANCE_ALL
    @UserKey = 10,
    @Month = 11,
    @Year = 2026;
GO

/* Duplicate-punch audit: these must still produce only one procedure row per day. */
SELECT TOP (50)
    EAM_EMP_CODE,
    CAST(EAM_CREATED_ON AS DATE) AS AttendanceDate,
    COUNT(*) AS RawPunchCount,
    MIN(EAM_CREATED_ON) AS FirstPunch,
    MAX(EAM_CREATED_ON) AS LastPunch
FROM dbo.TBL_CIP_ATTENDANCE_MASTER
GROUP BY EAM_EMP_CODE, CAST(EAM_CREATED_ON AS DATE)
HAVING COUNT(*) > 2
ORDER BY AttendanceDate DESC, RawPunchCount DESC;
GO

/* Latest backups available for manual rollback. */
SELECT TOP (10)
    BACKUP_ID,
    PROCEDURE_NAME,
    BACKED_UP_ON,
    BACKED_UP_BY
FROM dbo.CIP_PROCEDURE_DEPLOY_BACKUP
WHERE PROCEDURE_NAME IN
(
    'dbo.USP_GET_ATTENDANCE_API',
    'dbo.USP_GET_EMPLOYEE_ATTENDANCE_ALL'
)
ORDER BY BACKUP_ID DESC;
GO
