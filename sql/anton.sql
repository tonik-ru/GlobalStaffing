UPDATE dbo.customerReserveWallet SET coinCode=TRIM(coinCode)
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE name='balanceBlock' AND object_id = Object_ID(N'customerReserveWallet'))
	ALTER TABLE dbo.customerReserveWallet
	ADD balanceBlock BIGINT NULL;


GO



CREATE PROCEDURE spGetReserveWalletsAwaitingRefresh @network NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT DISTINCT
           w.*
    FROM dbo.customerReserveWallet w
        INNER JOIN dbo.transactionDetails d
            ON w.coinCode = d.fromCoinCode
               AND
               (
                   w.address = d.fromWallet
                   OR w.address = d.toWallet
               )
    WHERE d.network = @network
          AND d.dt >= '2022-08-01'
          AND ISNULL(d.blockNumber, 0) > ISNULL(w.balanceBlock, 0);

END;


GO



ALTER proc [dbo].[spSaveTransactionDetail]	
@id int = null,
@transactionID int = null,
@intermediateID int = NULL,
@reserveID int = NULL,
@investID int = NULL,
@txID nvarchar(300) = NULL,
@rawTx nvarchar(max) = NULL,
@fromWallet nvarchar(50) = NULL,
@toWallet nvarchar(50) = NULL,
@fromCoinCode nvarchar(20) = NULL,
@fromAmount decimal(38,0) = NULL,
@gasLimit decimal(38, 0) = NULL,
@gasPrice decimal(38, 0) = NULL,
@gasUsed decimal(38, 18) = NULL,
@gasFiat money = null,
@nonce decimal(38, 0) = NULL,
@isGas bit = NULL,
@status int = null,
@groupID nvarchar(50) = null,
@pkID nvarchar(500) = null,
@skID nvarchar(500) = null,
@lastError nvarchar(max) = NULL,
@network NVARCHAR(10) = NULL,
@blockNumber BIGINT = NULL,
@updateOnly BIT = 0
as

BEGIN

IF isnull(@id,0) <= 0 AND @txID	IS NOT NULL
BEGIN
	SELECT @id = d.id FROM dbo.transactionDetails d WHERE d.txID = @txID AND d.network = @network AND d.toWallet = @toWallet AND d.fromWallet = @fromWallet
	IF @id IS NULL AND @updateOnly = 1
		RETURN
END

if isnull(@id,0) <= 0
begin
	if @rawTx is NULL AND NOT @updateOnly = 1
		THROW 50000,'RawTx must exis',1

	insert into transactionDetails (dt,transactionID,intermediateID,reserveID,investID,txID,rawTx,fromWallet,toWallet,fromCoinCode,fromAmount,gasLimit,gasPrice,gasused,gasFiat,nonce,isGas,groupID,pkID,skID,lastError,network,blockNumber)
	select getdate(),
		@transactionID,
		@intermediateID,
		@reserveID,
		@investID,
		@txID,
		@rawTx, 
		@fromWallet,
		@toWallet,
		@fromCoinCode,
		@fromAmount,
		@gasLimit,
		@gasPrice,
		@gasUsed,
		@gasFiat, 
		@nonce,
		@isGas,
		@groupID,
		@pkID,
		@skID,
		@lastError,
		@network,
		@blockNumber

	set @id = SCOPE_IDENTITY()

	update transactionDetails set
		status = 1 --cancel
		,lastError = null
		,gasPrice = case when gasPrice >= @gasPrice then @gasPrice-1 else gasPrice end
	from transactionDetails
	where fromWallet = @fromWallet and nonce = @nonce and status is null and id < @id

	if isnull(@isGas,0) = 0
	begin
		update transactions set
			txID = @txID 
		where id = @transactionID 

		if @reserveID > 0
			update reserveTransactions set
				txID = @txID 
			where id= @reserveID
		if @intermediateID > 0
			update intermediateTransaction set
				txID = @txID 
			where id = @intermediateID 
		if @investID > 0
			update investTransaction set
				txID = @txID 
			where id = @investID 
	end
end
else
	update transactionDetails set 
		status = isnull(@status,status)
		,lastError = @lastError
		,blockNumber = ISNULL(@blockNumber, blockNumber)
	where id = @id


if @status is not null
begin
	update transactionDetails set
		status = @status,
		gasused = isnull(@gasUsed,gasused),
		gasFiat = isnull(@gasFiat,gasfiat)  
	from transactionDetails d inner join (select fromwallet,nonce 
											from transactionDetails 
											where id = @id) as data on d.fromWallet = data.fromWallet and d.nonce = data.nonce 
	where d.status is null

	if @status = 2
	begin
		update transactionDetails set
			gasused = isnull(@gasUsed,gasused),
			gasFiat = isnull(@gasFiat,gasfiat)  
		where id = @id and (@gasUsed is not null or @gasFiat is not null)

		declare @tID int, @trID int, @tiID int, @iID int, @newTxID nvarchar(500)
		select @tID = transactionID , @trID = reserveID, @tiID = intermediateID, @iID = investID, @newTxID = txID 
					from transactionDetails d 
					where id = @id
					and isnull(isGas,0)=0

		if isnull(@iID,0) > 0
			update investTransaction set
				txID = @newTxID
			where id = @iID 
		else if isnull(@tiID,0) > 0
			update intermediateTransaction set
				txID = @newTxID,
				confirmStatus = 2
			where id = @tiID 
		else if isnull(@trID,0) > 0
			update reserveTransactions set
				txID = @newTxID,
				confirmStatus = 2 
			where id = @trID 
		else if isnull(@tid,0) > 0
			update transactions set
				txID = @newTxID 
			where id = @tID 
	end
end
else
	update transactionDetails set
		gasLimit = isnull(@gaslimit,gasLimit),
		gasprice = isnull(@gasPrice,gasPrice)
 	where id = @id


select d.*, t.customerID, t.transactionSpeeed, c.fiatCode 
from transactionDetails d
left join transactions t on d.transactionID = t.id
	left join customer c on t.customerID = c.id
where d.id = @id

END

GO


ALTER proc [dbo].[spSaveCustomerReserveWallet]
	@id int,
	@reserveID int = null,
	@address nvarchar(50) = null,
	@privateKeyID nvarchar(500) = null,
	@signerKeyID nvarchar(500) = null,
	@coinCode nvarchar(10) = null,
	@balance decimal(38,18) = null,
	@balanceLastcheck datetime = NULL,
	@balanceBlock BIGINT = NULL
as
	if @id<=0
	begin
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode)
		select @reserveID, @address, @privateKeyID, @signerKeyID, @coinCode
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update customerReserveWallet
		set reserveID = isnull(@reserveID,reserveID),
			address = isnull(@address, address),
			privateKeyID = isnull(@privateKeyID, privateKeyID),
			signerKeyID = isnull(@signerKeyID,signerKeyID),
			coinCode = isnull(@coinCode,coinCode),
			balance = isnull(@balance,balance),
			balanceLastCheck = isnull(@balanceLastCheck,balanceLastCheck),
			balanceBlock = ISNULL(@balanceBlock, balanceBlock)
		where id=@id

		select 'id' = @id
	end
GO


