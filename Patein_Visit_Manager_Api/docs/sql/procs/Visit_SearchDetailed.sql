CREATE OR ALTER PROCEDURE Visit_SearchDetailed
    @PatientName NVARCHAR(200) = NULL,
    @DoctorName NVARCHAR(200) = NULL,
    @DateFrom DATE = NULL,
    @DateTo DATE = NULL,
    @Type NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;
    SELECT 
        v.Id,
        (p.FirstName + ' ' + p.LastName) AS PatientName,
        (d.FirstName + ' ' + d.LastName) AS DoctorName,
        v.VisitDate,
        v.VisitType,
        v.DurationMinutes,
        ISNULL(f.Price, 0) AS BaseFee,
        ISNULL(f.Price, 0) * v.DurationMinutes AS TotalFee
    FROM Visits v
    INNER JOIN Patients p ON p.Id = v.PatientId
    INNER JOIN Doctors d ON d.Id = v.DoctorId
    LEFT JOIN Fees f ON f.VisitType = v.VisitType
    WHERE (@PatientName IS NULL OR (p.FirstName + ' ' + p.LastName) LIKE '%' + @PatientName + '%')
      AND (@DoctorName IS NULL OR (d.FirstName + ' ' + d.LastName) LIKE '%' + @DoctorName + '%')
      AND (@Type IS NULL OR v.VisitType = @Type)
      AND (@DateFrom IS NULL OR CAST(v.VisitDate AS DATE) >= @DateFrom)
      AND (@DateTo IS NULL OR CAST(v.VisitDate AS DATE) <= @DateTo)
    ORDER BY v.VisitDate DESC, v.Id DESC;
END


