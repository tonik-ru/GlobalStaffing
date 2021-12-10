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


