CREATE OR ALTER PROCEDURE Doctor_EnsureByName
    @FirstName NVARCHAR(100),
    @LastName NVARCHAR(100),
    @Specialty NVARCHAR(200) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @Id INT;
    SELECT TOP 1 @Id = Id
    FROM Doctors
    WHERE FirstName = @FirstName AND LastName = @LastName
    ORDER BY Id;

    IF @Id IS NULL
    BEGIN
        INSERT INTO Doctors (FirstName, LastName, Specialty)
        VALUES (@FirstName, @LastName, @Specialty);
        SET @Id = SCOPE_IDENTITY();
    END
    ELSE
    BEGIN
        UPDATE Doctors
        SET Specialty = COALESCE(@Specialty, Specialty)
        WHERE Id = @Id;
    END

    SELECT @Id;
END


