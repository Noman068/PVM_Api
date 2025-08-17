use pateint_visit_manager;
go

CREATE OR ALTER PROCEDURE Patient_Undo
    @PatientId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @HID INT;
    DECLARE @Action NVARCHAR(20);
    DECLARE @BeforeJson NVARCHAR(MAX);
    DECLARE @AfterJson NVARCHAR(MAX);
    
    -- Get the most recent undone action for this patient
    SELECT TOP 1 
        @HID = Id,
        @Action = Action,
        @BeforeJson = BeforeJson,
        @AfterJson = AfterJson
    FROM PatientHistory
    WHERE PatientId = @PatientId AND Undone = 0
    ORDER BY Id DESC;
    
    IF @HID IS NULL
    BEGIN
        RETURN 0; -- No action to undo
    END
    
    BEGIN TRANSACTION;
    
    BEGIN TRY
        IF @Action = 'CREATE'
        BEGIN
            -- Undo CREATE: Delete the patient
            DELETE FROM Patients WHERE Id = @PatientId;
        END
        ELSE IF @Action = 'UPDATE'
        BEGIN
            -- Undo UPDATE: Restore from BeforeJson
            UPDATE Patients 
            SET FirstName = JSON_VALUE(@BeforeJson, '$.FirstName'),
                LastName = JSON_VALUE(@BeforeJson, '$.LastName'),
                Phone = JSON_VALUE(@BeforeJson, '$.Phone'),
                Email = JSON_VALUE(@BeforeJson, '$.Email')
            WHERE Id = @PatientId;
        END
        ELSE IF @Action = 'DELETE'
        BEGIN
            -- Undo DELETE: Restore from BeforeJson
            INSERT INTO Patients (Id, FirstName, LastName, Phone, Email)
            VALUES (
                JSON_VALUE(@BeforeJson, '$.Id'),
                JSON_VALUE(@BeforeJson, '$.FirstName'),
                JSON_VALUE(@BeforeJson, '$.LastName'),
                JSON_VALUE(@BeforeJson, '$.Phone'),
                JSON_VALUE(@BeforeJson, '$.Email')
            );
        END
        
        -- Mark as undone
        UPDATE PatientHistory SET Undone = 1 WHERE Id = @HID;
        
        COMMIT TRANSACTION;
        RETURN 1; -- Success
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        RETURN 0; -- Failed
    END CATCH
END
