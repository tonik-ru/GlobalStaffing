ALTER   PROCEDURE [dbo].[spConfirmConsolidationTransaction] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatis INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatis = ct.confirmStatus
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	IF @ctConfirmStatis = 2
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
       ,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2
    BEGIN
        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

        INSERT INTO dbo.reservePoolSettlement (reserveId, walletId, customerReserveRuleId, isIncome, date, documentTypeId, documentId, amountCoin, amountFiat, feeAmountFiat, feeAmountCoin)
        SELECT ct.reserveId
           ,ct.toWalletId
           ,ct.customerReserveRuleId
           ,1
           ,GETDATE()
           ,1
           ,@id
           ,tx.toAmount
           ,tx.toAmountFiat
           ,@feeAmountFiat
           ,0
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
        WHERE ct.id = @id;
    END;
END;

GO


CREATE OR ALTER PROCEDURE [dbo].[spSaveBBCoinBookStatus] @opCode TINYINT
   ,@taskID INT
   ,@confirmStatus TINYINT
   ,@opTxId NVARCHAR(300) = NULL
AS
BEGIN
    DECLARE @id INTEGER;

    UPDATE dbo.bbCoinBook
    SET confirmStatus = @confirmStatus
       ,opTxId = ISNULL(@opTxId, opTxId)
       ,@id = id
    WHERE opCode = @opCode
          AND taskID = @taskID;

    SELECT * FROM dbo.bbCoinBook WHERE id = @id;
END;
GO