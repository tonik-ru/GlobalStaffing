ALTER   PROCEDURE [dbo].[spFindNftIncome] @id AS INTEGER = NULL
   ,@status AS INTEGER = NULL
   ,@transactionId AS INTEGER = NULL
AS
BEGIN
    DECLARE @ids TABLE (id INT);

    INSERT INTO @ids (id)
    SELECT n.id
    FROM dbo.nftIncome n
    WHERE (@id IS NOT NULL AND n.id = @id)
          OR
           (   @id IS NULL
               AND ((@status IS NULL OR n.status = @status) AND (@transactionId IS NULL OR n.transactionId = @transactionId)));

    SELECT n.* FROM dbo.nftIncome n INNER JOIN @ids i ON i.id = n.id;

    SELECT d.*, t.confirmStatus txConfirmStatus FROM dbo.nftIncomeDistribution d INNER JOIN @ids i ON i.id = d.nftIncomeId
	LEFT JOIN dbo.transactions t ON t.id = d.transactionId
	;
END;
GO

