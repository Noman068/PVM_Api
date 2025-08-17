-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16

USE [pateint_visit_manager];
GO

IF OBJECT_ID('dbo.Doctor_GetAll','P') IS NOT NULL DROP PROCEDURE dbo.Doctor_GetAll;
GO
CREATE PROCEDURE dbo.Doctor_GetAll
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, FirstName, LastName, Specialty FROM dbo.Doctors;
END
GO

IF OBJECT_ID('dbo.Doctor_GetById','P') IS NOT NULL DROP PROCEDURE dbo.Doctor_GetById;
GO
CREATE PROCEDURE dbo.Doctor_GetById @Id INT
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, FirstName, LastName, Specialty FROM dbo.Doctors WHERE Id=@Id;
END
GO

IF OBJECT_ID('dbo.Doctor_Create','P') IS NOT NULL DROP PROCEDURE dbo.Doctor_Create;
GO
CREATE PROCEDURE dbo.Doctor_Create @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Specialty NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.Doctors (FirstName, LastName, Specialty)
	VALUES (@FirstName, @LastName, @Specialty);
	SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewId;
END
GO

IF OBJECT_ID('dbo.Doctor_Update','P') IS NOT NULL DROP PROCEDURE dbo.Doctor_Update;
GO
CREATE PROCEDURE dbo.Doctor_Update @Id INT, @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Specialty NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	UPDATE dbo.Doctors SET FirstName=@FirstName, LastName=@LastName, Specialty=@Specialty WHERE Id=@Id;
	SELECT @@ROWCOUNT AS Affected;
END
GO

IF OBJECT_ID('dbo.Doctor_Delete','P') IS NOT NULL DROP PROCEDURE dbo.Doctor_Delete;
GO
CREATE PROCEDURE dbo.Doctor_Delete @Id INT
AS
BEGIN
	SET NOCOUNT ON;
	DELETE FROM dbo.Doctors WHERE Id=@Id;
	SELECT @@ROWCOUNT AS Affected;
END
GO
