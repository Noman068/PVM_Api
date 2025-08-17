-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16

USE [pateint_visit_manager];
GO

IF OBJECT_ID('dbo.User_Create','P') IS NOT NULL DROP PROCEDURE dbo.User_Create;
GO
CREATE PROCEDURE dbo.User_Create @Username NVARCHAR(100), @Password NVARCHAR(200), @RoleId INT
AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.Users (Username, Password, RoleId)
	VALUES (@Username, @Password, @RoleId);
	SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewId;
END
GO

IF OBJECT_ID('dbo.User_GetByUsername','P') IS NOT NULL DROP PROCEDURE dbo.User_GetByUsername;
GO
CREATE PROCEDURE dbo.User_GetByUsername @Username NVARCHAR(100)
AS
BEGIN
	SET NOCOUNT ON;
	SELECT u.Id, u.Username, u.Password, r.Name AS Role 
	FROM dbo.Users u 
	JOIN dbo.Roles r ON u.RoleId = r.Id 
	WHERE u.Username=@Username;
END
GO
