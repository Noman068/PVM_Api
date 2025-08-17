-- Author: Noman Nawaz Cheema
-- Date: 2025-08-16

USE [pateint_visit_manager];
GO

IF OBJECT_ID('dbo.Visit_GetAll','P') IS NOT NULL DROP PROCEDURE dbo.Visit_GetAll;
GO
CREATE PROCEDURE dbo.Visit_GetAll
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, PatientId, DoctorId, VisitDate, VisitType, Notes, DurationMinutes FROM dbo.Visits;
END
GO

IF OBJECT_ID('dbo.Visit_GetById','P') IS NOT NULL DROP PROCEDURE dbo.Visit_GetById;
GO
CREATE PROCEDURE dbo.Visit_GetById @Id INT
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, PatientId, DoctorId, VisitDate, VisitType, Notes, DurationMinutes FROM dbo.Visits WHERE Id=@Id;
END
GO

IF OBJECT_ID('dbo.Visit_Create','P') IS NOT NULL DROP PROCEDURE dbo.Visit_Create;
GO
CREATE PROCEDURE dbo.Visit_Create @PatientId INT, @DoctorId INT, @VisitDate DATETIME2, @VisitType NVARCHAR(50), @Notes NVARCHAR(1000)=NULL, @DurationMinutes INT
AS
BEGIN
	SET NOCOUNT ON;
	INSERT INTO dbo.Visits (PatientId, DoctorId, VisitDate, VisitType, Notes, DurationMinutes)
	VALUES (@PatientId, @DoctorId, @VisitDate, @VisitType, @Notes, @DurationMinutes);
	SELECT CAST(SCOPE_IDENTITY() AS INT) AS NewId;
END
GO

IF OBJECT_ID('dbo.Visit_Update','P') IS NOT NULL DROP PROCEDURE dbo.Visit_Update;
GO
CREATE PROCEDURE dbo.Visit_Update @Id INT, @PatientId INT, @DoctorId INT, @VisitDate DATETIME2, @VisitType NVARCHAR(50), @Notes NVARCHAR(1000)=NULL, @DurationMinutes INT
AS
BEGIN
	SET NOCOUNT ON;
	UPDATE dbo.Visits SET PatientId=@PatientId, DoctorId=@DoctorId, VisitDate=@VisitDate, VisitType=@VisitType, Notes=@Notes, DurationMinutes=@DurationMinutes WHERE Id=@Id;
	SELECT @@ROWCOUNT AS Affected;
END
GO

IF OBJECT_ID('dbo.Visit_Delete','P') IS NOT NULL DROP PROCEDURE dbo.Visit_Delete;
GO
CREATE PROCEDURE dbo.Visit_Delete @Id INT
AS
BEGIN
	SET NOCOUNT ON;
	DELETE FROM dbo.Visits WHERE Id=@Id;
	SELECT @@ROWCOUNT AS Affected;
END
GO

IF OBJECT_ID('dbo.Visit_Search','P') IS NOT NULL DROP PROCEDURE dbo.Visit_Search;
GO
CREATE PROCEDURE dbo.Visit_Search @PatientName NVARCHAR(200)=NULL, @DoctorName NVARCHAR(200)=NULL, @Date DATE=NULL, @Type NVARCHAR(50)=NULL
AS
BEGIN
	SET NOCOUNT ON;
	SELECT v.Id, v.PatientId, v.DoctorId, v.VisitDate, v.VisitType, v.Notes, v.DurationMinutes
	FROM dbo.Visits v
	JOIN dbo.Patients p ON v.PatientId = p.Id
	JOIN dbo.Doctors d ON v.DoctorId = d.Id
	WHERE (@PatientName IS NULL OR p.FirstName + ' ' + p.LastName LIKE '%' + @PatientName + '%')
	  AND (@DoctorName IS NULL OR d.FirstName + ' ' + d.LastName LIKE '%' + @DoctorName + '%')
	  AND (@Date IS NULL OR CAST(v.VisitDate AS DATE) = @Date)
	  AND (@Type IS NULL OR v.VisitType = @Type);
END
GO

IF OBJECT_ID('dbo.Visit_WeeklySummary','P') IS NOT NULL DROP PROCEDURE dbo.Visit_WeeklySummary;
GO
CREATE PROCEDURE dbo.Visit_WeeklySummary
AS
BEGIN
	SET NOCOUNT ON;
	SELECT Id, PatientId, DoctorId, VisitDate, VisitType, Notes, DurationMinutes
	FROM dbo.Visits
	WHERE VisitDate >= DATEADD(day, -7, SYSUTCDATETIME());
END
GO

IF OBJECT_ID('dbo.Visit_CountsByType','P') IS NOT NULL DROP PROCEDURE dbo.Visit_CountsByType;
GO
CREATE PROCEDURE dbo.Visit_CountsByType
AS
BEGIN
	SET NOCOUNT ON;
	SELECT VisitType, COUNT(*) AS Count FROM dbo.Visits GROUP BY VisitType;
END
GO

IF OBJECT_ID('dbo.Visit_ByPatientName','P') IS NOT NULL DROP PROCEDURE dbo.Visit_ByPatientName;
GO
CREATE PROCEDURE dbo.Visit_ByPatientName @PatientName NVARCHAR(200)
AS
BEGIN
	SET NOCOUNT ON;
	SELECT v.Id, v.PatientId, v.DoctorId, v.VisitDate, v.VisitType, v.Notes, v.DurationMinutes
	FROM dbo.Visits v JOIN dbo.Patients p ON v.PatientId = p.Id
	WHERE p.FirstName + ' ' + p.LastName = @PatientName;
END
GO
