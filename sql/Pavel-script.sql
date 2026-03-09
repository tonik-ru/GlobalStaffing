ALTER PROCEDURE [dbo].[spGetBBCoinBook]
	@id BIGINT = NULL
   ,@customerID int = NULL
   ,@parentTransactionID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@opCode TINYINT = NULL
   ,@opTxId NVARCHAR(300) = NULL
   ,@resolveBurnByMint BIT = 0
   ,@status int = NULL
   ,@requestID nvarchar(300) = NULL
AS
BEGIN
	IF @resolveBurnByMint = 1
		SELECT bb.* FROM dbo.bbCoinBook bm
		INNER JOIN dbo.bbCoinBook bb ON bb.parentTransactionID = bm.parentTransactionID AND bb.opCode = 2
		WHERE bm.opTxId = @opTxId;
	ELSE
	BEGIN 
	DECLARE @FILTER nvarchar(2000) = '',
			@SQL nvarchar(4000) = '',
			@params nvarchar(100) = '@id int';

		IF (@customerID IS NOT NULL)
			SET @FILTER  += ' AND customerID = ' + CAST(@customerID AS nvarchar(20))
		IF (@parentTransactionID IS NOT NULL)
			SET @FILTER  += ' AND parentTransactionID = ' + CAST(@parentTransactionID AS nvarchar(20))
		IF (@txID IS NOT NULL)
			SET @FILTER  += ' AND txID = ''' + @txID + ''''
		IF (@opCode IS NOT NULL)
			SET @FILTER  += ' AND opCode = ' + CAST(@opCode AS nvarchar(20))
		IF (@opTxId IS NOT NULL)
			SET @FILTER  += ' AND opTxId = ''' + @opTxId + ''''
		--IF (@resolveBurnByMint IS NOT NULL)
		--	SET @FILTER  += ' AND resolveBurnByMint = ' + CAST(@resolveBurnByMint AS nvarchar(20))
		IF (@status IS NOT NULL)
			SET @FILTER  += ' AND confirmStatus = ' + CAST(@status AS nvarchar(20))
		IF (@requestID IS NOT NULL)
			SET @FILTER  += ' AND requestID = ''' + @requestID + ''''

		SET @SQL =
			'SELECT [id], [customerID], [createDate], [opCode], [coinCode], [address], 
					[amount], [taskID], [txID], [updateDate], [confirmStatus], 
					[parentTransactionID], [opTxId], [requestID]
			FROM bbCoinBook
			WHERE (@id IS NOT NULL AND id = @id)
				  OR 
				   (1 = 1 ' + @FILTER + ')';

		--SELECT @SQL

		EXEC sp_executesql @SQL, @params, @id = @id
	END
END
GO
