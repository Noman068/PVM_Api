CREATE OR ALTER PROCEDURE Visit_Undo
    @VisitId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @HID INT, @Action NVARCHAR(20), @Before NVARCHAR(MAX), @After NVARCHAR(MAX);
    SELECT TOP 1 @HID = Id, @Action = Action, @Before = BeforeJson, @After = AfterJson
    FROM VisitHistory
    WHERE VisitId = @VisitId AND Undone = 0
    ORDER BY Id DESC;

    IF @HID IS NULL BEGIN SELECT 0; RETURN; END

    IF @Action = 'Create'
    BEGIN
        -- Undo create = delete visit
        EXEC Visit_Delete @Id = @VisitId;
    END
    ELSE IF @Action = 'Update'
    BEGIN
        -- Undo update = restore before (including patient/doctor fields)
        DECLARE @PatientId INT = JSON_VALUE(@Before, '$.Visit.PatientId');
        DECLARE @DoctorId INT = JSON_VALUE(@Before, '$.Visit.DoctorId');
        DECLARE @VisitDate DATETIME2 = JSON_VALUE(@Before, '$.Visit.VisitDate');
        DECLARE @VisitType NVARCHAR(200) = JSON_VALUE(@Before, '$.Visit.VisitType');
        DECLARE @Notes NVARCHAR(MAX) = JSON_VALUE(@Before, '$.Visit.Notes');
        DECLARE @Duration INT = JSON_VALUE(@Before, '$.Visit.DurationMinutes');
        DECLARE @PFirst NVARCHAR(100) = JSON_VALUE(@Before, '$.Patient.FirstName');
        DECLARE @PLast NVARCHAR(100) = JSON_VALUE(@Before, '$.Patient.LastName');
        DECLARE @PPhone NVARCHAR(50) = JSON_VALUE(@Before, '$.Patient.Phone');
        DECLARE @PEmail NVARCHAR(256) = JSON_VALUE(@Before, '$.Patient.Email');
        DECLARE @DFirst NVARCHAR(100) = JSON_VALUE(@Before, '$.Doctor.FirstName');
        DECLARE @DLast NVARCHAR(100) = JSON_VALUE(@Before, '$.Doctor.LastName');
        DECLARE @DSpec NVARCHAR(200) = JSON_VALUE(@Before, '$.Doctor.Specialty');
        EXEC Patient_Update @Id = @PatientId, @FirstName = @PFirst, @LastName = @PLast, @Phone = @PPhone, @Email = @PEmail;
        EXEC Doctor_Update @Id = @DoctorId, @FirstName = @DFirst, @LastName = @DLast, @Specialty = @DSpec;
        EXEC Visit_Update @Id = @VisitId, @PatientId = @PatientId, @DoctorId = @DoctorId, @VisitDate = @VisitDate, @VisitType = @VisitType, @Notes = @Notes, @DurationMinutes = @Duration;
    END
    ELSE IF @Action = 'Delete'
    BEGIN
        -- Undo delete = recreate from before
        DECLARE @PatientId2 INT = JSON_VALUE(@Before, '$.Visit.PatientId');
        DECLARE @DoctorId2 INT = JSON_VALUE(@Before, '$.Visit.DoctorId');
        DECLARE @VisitDate2 DATETIME2 = JSON_VALUE(@Before, '$.Visit.VisitDate');
        DECLARE @VisitType2 NVARCHAR(200) = JSON_VALUE(@Before, '$.Visit.VisitType');
        DECLARE @Notes2 NVARCHAR(MAX) = JSON_VALUE(@Before, '$.Visit.Notes');
        DECLARE @Duration2 INT = JSON_VALUE(@Before, '$.Visit.DurationMinutes');
        DECLARE @PFirst2 NVARCHAR(100) = JSON_VALUE(@Before, '$.Patient.FirstName');
        DECLARE @PLast2 NVARCHAR(100) = JSON_VALUE(@Before, '$.Patient.LastName');
        DECLARE @PPhone2 NVARCHAR(50) = JSON_VALUE(@Before, '$.Patient.Phone');
        DECLARE @PEmail2 NVARCHAR(256) = JSON_VALUE(@Before, '$.Patient.Email');
        DECLARE @DFirst2 NVARCHAR(100) = JSON_VALUE(@Before, '$.Doctor.FirstName');
        DECLARE @DLast2 NVARCHAR(100) = JSON_VALUE(@Before, '$.Doctor.LastName');
        DECLARE @DSpec2 NVARCHAR(200) = JSON_VALUE(@Before, '$.Doctor.Specialty');
        EXEC Patient_Update @Id = @PatientId2, @FirstName = @PFirst2, @LastName = @PLast2, @Phone = @PPhone2, @Email = @PEmail2;
        EXEC Doctor_Update @Id = @DoctorId2, @FirstName = @DFirst2, @LastName = @DLast2, @Specialty = @DSpec2;
        EXEC Visit_Create @PatientId = @PatientId2, @DoctorId = @DoctorId2, @VisitDate = @VisitDate2, @VisitType = @VisitType2, @Notes = @Notes2, @DurationMinutes = @Duration2;
    END

    UPDATE VisitHistory SET Undone = 1 WHERE Id = @HID;
    SELECT 1;
END


