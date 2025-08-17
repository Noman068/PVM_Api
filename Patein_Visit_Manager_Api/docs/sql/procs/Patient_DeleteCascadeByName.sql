CREATE OR ALTER PROCEDURE Patient_DeleteCascadeByName
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id INT;
    SELECT TOP 1 @Id = Id FROM Patients WHERE FirstName = @FirstName AND LastName = @LastName ORDER BY Id;
    IF @Id IS NULL BEGIN SELECT 0; RETURN; END

    BEGIN TRAN;
    BEGIN TRY
        DELETE FROM Visits WHERE PatientId = @Id;
        EXEC Patient_Delete @Id = @Id;
        COMMIT TRAN;
        SELECT 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRAN;
        THROW;
    END CATCH
END


