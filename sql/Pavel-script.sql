ALTER   PROCEDURE [dbo].[spGetCustomerClosings]
	@id INT = null,
	@customerID INT = null,
	@confirmStatus INT = null
AS
BEGIN
	SET NOCOUNT ON;

	declare @idTable table (id int)

	INSERT INTO @idTable (id)
	SELECT cc.id
    FROM dbo.customerClosing cc
    WHERE (@id IS NULL OR cc.id = @id)
          AND (@confirmStatus IS NULL OR cc.confirmStatus = @confirmStatus OR (@confirmStatus = -1 AND cc.confirmStatus between 1 and 9 ))
		  AND (@customerID IS NULL OR cc.customerId =@customerID)

	SELECT * FROM dbo.customerClosing cc
	WHERE cc.id IN (SELECT ids.id FROM @idTable ids);

	SELECT * FROM dbo.customerClosingDetails cd
	WHERE cd.customerClosingId IN (SELECT ids.id FROM @idTable ids);
END
