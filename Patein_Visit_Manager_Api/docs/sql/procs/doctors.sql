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
CREATE PROCEDURE dbo.Doctor_Create @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Specialty NVARCHAR(100)=NULL, @PerformedBy NVARCHAR(200)=NULL, @Role NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	DECLARE @NewId INT;
	
	INSERT INTO dbo.Doctors (FirstName, LastName, Specialty)
	VALUES (@FirstName, @LastName, @Specialty);
	
	SET @NewId = SCOPE_IDENTITY();
	
	-- Add to history for undo/redo
	IF @PerformedBy IS NOT NULL
	BEGIN
		DECLARE @AfterJson NVARCHAR(MAX) = JSON_QUERY((
			SELECT @NewId AS Id, @FirstName AS FirstName, @LastName AS LastName, @Specialty AS Specialty
			FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
		));
		
		EXEC DoctorHistory_Add @NewId, 'CREATE', NULL, @AfterJson, @PerformedBy, @Role;
	END
	
	SELECT @NewId AS NewId;
END
GO

IF OBJECT_ID('dbo.Doctor_Update','P') IS NOT NULL DROP PROCEDURE dbo.Doctor_Update;
GO
CREATE PROCEDURE dbo.Doctor_Update @Id INT, @FirstName NVARCHAR(100), @LastName NVARCHAR(100), @Specialty NVARCHAR(100)=NULL, @PerformedBy NVARCHAR(200)=NULL, @Role NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	DECLARE @BeforeJson NVARCHAR(MAX);
	DECLARE @AfterJson NVARCHAR(MAX);
	
	-- Get current state for history
	SELECT @BeforeJson = JSON_QUERY((
		SELECT Id, FirstName, LastName, Specialty
		FROM Doctors WHERE Id = @Id
		FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
	));
	
	UPDATE dbo.Doctors SET FirstName=@FirstName, LastName=@LastName, Specialty=@Specialty WHERE Id=@Id;
	
	-- Get new state for history
	SELECT @AfterJson = JSON_QUERY((
		SELECT Id, FirstName, LastName, Specialty
		FROM Doctors WHERE Id = @Id
		FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
	));
	
	-- Add to history for undo/redo
	IF @PerformedBy IS NOT NULL
	BEGIN
		EXEC DoctorHistory_Add @Id, 'UPDATE', @BeforeJson, @AfterJson, @PerformedBy, @Role;
	END
	
	SELECT @@ROWCOUNT AS Affected;
END
GO

IF OBJECT_ID('dbo.Doctor_Delete','P') IS NOT NULL DROP PROCEDURE dbo.Doctor_Delete;
GO
CREATE PROCEDURE dbo.Doctor_Delete @Id INT, @PerformedBy NVARCHAR(200)=NULL, @Role NVARCHAR(100)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	DECLARE @BeforeJson NVARCHAR(MAX);
	
	-- Get current state for history
	SELECT @BeforeJson = JSON_QUERY((
		SELECT Id, FirstName, LastName, Specialty
		FROM Doctors WHERE Id = @Id
		FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
	));
	
	DELETE FROM dbo.Doctors WHERE Id=@Id;
	
	-- Add to history for undo/redo
	IF @PerformedBy IS NOT NULL
	BEGIN
		EXEC DoctorHistory_Add @Id, 'DELETE', @BeforeJson, NULL, @PerformedBy, @Role;
	END
	
	SELECT @@ROWCOUNT AS Affected;
END
GO
