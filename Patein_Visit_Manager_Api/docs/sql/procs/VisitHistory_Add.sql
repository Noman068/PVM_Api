CREATE OR ALTER PROCEDURE VisitHistory_Add
    @VisitId INT,
    @Action NVARCHAR(20),
    @BeforeJson NVARCHAR(MAX) = NULL,
    @AfterJson NVARCHAR(MAX) = NULL,
    @PerformedBy NVARCHAR(200),
    @Role NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO VisitHistory (VisitId, Action, BeforeJson, AfterJson, PerformedBy, Role, Timestamp, Undone)
    VALUES (@VisitId, @Action, @BeforeJson, @AfterJson, @PerformedBy, @Role, SYSUTCDATETIME(), 0);
    SELECT SCOPE_IDENTITY();
END


