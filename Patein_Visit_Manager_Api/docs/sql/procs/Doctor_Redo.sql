use pateint_visit_manager;
go

CREATE OR ALTER PROCEDURE Doctor_Redo
    @DoctorId INT
AS
BEGIN
    SET NOCOUNT ON;
    
    DECLARE @HID INT;
    DECLARE @Action NVARCHAR(20);
    DECLARE @BeforeJson NVARCHAR(MAX);
    DECLARE @AfterJson NVARCHAR(MAX);
    
    -- Get the most recent undone action for this doctor
    SELECT TOP 1 
        @HID = Id,
        @Action = Action,
        @BeforeJson = BeforeJson,
        @AfterJson = AfterJson
    FROM DoctorHistory
    WHERE DoctorId = @DoctorId AND Undone = 1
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
            INSERT INTO Doctors (Id, FirstName, LastName, Specialty)
            VALUES (
                JSON_VALUE(@AfterJson, '$.Id'),
                JSON_VALUE(@AfterJson, '$.FirstName'),
                JSON_VALUE(@AfterJson, '$.LastName'),
                JSON_VALUE(@AfterJson, '$.Specialty')
            );
        END
        ELSE IF @Action = 'UPDATE'
        BEGIN
            -- Redo UPDATE: Apply AfterJson
            UPDATE Doctors 
            SET FirstName = JSON_VALUE(@AfterJson, '$.FirstName'),
                LastName = JSON_VALUE(@AfterJson, '$.LastName'),
                Specialty = JSON_VALUE(@AfterJson, '$.Specialty')
            WHERE Id = @DoctorId;
        END
        ELSE IF @Action = 'DELETE'
        BEGIN
            -- Redo DELETE: Delete the doctor
            DELETE FROM Doctors WHERE Id = @DoctorId;
        END
        
        -- Mark as redone
        UPDATE DoctorHistory SET Undone = 0 WHERE Id = @HID;
        
        COMMIT TRANSACTION;
        RETURN 1; -- Success
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        RETURN 0; -- Failed
    END CATCH
END
