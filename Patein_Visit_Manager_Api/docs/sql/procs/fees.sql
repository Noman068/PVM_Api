-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16

USE [pateint_visit_manager];
GO

IF OBJECT_ID('dbo.Fee_GetAll','P') IS NOT NULL DROP PROCEDURE dbo.Fee_GetAll;
GO
CREATE PROCEDURE dbo.Fee_GetAll
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, VisitType, Price FROM dbo.Fees;
END
GO

IF OBJECT_ID('dbo.Fee_GetByType','P') IS NOT NULL DROP PROCEDURE dbo.Fee_GetByType;
GO
CREATE PROCEDURE dbo.Fee_GetByType @VisitType NVARCHAR(50)
AS
BEGIN
	SET NOCOUNT ON;
	SELECT TOP 1 Id, VisitType, Price FROM dbo.Fees WHERE VisitType=@VisitType;
END
GO
