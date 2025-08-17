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
CREATE PROCEDURE dbo.Patient_Create @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Phone NVARCHAR(50)=NULL, @Email NVARCHAR(100)=NULL, @PerformedBy NVARCHAR(200)=NULL, @Role NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	DECLARE @NewId INT;
	
	INSERT INTO dbo.Patients (FirstName, LastName, Phone, Email)
	VALUES (@FirstName, @LastName, @Phone, @Email);
	
	SET @NewId = SCOPE_IDENTITY();
	
	-- Add to history for undo/redo
	IF @PerformedBy IS NOT NULL
	BEGIN
		DECLARE @AfterJson NVARCHAR(MAX) = JSON_QUERY((
			SELECT @NewId AS Id, @FirstName AS FirstName, @LastName AS LastName, @Phone AS Phone, @Email AS Email
			FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
		));
		
		EXEC PatientHistory_Add @NewId, 'CREATE', NULL, @AfterJson, @PerformedBy, @Role;
	END
	
	SELECT @NewId AS NewId;
END
GO

IF OBJECT_ID('dbo.Patient_Update','P') IS NOT NULL DROP PROCEDURE dbo.Patient_Update;
GO
CREATE PROCEDURE dbo.Patient_Update @Id INT, @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Phone NVARCHAR(50)=NULL, @Email NVARCHAR(100)=NULL, @PerformedBy NVARCHAR(200)=NULL, @Role NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	DECLARE @BeforeJson NVARCHAR(MAX);
	DECLARE @AfterJson NVARCHAR(MAX);
	
	-- Get current state for history
	SELECT @BeforeJson = JSON_QUERY((
		SELECT Id, FirstName, LastName, Phone, Email
		FROM Patients WHERE Id = @Id
		FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
	));
	
	UPDATE dbo.Patients SET FirstName=@FirstName, LastName=@LastName, Phone=@Phone, Email=@Email WHERE Id=@Id;
	
	-- Get new state for history
	SELECT @AfterJson = JSON_QUERY((
		SELECT Id, FirstName, LastName, Phone, Email
		FROM Patients WHERE Id = @Id
		FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
	));
	
	-- Add to history for undo/redo
	IF @PerformedBy IS NOT NULL
	BEGIN
		EXEC PatientHistory_Add @Id, 'UPDATE', @BeforeJson, @AfterJson, @PerformedBy, @Role;
	END
	
	SELECT @@ROWCOUNT AS Affected;
END
GO

IF OBJECT_ID('dbo.Patient_Delete','P') IS NOT NULL DROP PROCEDURE dbo.Patient_Delete;
GO
CREATE PROCEDURE dbo.Patient_Delete @Id INT, @PerformedBy NVARCHAR(200)=NULL, @Role NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	DECLARE @BeforeJson NVARCHAR(MAX);
	
	-- Get current state for history
	SELECT @BeforeJson = JSON_QUERY((
		SELECT Id, FirstName, LastName, Phone, Email
		FROM Patients WHERE Id = @Id
		FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
	));
	
	DELETE FROM dbo.Patients WHERE Id=@Id;
	
	-- Add to history for undo/redo
	IF @PerformedBy IS NOT NULL
	BEGIN
		EXEC PatientHistory_Add @Id, 'DELETE', @BeforeJson, NULL, @PerformedBy, @Role;
	END
	
	SELECT @@ROWCOUNT AS Affected;
END
GO
