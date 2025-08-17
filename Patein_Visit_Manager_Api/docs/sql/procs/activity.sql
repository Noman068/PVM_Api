-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16

USE [pateint_visit_manager];
GO

IF OBJECT_ID('dbo.Activity_GetAll','P') IS NOT NULL DROP PROCEDURE dbo.Activity_GetAll;
GO
CREATE PROCEDURE dbo.Activity_GetAll
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, Action, Performed, Role, Timestamp, Details, UserId FROM dbo.ActivityLogs ORDER BY Timestamp DESC;
END
GO





