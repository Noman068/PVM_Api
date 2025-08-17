use pateint_visit_manager;
GO

CREATE OR ALTER PROCEDURE PatientHistory_Add
    @PatientId INT,
    @Action NVARCHAR(20),
    @BeforeJson NVARCHAR(MAX) = NULL,
    @AfterJson NVARCHAR(MAX) = NULL,
    @PerformedBy NVARCHAR(200),
    @Role NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    INSERT INTO PatientHistory (PatientId, Action, BeforeJson, AfterJson, PerformedBy, Role, Timestamp, Undone)
    VALUES (@PatientId, @Action, @BeforeJson, @AfterJson, @PerformedBy, @Role, SYSUTCDATETIME(), 0);
    
    SELECT SCOPE_IDENTITY() AS HistoryId;
END
