CREATE OR ALTER PROCEDURE Visit_GetConflicts
    @PatientId INT,
    @VisitDate DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    
    -- Check for visits within 30 minutes of the proposed visit date
    -- This includes visits that start 30 minutes before or after the proposed visit
    SELECT Id, PatientId, DoctorId, VisitDate, VisitType, Notes, DurationMinutes, Fee
    FROM Visits 
    WHERE PatientId = @PatientId 
    AND VisitDate BETWEEN DATEADD(MINUTE, -30, @VisitDate) AND DATEADD(MINUTE, 30, @VisitDate)
    ORDER BY VisitDate;
END
