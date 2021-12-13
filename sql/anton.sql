IF NOT EXISTS (SELECT * FROM sys.columns WHERE name='opTxId' AND object_id=OBJECT_ID('bbCoinBook'))
BEGIN
	ALTER TABLE dbo.bbCoinBook
		ADD [opTxId] nvarchar(300) NULL
END

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spFindConsolidationTransactions')
	DROP PROCEDURE spFindConsolidationTransactions;
GO


CREATE PROCEDURE [dbo].[spFindConsolidationTransactions] @id AS INTEGER = NULL
   ,@confirmStatus AS INTEGER = NULL
   ,@transactionId AS INTEGER = NULL
AS
BEGIN
    SELECT *
    FROM dbo.consolidationTransaction tr
    WHERE (@id IS NULL OR tr.id = @id)
          AND (@confirmStatus IS NULL OR tr.confirmStatus = @confirmStatus)
          AND (@transactionId IS NULL OR tr.transactionId = @transactionId);
END;


GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetBBCoinBook')
	DROP PROCEDURE spGetBBCoinBook;
GO


CREATE PROCEDURE [dbo].[spGetBBCoinBook]
	@id BIGINT = NULL
   ,@customerID int = NULL
   ,@parentTransactionID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@opCode TINYINT = NULL
   ,@opTxId NVARCHAR(300) = NULL
AS
BEGIN
    SELECT *
    FROM bbCoinBook
    WHERE (@id IS NOT NULL AND id = @id)
          OR
           ((@customerID IS NULL OR @customerID = customerID)
		    AND (@parentTransactionID IS NULL OR @parentTransactionID = parentTransactionID)
            AND (@opCode IS NULL OR @opCode = opCode)
            AND (@txID IS NULL OR @txID = txID)
            AND (@opTxId IS NULL OR @opTxId = opTxId));
END;

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSaveBBCoinBook')
	DROP PROCEDURE spSaveBBCoinBook;
GO

CREATE PROCEDURE [dbo].[spSaveBBCoinBook] @id BIGINT
   ,@customerID INT = NULL
   ,@createDate DATETIME = NULL
   ,@opCode TINYINT = NULL
   ,@coinCode NVARCHAR(20) = NULL
   ,@address NVARCHAR(50) = NULL
   ,@amount DECIMAL(38, 18) = NULL
   ,@taskID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@confirmStatus TINYINT = 1
   ,@parentTransactionID INT = NULL
   ,@opTxId NVARCHAR(300) = NULL
AS
BEGIN
    IF @id <= 0
    BEGIN
        INSERT INTO dbo.bbCoinBook (customerID, createDate, opCode, coinCode, [address], amount, taskID, txID, updateDate, confirmStatus, parentTransactionID, opTxId)
        SELECT @customerID
           ,ISNULL(@createDate, GETDATE())
           ,@opCode
           ,@coinCode
           ,@address
           ,@amount
           ,@taskID
           ,@txID
           ,GETDATE()
           ,@confirmStatus
           ,@parentTransactionID
           ,@opTxId;
        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN
        UPDATE dbo.bbCoinBook
        SET confirmStatus = ISNULL(@confirmStatus, confirmStatus)
           ,opTxId = ISNULL(@opTxId, opTxId)
        WHERE id = @id;
    END;

    SELECT @id id;
END;

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSaveAccountingRegisterBatch')
	DROP PROCEDURE spSaveAccountingRegisterBatch;
GO

CREATE PROCEDURE spSaveAccountingRegisterBatch @json AS NVARCHAR(MAX)
AS
BEGIN
    INSERT INTO dbo.accountingRegister (period, recorderType, recorderId, accountIdDt, accountIdCt, customerIdDt, customerIdCt, amountFiat, coinIdDt, coinIdCt, amountCoinDt, amountCoinCt, comment, walletTypeDt, walletIdDt, walletAddressDt, walletTypeCt, walletIdCt, walletAddressCt, transferReason)
    SELECT GETDATE()
       ,j.RecorderType
       ,j.RecorderId
       ,j.AccountIdDt
       ,j.AccountIdCt
       ,j.CustomerIdDt
       ,j.CustomerIdCt
       ,CONVERT(MONEY, j.AmountFiat)
       ,j.CoinIdDt
       ,j.CoinIdCt
       ,j.AmountCoinDt
       ,j.AmountCoinCt
       ,j.Comment
       ,j.WalletTypeDt
       ,j.WalletIdDt
       ,j.WalletAddressDt
       ,j.WalletTypeCt
       ,j.WalletIdCt
       ,j.WalletAddressCt
       ,j.TransferReason
    FROM
        OPENJSON(@json)
        WITH
           (RecorderType INT
           ,RecorderId INT
           ,AccountIdDt INT
           ,AccountIdCt INT
           ,CustomerIdDt INT
           ,CustomerIdCt INT
           ,AmountFiat REAL
           ,CoinIdDt INT
           ,CoinIdCt INT
           ,AmountCoinDt DECIMAL(30, 18)
           ,AmountCoinCt DECIMAL(30, 18)
           ,Comment NVARCHAR(256)
           ,WalletTypeDt INT
           ,WalletIdDt INT
           ,WalletAddressDt NVARCHAR(256)
           ,WalletTypeCt INT
           ,WalletIdCt INT
           ,WalletAddressCt NVARCHAR(256)
           ,TransferReason INT) j;

END;

GO
