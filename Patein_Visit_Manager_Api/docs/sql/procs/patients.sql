-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16

USE [pateint_visit_manager];
GO

IF OBJECT_ID('dbo.Patient_GetAll','P') IS NOT NULL DROP PROCEDURE dbo.Patient_GetAll;
GO
CREATE PROCEDURE dbo.Patient_GetAll
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, FirstName, LastName, Phone, Email FROM dbo.Patients;
END
GO

IF OBJECT_ID('dbo.Patient_GetById','P') IS NOT NULL DROP PROCEDURE dbo.Patient_GetById;
GO
CREATE PROCEDURE dbo.Patient_GetById @Id INT
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, FirstName, LastName, Phone, Email FROM dbo.Patients WHERE Id=@Id;
END
GO

IF OBJECT_ID('dbo.Patient_Create','P') IS NOT NULL DROP PROCEDURE dbo.Patient_Create;
GO
CREATE PROCEDURE dbo.Patient_Create @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Phone NVARCHAR(50)=NULL, @Email NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.Patients (FirstName, LastName, Phone, Email)
	VALUES (@FirstName, @LastName, @Phone, @Email);
	SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewId;
END
GO

IF OBJECT_ID('dbo.Patient_Update','P') IS NOT NULL DROP PROCEDURE dbo.Patient_Update;
GO
CREATE PROCEDURE dbo.Patient_Update @Id INT, @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Phone NVARCHAR(50)=NULL, @Email NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	UPDATE dbo.Patients SET FirstName=@FirstName, LastName=@LastName, Phone=@Phone, Email=@Email WHERE Id=@Id;
	SELECT @@ROWCOUNT AS Affected;
END
GO

IF OBJECT_ID('dbo.Patient_Delete','P') IS NOT NULL DROP PROCEDURE dbo.Patient_Delete;
GO
CREATE PROCEDURE dbo.Patient_Delete @Id INT
AS
BEGIN
	SET NOCOUNT ON;
	DELETE FROM dbo.Patients WHERE Id=@Id;
	SELECT @@ROWCOUNT AS Affected;
END
GO
