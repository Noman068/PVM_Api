use pateint_visit_manager;
go

CREATE OR ALTER PROCEDURE DoctorHistory_Add
    @DoctorId INT,
    @Action NVARCHAR(20),
    @BeforeJson NVARCHAR(MAX) = NULL,
    @AfterJson NVARCHAR(MAX) = NULL,
    @PerformedBy NVARCHAR(200),
    @Role NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    
    INSERT INTO dbo.DoctorHistory (DoctorId, Action, BeforeJson, AfterJson, PerformedBy, Role, Timestamp, Undone)
    VALUES (@DoctorId, @Action, @BeforeJson, @AfterJson, @PerformedBy, @Role, SYSUTCDATETIME(), 0);
    
    SELECT SCOPE_IDENTITY() AS HistoryId;
END
