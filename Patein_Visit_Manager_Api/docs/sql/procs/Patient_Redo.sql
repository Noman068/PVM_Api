use pateint_visit_manager;
go

CREATE OR ALTER PROCEDURE Patient_Redo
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
    WHERE PatientId = @PatientId AND Undone = 1
    ORDER BY Id DESC;
    
    IF @HID IS NULL
    BEGIN
        RETURN 0; -- No action to redo
    END
    
    BEGIN TRANSACTION;
    
    BEGIN TRY
        IF @Action = 'CREATE'
        BEGIN
            -- Redo CREATE: Restore from AfterJson
            INSERT INTO Patients (Id, FirstName, LastName, Phone, Email)
            VALUES (
                JSON_VALUE(@AfterJson, '$.Id'),
                JSON_VALUE(@AfterJson, '$.FirstName'),
                JSON_VALUE(@AfterJson, '$.LastName'),
                JSON_VALUE(@AfterJson, '$.Phone'),
                JSON_VALUE(@AfterJson, '$.Email')
            );
        END
        ELSE IF @Action = 'UPDATE'
        BEGIN
            -- Redo UPDATE: Apply AfterJson
            UPDATE Patients 
            SET FirstName = JSON_VALUE(@AfterJson, '$.FirstName'),
                LastName = JSON_VALUE(@AfterJson, '$.LastName'),
                Phone = JSON_VALUE(@AfterJson, '$.Phone'),
                Email = JSON_VALUE(@AfterJson, '$.Email')
            WHERE Id = @PatientId;
        END
        ELSE IF @Action = 'DELETE'
        BEGIN
            -- Redo DELETE: Delete the patient
            DELETE FROM Patients WHERE Id = @PatientId;
        END
        
        -- Mark as redone
        UPDATE PatientHistory SET Undone = 0 WHERE Id = @HID;
        
        COMMIT TRANSACTION;
        RETURN 1; -- Success
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        RETURN 0; -- Failed
    END CATCH
END
