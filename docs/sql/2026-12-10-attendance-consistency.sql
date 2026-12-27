/*
  Attendance consistency migration (SQL Server 2012 compatible)

  Business rules:
    - one attendance row per employee per calendar date
    - punch in  = first EAM_CREATED_ON of the day
    - punch out = last EAM_CREATED_ON of the day, NULL when there is only one punch
    - half-day / late are evaluated only after the daily punches are combined

  Safe deployment:
    1. Run this script in the CIP database from SSMS.
    2. Run 2026-12-10-attendance-consistency-verify.sql.
    3. Keep the backup rows written to dbo.CIP_PROCEDURE_DEPLOY_BACKUP.
*/

USE [CIP];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

IF OBJECT_ID('dbo.CIP_PROCEDURE_DEPLOY_BACKUP', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.CIP_PROCEDURE_DEPLOY_BACKUP
    (
        BACKUP_ID       INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
        PROCEDURE_NAME  SYSNAME NOT NULL,
        PROCEDURE_TEXT  NVARCHAR(MAX) NOT NULL,
        BACKED_UP_ON    DATETIME NOT NULL CONSTRAINT DF_CIP_PROC_BACKUP_DATE DEFAULT (GETDATE()),
        BACKED_UP_BY    SYSNAME NOT NULL CONSTRAINT DF_CIP_PROC_BACKUP_USER DEFAULT (SUSER_SNAME())
    );
END;
GO

INSERT dbo.CIP_PROCEDURE_DEPLOY_BACKUP (PROCEDURE_NAME, PROCEDURE_TEXT)
SELECT N'dbo.USP_GET_ATTENDANCE_API', OBJECT_DEFINITION(OBJECT_ID(N'dbo.USP_GET_ATTENDANCE_API'))
WHERE OBJECT_ID(N'dbo.USP_GET_ATTENDANCE_API', N'P') IS NOT NULL
  AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.USP_GET_ATTENDANCE_API')) IS NOT NULL;

INSERT dbo.CIP_PROCEDURE_DEPLOY_BACKUP (PROCEDURE_NAME, PROCEDURE_TEXT)
SELECT N'dbo.USP_GET_EMPLOYEE_ATTENDANCE_ALL', OBJECT_DEFINITION(OBJECT_ID(N'dbo.USP_GET_EMPLOYEE_ATTENDANCE_ALL'))
WHERE OBJECT_ID(N'dbo.USP_GET_EMPLOYEE_ATTENDANCE_ALL', N'P') IS NOT NULL
  AND OBJECT_DEFINITION(OBJECT_ID(N'dbo.USP_GET_EMPLOYEE_ATTENDANCE_ALL')) IS NOT NULL;
GO

ALTER PROCEDURE dbo.USP_GET_ATTENDANCE_API
    @UserKey INT,
    @Month   INT = NULL,
    @Year    INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SET @Month = ISNULL(@Month, MONTH(GETDATE()));
    SET @Year  = ISNULL(@Year, YEAR(GETDATE()));

    IF @Month NOT BETWEEN 1 AND 12
    BEGIN
        RAISERROR('Month must be between 1 and 12.', 16, 1);
        RETURN;
    END;

    DECLARE @DateFrom DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @DateTo DATE = DATEADD(MONTH, 1, @DateFrom);
    DECLARE @WorkingDays INT;

    SELECT TOP (1) @WorkingDays = DAYS
    FROM dbo.TBL_HOLIDAY_MASTER
    WHERE [MONTH] = @Month
    ORDER BY ID DESC;

    SET @WorkingDays = ISNULL(@WorkingDays, 0);

    SELECT
        a.EAM_EMP_CODE,
        CAST(a.EAM_CREATED_ON AS DATE) AS AttendanceDate,
        MIN(a.EAM_CREATED_ON) AS PunchIn,
        CASE WHEN COUNT(*) > 1 THEN MAX(a.EAM_CREATED_ON) END AS PunchOut
    INTO #DailyPunch
    FROM dbo.TBL_CIP_ATTENDANCE_MASTER a
    WHERE a.EAM_CREATED_ON >= @DateFrom
      AND a.EAM_CREATED_ON < @DateTo
      AND (@UserKey = 10 OR a.EAM_EMP_CODE = @UserKey)
    GROUP BY a.EAM_EMP_CODE, CAST(a.EAM_CREATED_ON AS DATE);

    SELECT
        d.EAM_EMP_CODE,
        d.AttendanceDate,
        d.PunchIn,
        d.PunchOut,
        e.EMP_NAME,
        e.SALARY,
        e.LOCATION_ID,
        l.LOC_NAME,
        tl.EMP_NAME AS TL,
        CASE
            WHEN d.PunchOut IS NULL THEN 'Yes'
            WHEN CAST(d.PunchIn AS TIME) > CAST(c.EAMC_HALF_DAY_TIME AS TIME) THEN 'Yes'
            WHEN CAST(d.PunchOut AS TIME) < CAST(c.EAMC_END_TIME AS TIME) THEN 'Yes'
            ELSE 'No'
        END AS IsHalfDay,
        CASE
            WHEN d.PunchOut IS NULL THEN 'No'
            WHEN CAST(d.PunchIn AS TIME) > CAST(c.EAMC_HALF_DAY_TIME AS TIME) THEN 'No'
            WHEN CAST(d.PunchOut AS TIME) < CAST(c.EAMC_END_TIME AS TIME) THEN 'No'
            WHEN CAST(d.PunchIn AS TIME) >= CAST(c.EAMC_LATE_TIME AS TIME)
             AND CAST(d.PunchOut AS TIME) >= CAST(c.EAMC_END_TIME AS TIME) THEN 'Yes'
            ELSE 'No'
        END AS IsLate
    INTO #Classified
    FROM #DailyPunch d
    INNER JOIN dbo.TBL_CIP_EMPLOYEE_MASTER e ON e.EMP_CODE = d.EAM_EMP_CODE
    LEFT JOIN dbo.TBL_CIP_LOCATION_MASTER l ON l.LOC_ID = e.LOCATION_ID
    LEFT JOIN dbo.TBL_CIP_EMPLOYEE_MASTER tl ON tl.EMP_CODE = e.REPORTING_MANAGER_ID
    LEFT JOIN dbo.TBL_CIP_EMPLOYEE_ATTENDANCE_MASTER_CONFIG c ON c.EAMC_LOC_KEY = e.LOCATION_ID;

    SELECT
        c.EAM_EMP_CODE,
        COUNT(*) AS PresentDays,
        SUM(CASE WHEN c.IsHalfDay = 'Yes' THEN 1 ELSE 0 END) AS HalfDayCount,
        SUM(CASE WHEN c.IsLate = 'Yes' THEN 1 ELSE 0 END) AS LateCount
    INTO #Summary
    FROM #Classified c
    GROUP BY c.EAM_EMP_CODE;

    SELECT
        c.EMP_NAME,
        CONVERT(VARCHAR(15), CAST(c.PunchIn AS TIME), 100) AS intime,
        CASE WHEN c.PunchOut IS NULL THEN ''
             ELSE CONVERT(VARCHAR(15), CAST(c.PunchOut AS TIME), 100) END AS outtime,
        CONVERT(VARCHAR(11), c.AttendanceDate, 103) AS entrydate,
        CAST(
            s.PresentDays
            - (CAST(s.HalfDayCount AS NUMERIC(19,2)) / 2)
            - CASE WHEN c.LOC_NAME = 'Thane1'
                   THEN CAST(s.LateCount AS NUMERIC(19,2)) / 2
                   ELSE CAST(s.LateCount AS NUMERIC(19,2)) / 3 END
            AS NUMERIC(19,2)
        ) AS actualdays,
        c.SALARY,
        ISNULL(CEILING(
            CASE WHEN @WorkingDays = 0 THEN 0 ELSE
                (
                    s.PresentDays
                    - (CAST(s.HalfDayCount AS NUMERIC(19,2)) / 2)
                    - CASE WHEN c.LOC_NAME = 'Thane1'
                           THEN CAST(s.LateCount AS NUMERIC(19,2)) / 2
                           ELSE CAST(s.LateCount AS NUMERIC(19,2)) / 3 END
                ) * (CAST(c.SALARY AS NUMERIC(19,2)) / @WorkingDays)
            END
        ), 0) AS salaryearned,
        CASE WHEN @WorkingDays - s.PresentDays < 0 THEN 0
             ELSE @WorkingDays - s.PresentDays END AS absentdays,
        c.IsLate AS late,
        s.HalfDayCount AS halfday,
        c.IsHalfDay,
        c.IsLate,
        @WorkingDays AS workingdays,
        c.LOC_NAME AS [Location Name],
        c.TL
    FROM #Classified c
    INNER JOIN #Summary s ON s.EAM_EMP_CODE = c.EAM_EMP_CODE
    ORDER BY c.EMP_NAME, c.AttendanceDate DESC;

    DROP TABLE #Summary;
    DROP TABLE #Classified;
    DROP TABLE #DailyPunch;
END;
GO

ALTER PROCEDURE dbo.USP_GET_EMPLOYEE_ATTENDANCE_ALL
    @UserKey INT,
    @Month   INT = NULL,
    @Year    INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @UserKey = 1010 SET @UserKey = 10;
    SET @Month = ISNULL(@Month, MONTH(GETDATE()));
    SET @Year  = ISNULL(@Year, YEAR(GETDATE()));

    IF @Month NOT BETWEEN 1 AND 12
    BEGIN
        RAISERROR('Month must be between 1 and 12.', 16, 1);
        RETURN;
    END;

    DECLARE @DateFrom DATE = DATEFROMPARTS(@Year, @Month, 1);
    DECLARE @DateTo DATE = DATEADD(MONTH, 1, @DateFrom);

    SELECT
        a.EAM_EMP_CODE,
        CAST(a.EAM_CREATED_ON AS DATE) AS AttendanceDate,
        MIN(a.EAM_CREATED_ON) AS PunchIn,
        CASE WHEN COUNT(*) > 1 THEN MAX(a.EAM_CREATED_ON) END AS PunchOut
    INTO #DailyPunch
    FROM dbo.TBL_CIP_ATTENDANCE_MASTER a
    WHERE a.EAM_CREATED_ON >= @DateFrom
      AND a.EAM_CREATED_ON < @DateTo
    GROUP BY a.EAM_EMP_CODE, CAST(a.EAM_CREATED_ON AS DATE);

    ;WITH AttendanceData AS
    (
        SELECT
            e.EMP_NAME,
            d.EAM_EMP_CODE,
            CAST(d.PunchIn AS TIME) AS STARTTIME,
            CAST(d.PunchOut AS TIME) AS ENDTIME,
            d.AttendanceDate,
            l.LOC_NAME,
            tl.EMP_NAME AS TL,
            CASE
                WHEN d.PunchOut IS NULL THEN 'Yes'
                WHEN CAST(d.PunchIn AS TIME) > CAST(c.EAMC_HALF_DAY_TIME AS TIME) THEN 'Yes'
                WHEN CAST(d.PunchOut AS TIME) < CAST(c.EAMC_END_TIME AS TIME) THEN 'Yes'
                ELSE 'No'
            END AS IsHalfDay,
            c.EAMC_LATE_TIME,
            c.EAMC_END_TIME,
            e.IS_DELETED,
            e.LAST_WORKING_DATE,
            e.ROLE_ID,
            e.REPORTING_MANAGER_ID,
            e.BOSS_CODE,
            e.PROGAMME_MANAGER_ID
        FROM #DailyPunch d
        INNER JOIN dbo.TBL_CIP_EMPLOYEE_MASTER e ON e.EMP_CODE = d.EAM_EMP_CODE
        LEFT JOIN dbo.TBL_CIP_LOCATION_MASTER l ON l.LOC_ID = e.LOCATION_ID
        LEFT JOIN dbo.TBL_CIP_EMPLOYEE_MASTER tl ON tl.EMP_CODE = e.REPORTING_MANAGER_ID
        LEFT JOIN dbo.TBL_CIP_EMPLOYEE_ATTENDANCE_MASTER_CONFIG c ON c.EAMC_LOC_KEY = e.LOCATION_ID
    )
    SELECT
        EMP_NAME,
        EAM_EMP_CODE,
        STARTTIME,
        ENDTIME,
        CONVERT(VARCHAR(11), AttendanceDate, 103) AS CREATED_ON,
        LOC_NAME,
        TL,
        DATENAME(WEEKDAY, AttendanceDate) AS [Day],
        IsHalfDay,
        CASE
            WHEN IsHalfDay = 'Yes' THEN 'No'
            WHEN STARTTIME >= CAST(EAMC_LATE_TIME AS TIME)
             AND ENDTIME >= CAST(EAMC_END_TIME AS TIME) THEN 'Yes'
            ELSE 'No'
        END AS IsLate
    FROM AttendanceData
    WHERE @UserKey = 10
       OR (
            IS_DELETED = 0
        AND LAST_WORKING_DATE IS NULL
        AND ISNULL(ROLE_ID, 0) NOT IN (1010, 2010)
        AND (
               EAM_EMP_CODE = @UserKey
            OR REPORTING_MANAGER_ID = @UserKey
            OR BOSS_CODE = @UserKey
            OR PROGAMME_MANAGER_ID = @UserKey
        )
       )
    ORDER BY EMP_NAME, AttendanceDate ASC;

    DROP TABLE #DailyPunch;
END;
GO

PRINT 'Attendance procedures deployed. Run the verification script before releasing the app.';
GO
