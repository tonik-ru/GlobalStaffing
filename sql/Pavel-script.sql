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
   ,@requestID NVARCHAR(300) = NULL
AS
BEGIN
	if @id <= 0
		select top 1 @id=id from bbCoinBook where @opCode=opCode and (@requestID =requestID or (@customerID =customerID and @txid=txID and [address] = @address))
    IF @id <= 0
    BEGIN
		if @amount <=0 
		begin
			declare @mes nvarchar(80)= 'Coin amount must be positive';
			THROW 50000,@mes,1;
		end
        INSERT INTO dbo.bbCoinBook (customerID, createDate, opCode, coinCode, [address], amount, taskID, txID, updateDate, confirmStatus, parentTransactionID, opTxId, requestID)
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
           ,@opTxId
           ,@requestID;
        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN
        UPDATE dbo.bbCoinBook
        SET confirmStatus = ISNULL(@confirmStatus, confirmStatus)
           ,opTxId = ISNULL(@opTxId, opTxId)
           ,taskID = ISNULL(@taskID, taskID)
        WHERE id = @id;
    END;

    SELECT @id id;
END

