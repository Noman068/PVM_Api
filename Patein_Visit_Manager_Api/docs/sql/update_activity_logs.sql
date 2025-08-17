-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16
-- Description: Update ActivityLogs table to include Details and UserId fields

-- Add new columns to ActivityLogs table
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'ActivityLogs' AND COLUMN_NAME = 'Details')
BEGIN
    ALTER TABLE dbo.ActivityLogs ADD Details NVARCHAR(MAX) NULL;
END

IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'ActivityLogs' AND COLUMN_NAME = 'UserId')
BEGIN
    ALTER TABLE dbo.ActivityLogs ADD UserId NVARCHAR(100) NULL;
END

-- Update the Activity_GetAll stored procedure to include new fields
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Activity_GetAll]') AND type in (N'P', N'PC'))
BEGIN
    DROP PROCEDURE [dbo].[Activity_GetAll]
END

GO

CREATE PROCEDURE [dbo].[Activity_GetAll]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        Id,
        Action,
        Performed,
        Role,
        Timestamp,
        ISNULL(Details, '') as Details,
        ISNULL(UserId, '') as UserId
    FROM dbo.ActivityLogs
    ORDER BY Timestamp DESC;
END

GO

PRINT 'ActivityLogs table updated successfully with Details and UserId fields.';
PRINT 'Activity_GetAll stored procedure updated to include new fields.';

