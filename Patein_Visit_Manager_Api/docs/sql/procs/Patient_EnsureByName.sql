CREATE OR ALTER PROCEDURE Patient_EnsureByName
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100),
    @Phone NVARCHAR(50) = NULL,
    @Email NVARCHAR(256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id INT;
    SELECT TOP 1 @Id = Id
    FROM Patients
    WHERE FirstName = @FirstName AND LastName = @LastName
    ORDER BY Id;

    IF @Id IS NULL
    BEGIN
        INSERT INTO Patients (FirstName, LastName, Phone, Email)
        VALUES (@FirstName, @LastName, @Phone, @Email);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE Patients
        SET Phone = COALESCE(@Phone, Phone),
            Email = COALESCE(@Email, Email)
        WHERE Id = @Id;
    END

    SELECT @Id;
END


