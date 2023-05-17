if not exists(select top 1 1 from sys.columns where object_id=object_id('customerClosing'))
	ALTER TABLE customerClosing ADD LastError nvarchar(128) null
GO
create or alter proc spSaveCustomerClosing
	@id INT,
	@createdByUserId INT=NULL,
	@customerId INT=NULL,
	@dt DATETIME=NULL,
	@gasStationBalanceFiat MONEY =NULL,
	@gasStationTransactionId INT =NULL,
	@closingFinishDt DATETIME =NULL,
	@estimatedWithdrawalFeeFiat MONEY =NULL,
	@gasReplenishmentTransactionId INT =NULL,
	@confirmStatus INT =NULL,
	@LastError NVARCHAR(128) = NULL
AS
BEGIN
	SET NOCOUNT ON;
	IF @id <= 0
	BEGIN
		INSERT INTO dbo.customerClosing
		(
			createdByUserId,
			customerId,
			dt,
			gasStationBalanceFiat,
			gasStationTransactionId,
			closingFinishDt,
			estimatedWithdrawalFeeFiat,
			gasReplenishmentTransactionId,
			confirmStatus,
			LastError
		)
		VALUES
		(
			@createdByUserId,
			@customerId,
			@dt,
			@gasStationBalanceFiat,
			@gasStationTransactionId,
			@closingFinishDt,
			@estimatedWithdrawalFeeFiat,
			@gasReplenishmentTransactionId,
			@confirmStatus,
			@LastError
		 )

		 SELECT @id = SCOPE_IDENTITY()
	END
	ELSE
    BEGIN
		UPDATE dbo.customerClosing
		SET
			gasStationBalanceFiat = ISNULL(@gasStationBalanceFiat,gasStationBalanceFiat),
			gasStationTransactionId = ISNULL(@gasStationTransactionId,gasStationTransactionId),
			closingFinishDt = ISNULL(@closingFinishDt,closingFinishDt),
			estimatedWithdrawalFeeFiat = ISNULL(@estimatedWithdrawalFeeFiat,estimatedWithdrawalFeeFiat),
			gasReplenishmentTransactionId = ISNULL(@gasReplenishmentTransactionId,gasReplenishmentTransactionId),
			confirmStatus = ISNULL(@confirmStatus,confirmStatus),
			LastError = @LastError -- set to NULL (clear the error) if not provided
		WHERE id = @id
	END

	SELECT @id AS id
    
END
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
	if @id <= 0 and exists(select top 1 1 from bbCoinBook where @customerID =customerID and @opCode=opCode and @txid=txID and [address] = @address)
		select @id=id from bbCoinBook where @customerID =customerID and @opCode=opCode and @txid=txID and [address] = @address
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
END
GO