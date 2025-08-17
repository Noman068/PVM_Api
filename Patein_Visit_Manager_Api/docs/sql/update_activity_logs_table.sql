-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16
-- Update ActivityLogs table to include Details and UserId columns

USE [pateint_visit_manager];
GO

-- Add Details column if it doesn't exist
IF COL_LENGTH('dbo.ActivityLogs', 'Details') IS NULL
BEGIN
    ALTER TABLE dbo.ActivityLogs ADD Details NVARCHAR(1000) NULL;
    PRINT 'Added Details column to ActivityLogs table.';
END
ELSE
BEGIN
    PRINT 'Details column already exists in ActivityLogs table.';
END

-- Add UserId column if it doesn't exist
IF COL_LENGTH('dbo.ActivityLogs', 'UserId') IS NULL
BEGIN
    ALTER TABLE dbo.ActivityLogs ADD UserId NVARCHAR(200) NULL;
    PRINT 'Added UserId column to ActivityLogs table.';
END
ELSE
BEGIN
    PRINT 'UserId column already exists in ActivityLogs table.';
END

-- Update the Activity_GetAll stored procedure
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Activity_GetAll]') AND type in (N'P', N'PC'))
    DROP PROCEDURE [dbo].[Activity_GetAll]
GO

CREATE PROCEDURE [dbo].[Activity_GetAll]
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, Action, Performed, Role, Timestamp, Details, UserId 
    FROM dbo.ActivityLogs 
    ORDER BY Timestamp DESC;
END
GO

PRINT 'ActivityLogs table and Activity_GetAll stored procedure updated successfully.';
