

IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[Activity_GetAll]') AND type in (N'P', N'PC'))
BEGIN
    DROP PROCEDURE [dbo].[Activity_GetAll]
END

GO

CREATE PROCEDURE [dbo].[Activity_GetAll]
AS
BEGIN
    SET NOCOUNT ON;
    
    SELECT 
        Id,
        Action,
        Performed,
        Role,
        Timestamp,
        ISNULL(Details, '') as Details,
        ISNULL(UserId, '') as UserId
    FROM dbo.ActivityLogs
    ORDER BY Timestamp DESC;
END

GO


