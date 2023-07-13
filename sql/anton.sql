IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('consolidationTransaction') AND c.name='destinationProfileId')
ALTER TABLE dbo.consolidationTransaction
ADD destinationProfileId INT NULL

GO

IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('customerReserveRule') AND c.name='source')
ALTER TABLE dbo.customerReserveRule
ADD source INT NULL

GO

IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('customerReserveRule') AND c.name='destinationProfileId')
ALTER TABLE dbo.customerReserveRule
ADD destinationProfileId INT NULL

GO

ALTER   PROCEDURE [dbo].[spConfirmConsolidationTransactionV2] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY
	   ,@tokenId INT
	   ,@direction SMALLINT
	   ,@splitAmount INT
	   ,@toWalletId INT;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
	   ,@toWalletId = ct.toWalletId
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	IF @ctConfirmStatus = 2 OR @ctConfirmStatus = 3
	BEGIN
		RETURN 0
    END


    SELECT @feeAmountFiat = ISNULL(SUM(-amount), 0)
    FROM dbo.transactionFees
    WHERE transactionID = @transactionID;

    UPDATE ct
    SET ct.confirmStatus = CASE WHEN tx.confirmStatus = 2 THEN 2 ELSE 3 END
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       --,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2 AND @toWalletId > 0
    BEGIN
		DELETE FROM dbo.reservePoolSettlementV2 WHERE documentTypeId = 1 AND documentId = @id

        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

		SELECT @direction = CASE
					WHEN etTo.coinCode = 'USDC' THEN
							1 --sell
						ELSE
							0 --buy
					END,
				@tokenId = CASE
					WHEN etTo.coinCode = 'USDC' THEN
						etFrom.id
					ELSE
						etTo.id
					END,
				--if no conversion, add half of amount to buy and sell
				@splitAmount = CASE WHEN etTo.id = etFrom.id THEN 2 ELSE 1 END
		FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN dbo.customerReserveWallet crwFrom ON crwFrom.id = ct.fromWalletId
			INNER JOIN dbo.etherToken etFrom ON etFrom.coinCode = crwFrom.coinCode AND etFrom.network = crwFrom.network
			INNER JOIN dbo.customerReserveWallet crwTo ON crwTo.id = ct.toWalletId
			INNER JOIN dbo.etherToken etTo ON etTo.coinCode = crwTo.coinCode AND etTo.network = crwTo.network
		WHERE ct.id = @id;

		INSERT INTO dbo.reservePoolSettlementV2
		(
		    reserveId,
		    isIncome,
		    date,
		    documentTypeId,
		    documentId,
		    tokenId,
		    amountCoin,
		    amountFiat,
		    feeAmountFiat,
		    direction --buy (USDC->XXX) - 0, sell - 1 (XXX->USDC)
		)
		SELECT ct.reserveId
		    ,1
		    ,GETDATE()
		    ,1
		    ,@id
		    ,@tokenId
		    ,CASE WHEN @direction = 0 THEN tx.toAmount ELSE tx.fromAmount END
		    ,tx.toAmountFiat
		    ,@feeAmountFiat / CONVERT(FLOAT, @splitAmount)
		    ,ABS(@direction - r.v)
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN (SELECT 0 AS v UNION ALL SELECT 1) r ON 1 = 1
        WHERE ct.id = @id
		--if we have @splitAmount = 2, add 2 lines
		AND (r.v < @splitAmount)

    END;
END;

GO



ALTER PROCEDURE [dbo].[spSaveConsolidationTransaction] @id INTEGER = 0
   ,@transactionId INT = DEFAULT
   ,@reserveId INT = DEFAULT
   ,@txid NVARCHAR(300) = DEFAULT
   ,@fromCoinCode nvarchar(10) = DEFAULT
   ,@fromWallet NVARCHAR(64) = DEFAULT
   ,@fromWalletId INT = DEFAULT
   ,@toCoinCode NVARCHAR(10) = DEFAULT
   ,@toWallet NVARCHAR(64) = DEFAULT
   ,@toWalletId INT = DEFAULT
   ,@network NVARCHAR(20) = DEFAULT
   ,@amount DECIMAL(38, 18) = DEFAULT
   ,@finishDate DATETIME = DEFAULT
   ,@customerReserveRuleId INT = DEFAULT
   ,@customerId INT = DEFAULT
   ,@transferReason INT = DEFAULT
   ,@confirmStatus INT = DEFAULT
   ,@toAmountCoin decimal(38, 18) = 0
   ,@destinationProfileId INT = DEFAULT
AS

BEGIN

	IF @id <= 0
	BEGIN
		INSERT INTO dbo.consolidationTransaction (transactionId, reserveId, txid, fromCoinCode, fromWallet, fromWalletId, toCoinCode, toWallet, toWalletId, network, amount, createDate, finishDate, customerReserveRuleId, customerId, feeAmountFiat, confirmDate, transferReason, confirmStatus, toAmountCoin, destinationProfileId)
		VALUES (@transactionId, @reserveId, @txid, @fromCoinCode, @fromWallet, @fromWalletId, @toCoinCode, @toWallet, @toWalletId, @network, @amount, GETDATE(), NULL, @customerReserveRuleId, @customerId, 0, GETDATE(), @transferReason, @confirmStatus, @toAmountCoin, @destinationProfileId);

		SELECT @id = SCOPE_IDENTITY();
	END;
	ELSE
	BEGIN
		UPDATE dbo.consolidationTransaction
		SET txid = ISNULL(@txid, txid)
		   ,finishDate = ISNULL(@finishDate, finishDate)
		   ,confirmStatus = ISNULL(@confirmStatus, confirmStatus)
		   ,confirmDate = GETDATE()
		WHERE id = @id;
	END;

	SELECT @id Id

END

GO
