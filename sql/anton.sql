ALTER   PROCEDURE [dbo].[spConfirmConsolidationTransactionV2] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY
	   ,@tokenId INT
	   ,@direction SMALLINT
	   ,@splitAmount INT = -1
	   ,@toWalletId INT
	   ,@reserveId INT;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
	   ,@toWalletId = ct.toWalletId
	   ,@reserveId = ct.reserveId
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	IF @ctConfirmStatus = 2 OR @ctConfirmStatus = 3
	BEGIN
		RETURN 0
    END


    SELECT @feeAmountFiat = ISNULL(SUM(-amount), 0)
    FROM dbo.transactionFeeDetails f
    WHERE f.transactionID = @transactionID AND f.amount < 0;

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
				--need some other solution for BTC->BTC consolidation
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
		    ,@reserveId
		    ,GETDATE()
		    ,1
		    ,@id
		    ,@tokenId
		    ,CASE WHEN @splitAmount = 2 THEN 0 ELSE CASE WHEN @direction = 0 THEN tx.toAmount ELSE tx.fromAmount END END
		    ,CASE WHEN @splitAmount = 2 THEN 0 ELSE tx.toAmountFiat END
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
