use pateint_visit_manager;
go

CREATE OR ALTER PROCEDURE Doctor_Undo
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
    WHERE DoctorId = @DoctorId AND Undone = 0
    ORDER BY Id DESC;
    
    IF @HID IS NULL
    BEGIN
        RETURN 0; -- No action to undo
    END
    
    BEGIN TRANSACTION;
    
    BEGIN TRY
        IF @Action = 'CREATE'
        BEGIN
            -- Undo CREATE: Delete the doctor
            DELETE FROM Doctors WHERE Id = @DoctorId;
        END
        ELSE IF @Action = 'UPDATE'
        BEGIN
            -- Undo UPDATE: Restore from BeforeJson
            UPDATE Doctors 
            SET FirstName = JSON_VALUE(@BeforeJson, '$.FirstName'),
                LastName = JSON_VALUE(@BeforeJson, '$.LastName'),
                Specialty = JSON_VALUE(@BeforeJson, '$.Specialty')
            WHERE Id = @DoctorId;
        END
        ELSE IF @Action = 'DELETE'
        BEGIN
            -- Undo DELETE: Restore from BeforeJson
            INSERT INTO Doctors (Id, FirstName, LastName, Specialty)
            VALUES (
                JSON_VALUE(@BeforeJson, '$.Id'),
                JSON_VALUE(@BeforeJson, '$.FirstName'),
                JSON_VALUE(@BeforeJson, '$.LastName'),
                JSON_VALUE(@BeforeJson, '$.Specialty')
            );
        END
        
        -- Mark as undone
        UPDATE DoctorHistory SET Undone = 1 WHERE Id = @HID;
        
        COMMIT TRANSACTION;
        RETURN 1; -- Success
    END TRY
    BEGIN CATCH
        ROLLBACK TRANSACTION;
        RETURN 0; -- Failed
    END CATCH
END
