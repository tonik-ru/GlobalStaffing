USE [tstGS_DevBackup]
GO
/****** Object:  StoredProcedure [dbo].[spSaveBBCoinBook]    Script Date: 28.04.2023 18:35:32 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

ALTER PROCEDURE [dbo].[spSaveBBCoinBook] @id BIGINT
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
	if @id <= 0 and exists(select top 1 1 from bbCoinBook where @customerID =customerID and @opCode=opCode and @txid=txID)
		select @id=id from bbCoinBook where @customerID =customerID and @opCode=opCode and @txid=txID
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

