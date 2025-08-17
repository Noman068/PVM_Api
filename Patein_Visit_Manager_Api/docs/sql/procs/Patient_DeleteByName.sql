CREATE OR ALTER PROCEDURE Patient_DeleteByName
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Id INT;
    SELECT TOP 1 @Id = Id FROM Patients WHERE FirstName = @FirstName AND LastName = @LastName ORDER BY Id;
    IF @Id IS NULL BEGIN SELECT 0; RETURN; END
    EXEC Patient_Delete @Id = @Id;
END


