use pateint_visit_manager;
go

CREATE OR ALTER PROCEDURE Doctor_DeleteCascadeByName
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id INT;
    DECLARE @Result INT = 0;
    
    SELECT TOP 1 @Id = Id FROM Doctors WHERE FirstName = @FirstName AND LastName = @LastName ORDER BY Id;
    IF @Id IS NULL 
    BEGIN 
        SELECT @Result; 
        RETURN; 
    END

    BEGIN TRAN;
    BEGIN TRY
        DELETE FROM Visits WHERE DoctorId = @Id;
        DELETE FROM dbo.Doctors WHERE Id = @Id;
        COMMIT TRAN;
        SET @Result = 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        SET @Result = 0;
    END CATCH
    
    SELECT @Result;
END


