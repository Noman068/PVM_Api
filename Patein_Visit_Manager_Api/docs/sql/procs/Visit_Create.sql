CREATE OR ALTER PROCEDURE Visit_Create
    @PatientId INT,
    @DoctorId INT,
    @VisitDate DATETIME2,
    @VisitType NVARCHAR(200),
    @Notes NVARCHAR(MAX) = NULL,
    @DurationMinutes INT,
    @Fee INT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO Visits (PatientId, DoctorId, VisitDate, VisitType, Notes, DurationMinutes, Fee)
    VALUES (@PatientId, @DoctorId, @VisitDate, @VisitType, @Notes, @DurationMinutes, @Fee);
    SELECT SCOPE_IDENTITY();
END


