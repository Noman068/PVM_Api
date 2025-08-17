CREATE OR ALTER PROCEDURE Fee_GetByType
    @VisitType NVARCHAR(200)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT Id, VisitType, Price FROM Fees WHERE VisitType = @VisitType;
END


