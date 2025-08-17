CREATE OR ALTER PROCEDURE Visit_Redo
    @VisitId INT
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @HID INT, @Action NVARCHAR(20), @Before NVARCHAR(MAX), @After NVARCHAR(MAX);
    SELECT TOP 1 @HID = Id, @Action = Action, @Before = BeforeJson, @After = AfterJson
    FROM VisitHistory
    WHERE VisitId = @VisitId AND Undone = 1
    ORDER BY Id DESC;

    IF @HID IS NULL BEGIN SELECT 0; RETURN; END

    IF @Action = 'Create'
    BEGIN
        -- Redo create = recreate from after
        DECLARE @PatientId INT = JSON_VALUE(@After, '$.Visit.PatientId');
        DECLARE @DoctorId INT = JSON_VALUE(@After, '$.Visit.DoctorId');
        DECLARE @VisitDate DATETIME2 = JSON_VALUE(@After, '$.Visit.VisitDate');
        DECLARE @VisitType NVARCHAR(200) = JSON_VALUE(@After, '$.Visit.VisitType');
        DECLARE @Notes NVARCHAR(MAX) = JSON_VALUE(@After, '$.Visit.Notes');
        DECLARE @Duration INT = JSON_VALUE(@After, '$.Visit.DurationMinutes');
        DECLARE @PFirst NVARCHAR(100) = JSON_VALUE(@After, '$.Patient.FirstName');
        DECLARE @PLast NVARCHAR(100) = JSON_VALUE(@After, '$.Patient.LastName');
        DECLARE @PPhone NVARCHAR(50) = JSON_VALUE(@After, '$.Patient.Phone');
        DECLARE @PEmail NVARCHAR(256) = JSON_VALUE(@After, '$.Patient.Email');
        DECLARE @DFirst NVARCHAR(100) = JSON_VALUE(@After, '$.Doctor.FirstName');
        DECLARE @DLast NVARCHAR(100) = JSON_VALUE(@After, '$.Doctor.LastName');
        DECLARE @DSpec NVARCHAR(200) = JSON_VALUE(@After, '$.Doctor.Specialty');
        EXEC Patient_Update @Id = @PatientId, @FirstName = @PFirst, @LastName = @PLast, @Phone = @PPhone, @Email = @PEmail;
        EXEC Doctor_Update @Id = @DoctorId, @FirstName = @DFirst, @LastName = @DLast, @Specialty = @DSpec;
        EXEC Visit_Create @PatientId = @PatientId, @DoctorId = @DoctorId, @VisitDate = @VisitDate, @VisitType = @VisitType, @Notes = @Notes, @DurationMinutes = @Duration;
    END
    ELSE IF @Action = 'Update'
    BEGIN
        -- Redo update = apply after
        DECLARE @PatientId2 INT = JSON_VALUE(@After, '$.Visit.PatientId');
        DECLARE @DoctorId2 INT = JSON_VALUE(@After, '$.Visit.DoctorId');
        DECLARE @VisitDate2 DATETIME2 = JSON_VALUE(@After, '$.Visit.VisitDate');
        DECLARE @VisitType2 NVARCHAR(200) = JSON_VALUE(@After, '$.Visit.VisitType');
        DECLARE @Notes2 NVARCHAR(MAX) = JSON_VALUE(@After, '$.Visit.Notes');
        DECLARE @Duration2 INT = JSON_VALUE(@After, '$.Visit.DurationMinutes');
        DECLARE @PFirst2 NVARCHAR(100) = JSON_VALUE(@After, '$.Patient.FirstName');
        DECLARE @PLast2 NVARCHAR(100) = JSON_VALUE(@After, '$.Patient.LastName');
        DECLARE @PPhone2 NVARCHAR(50) = JSON_VALUE(@After, '$.Patient.Phone');
        DECLARE @PEmail2 NVARCHAR(256) = JSON_VALUE(@After, '$.Patient.Email');
        DECLARE @DFirst2 NVARCHAR(100) = JSON_VALUE(@After, '$.Doctor.FirstName');
        DECLARE @DLast2 NVARCHAR(100) = JSON_VALUE(@After, '$.Doctor.LastName');
        DECLARE @DSpec2 NVARCHAR(200) = JSON_VALUE(@After, '$.Doctor.Specialty');
        EXEC Patient_Update @Id = @PatientId2, @FirstName = @PFirst2, @LastName = @PLast2, @Phone = @PPhone2, @Email = @PEmail2;
        EXEC Doctor_Update @Id = @DoctorId2, @FirstName = @DFirst2, @LastName = @DLast2, @Specialty = @DSpec2;
        EXEC Visit_Update @Id = @VisitId, @PatientId = @PatientId2, @DoctorId = @DoctorId2, @VisitDate = @VisitDate2, @VisitType = @VisitType2, @Notes = @Notes2, @DurationMinutes = @Duration2;
    END
    ELSE IF @Action = 'Delete'
    BEGIN
        -- Redo delete = delete again
        EXEC Visit_Delete @Id = @VisitId;
    END

    UPDATE VisitHistory SET Undone = 0 WHERE Id = @HID;
    SELECT 1;
END


