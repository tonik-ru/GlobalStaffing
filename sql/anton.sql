ALTER TABLE dbo.customerReserveWallet ALTER COLUMN address NVARCHAR(100) NULL
GO
ALTER TABLE dbo.transactions ALTER COLUMN fromWallet NVARCHAR(100) NULL
GO
ALTER TABLE dbo.transferEvents ALTER COLUMN fromAddress NVARCHAR(100) NULL
GO
ALTER TABLE dbo.userCredential ALTER COLUMN publicKey NVARCHAR(512) NULL
GO


IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='finalizationTransactions')
BEGIN
CREATE TABLE [dbo].[finalizationTransactions](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[parentTransactionId] [INT] NOT NULL,
	[status] [TINYINT] NOT NULL,
	[txId] [NVARCHAR](128) NOT NULL,
	[coinCode] [NVARCHAR](10) NOT NULL,
	[network] [NVARCHAR](20) NOT NULL,
	[finalizationTxId] [NVARCHAR](128) NULL,
	[finalizationRawTx] [NVARCHAR](1024) NULL,
	[createDate] [DATETIME] NOT NULL,
	[updateDate] [DATETIME] NULL,
 CONSTRAINT [PK_finalizationTransactions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[finalizationTransactions] ADD  CONSTRAINT [DF_finalizationTransactions_status]  DEFAULT ((0)) FOR [status]

END

GO


CREATE OR ALTER PROCEDURE spSaveFinalizationTransaction
	@id INT,
	@parentTransactionId INT = NULL,
	@status TINYINT = NULL,
	@txId NVARCHAR(128) = NULL,
	@coinCode NVARCHAR(10) = NULL,
	@network NVARCHAR(20) = NULL,
	@finalizationTxId NVARCHAR(128) = NULL,
	@finalizationRawTx NVARCHAR(1024) = NULL
AS
BEGIN
	SET NOCOUNT ON;

	IF @id <=0
    BEGIN
		INSERT INTO dbo.finalizationTransactions
		(
			parentTransactionId,
			status,
			txId,
			coinCode,
			network,
			finalizationTxId,
			finalizationRawTx,
			createDate
		)
		VALUES
		(   @parentTransactionId,
			@status,
			@txId,
			@coinCode,
			@network,
			@finalizationTxId,
			@finalizationRawTx,
			GETDATE()
		)

		SELECT @id = SCOPE_IDENTITY();
	END
	ELSE
	BEGIN
        UPDATE dbo.finalizationTransactions SET
			status = ISNULL(@status, status),
			txId = ISNULL(@txid, txid),
			finalizationTxId = ISNULL(@finalizationTxId, finalizationTxId),
			finalizationRawTx = ISNULL(@finalizationRawTx, finalizationRawTx),
			updateDate = GETDATE()
		WHERE id = @id
    END

	SELECT @id AS id
END
GO

GO


CREATE OR ALTER PROCEDURE [dbo].[spFindFinalizationTransactions]
	@pendingOnly BIT = NULL,
	@parentTransactionId INT = NULL
AS
BEGIN
	SELECT ft.*, t.confirmStatus AS transactionConfirmStatus FROM dbo.finalizationTransactions ft
	INNER JOIN dbo.transactions t ON t.id = ft.parentTransactionId
	WHERE (@pendingOnly IS NULL OR (@pendingOnly = 1 AND ft.status IN (1, 3))) AND
		(@parentTransactionId IS NULL OR (@parentTransactionId IS NOT NULL AND ft.parentTransactionId = @parentTransactionId))
END
GO

ALTER proc [dbo].[spInsertIncomingTransaction]
	@id int,
	@customerID int,
	@fromWallet nvarchar(100)=null,
	@toWallet nvarchar(100)=null,
	@coinCode nvarchar(20),
	@network nvarchar(10),
	@amount decimal(38,18),
	@amountFiat money,
	@txID nvarchar(128)=null,
	@confirmStatus int=null,
	@confirmDate datetime=null,
	@createBy int=null,
	@notes nvarchar(max)=null,
	@agreementID int=null,
	@createDate datetime=null,
	@fromWalletBB nvarchar(50)=null,
	@toWalletBB nvarchar(50)=null,
	@txIDBB nvarchar(128)=null,
	@confirmStatusBB int=null,
	@invoiceID int=null,
	@logIndex int=null
AS
	if @id<=0 and @fromWallet = @toWallet 
	begin
		--ignore transactions to itself
		select 0 id, @id oldID
	end
	else if @id<=0 
		and not exists(select top 1 1 from transactions with (FORCESEEK) 
						where customerID = @customerID and 
							((txID =@txid 
								and toWallet=@toWallet 
								and (type != 1 or isnull(logIndex,0)=isnull(@logIndex,0))
							  ) 
							 or 
							 (txIDBB = @txIDBB 
							 and toWalletBB = @toWalletBB )
							  )
							)
		and not exists(select top 1 1 from reserveTransactions where customerID = @customerID and txID = @txID and toWallet = @toWallet )
	begin
		if @createDate is null
			set @createDate = getdate()

		declare @newid int
		declare @profileID int, @incomingName nvarchar(100)
		declare @type int, @toGroupID int

		if isnull(@toWallet,'')='' and @toWalletBB != ''
		begin
			select @toWallet = bankID
			from customerApp 
			where customerID = @customerID 
			and bbWallet = @toWalletBB
			and bankName = @coinCode 
			and deleteDate is null 
			and archiveDate is null
			and network != ''
			if isnull(@toWallet,'')=''
			begin
				select @toWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @toWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end
		if isnull(@fromWallet,'')='' and @fromWalletBB != ''
		begin
			select top 1 @fromWallet = bankID
			from customerApp 
			where (bbWallet = @fromWalletBB or bankID = @fromWalletBB) --credit wallet has bbWallet in bankID
			and bankName = @coinCode 
			and deleteDate is null 
			and (secretKeyID is not null or bbSecretKeyID is not null)
			and archiveDate is null
			and network != ''
			if isnull(@fromWallet,'')=''
			begin
				select @fromWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @fromWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end

		if isnull(@invoiceID,0) = 0 --in case of vendor autoPay, reuse customer receipt as vendor invoice
		begin
			select @invoiceID = externalPrivateInvoiceID 
			from transactions with (FORCESEEK)
			where customerid != @customerID 
			and type = 6
			and txIDBB = @txIDBB 
			if isnull(@invoiceID,0) = 0
				select @invoiceID = externalPrivateInvoiceID 
				from transactions t with (FORCESEEK)
				inner join bbCoinBook b on t.id=b.parentTransactionID 
				where t.customerid != @customerID 
				and t.type = 6
				and b.opTxId = @txIDBB 
		end

		select @profileID=id, @incomingName = name from destinationProfile where customerID= @customerID and profileType = 1 and deleteDate is null and (incomingWallet = isnull(@fromWallet,@fromWalletBB) or (@fromWalletBB != '' and incomingWallet = @fromWalletBB))
		if @profileID is null
		begin
			declare @cAppID int, @nftID int
			select @cAppID = id from customerApp where customerID != @customerID and bankID = @fromWallet or (@fromWalletBB != '' and bbWallet = @fromWalletBB)
			if @cAppID is not null
			begin
				declare @addressID int, @cName nvarchar(200)
				select @addressID = addressID from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null

				--check if its nft distribution and not just regular income
				select @nftID = n.id, @cName = left('Distribution (' + cast(n.id as varchar(20)) + ') ' + n.name ,200)
				from customerNft n inner join nftIncome i on n.id = i.tokenId 
					inner join nftIncomeDistribution d on i.id = d.nftIncomeId 
					inner join transactions t on t.id = d.transactionId 
				where t.txIDBB = @txIDBB and t.type != 1 and t.notes like 'NFT income distribution. Id: %'

				if isnull(@nftID ,0) = 0
					select @cName = name from customer where id = (select customerid from customerApp where id = @cAppID)

				insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
				select @customerID,@addressID,1,'income ' + @cName,isnull(@fromWallet,@fromWalletBB),bankName,getdate(),isnull(@fromWallet,@fromWalletBB)
				from customerApp
				where id = @cAppID 

				select @profileID=SCOPE_IDENTITY(), @incomingName = @fromWallet
			end
			else
				select @profileID=id, @incomingName = @fromWallet from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null
		end

		if @agreementID is null 
			select @agreementID = id from agreement where entryWalletTxID = @txID 

		select @type = 1, @toGroupID = groupID
		from customerApp app 
		where app.customerID = @customerID 
			and exchangeID is null 
			and bankID = @toWallet
			and (bankName = @coinCode or isnull(bankName,'')='')
			and deleteDate is null
			and network != ''

		declare @msg nvarchar(max) = 'Incoming Wallet cannot be resolved toWallet: ' + isnull(@toWallet,'') + ' txID: ' + isnull(@txid,'')
		if isnull(@type,0) != 1
			THROW 50000,@msg,1


		insert transactions (
			customerID,
			destinationProfileID,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			network,
			fromAmount,
			fromAmountFiat,
			toAmount,
			toAmountFiat,
			txID,
			confirmStatus,
			confirmDate,
			type,
			createDate,
			createBy,
			notes,
			agreementID,
			toGroupID,
			fromWalletBB,
			toWalletBB,
			txIDBB,
			confirmStatusBB,
			externalPrivateInvoiceID,
			logIndex
			)
		select @customerID,
			@profileID,
			@fromWallet,
			@toWallet,
			@coinCode,
			@coinCode,
			@network, 
			@amount,
			@amountFiat,
			@amount,
			@amountFiat,
			@txID,
			@confirmStatus,
			@confirmDate,
			@type,
			@createDate,
			@createBy,
			@notes,
			@agreementID,
			@toGroupID,
			@fromWalletBB,
			@toWalletBB,
			@txIDBB,
			@confirmStatusBB,
			@invoiceID,
		   	@logIndex

		select @newid = SCOPE_IDENTITY()

		declare @depositWalletID int = null
		--declare @withdrawWalletID int = null
		select @depositWalletID = (select top 1 id from customerAccount where appGroupID = (select top 1 groupID from vCustomerApp where customerID = @customerID and bankID = @toWallet and network != '') and deleteDate is null)
		--select @withdrawWalletID = (select id from customerAccount where appid = (select top 1 id from customerApp where customerID = @customerID and bankID = @fromWallet))
		/*if @depositWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @depositWalletID,@newid, dbo.fAvailableBalanace(@customerID,@toWallet, 0, '') --+ isnull(@amountFiat,0)   
		*/
		/*if @withdrawWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @withdrawWalletID,@newid, dbo.fAvailableBalanace(@customerID,@fromWallet, 0) - isnull(@amountFiat,0) 
		*/

		if exists(select 1 from customerTransferRule where appGroupID = @toGroupID and deleteDate is null and typeID != 4 )
			update customerTransferRule set lastCheckDate=DATEADD(day,-1,getdate()) where appGroupID = @toGroupID and deleteDate is null and typeID != 4

		select @newid id, @id oldID

		select @incomingName 'incomename', t.url
		from  customer c inner join theme t on c.themeID = t.id 
		where c.id = @customerID 

	end
	else
	begin
		select @newid = id  from transactions with (FORCESEEK) where customerID = @customerID and  ((txID =@txid and toWallet=@toWallet) or (txIDBB = @txIDBB and toWalletBB = @toWalletBB ))

		if @newid is not null
			update transactions
			set confirmDate = @confirmDate,
				createBy = isnull(createBy,@createBy),
				notes = isnull(@notes,notes),
				agreementID = isnull(@agreementID,agreementID),
				createDate = isnull(@createDate,createDate),
				fromWalletBB = isnull(@fromWalletBB,fromWalletBB),
				toWalletBB = isnull(@toWalletBB,toWalletBB),
				txIDBB = isnull(@txIDBB,txIDBB),				
				externalPrivateInvoiceID = isnull(@invoiceID,externalPrivateInvoiceID)				
			where id = @newid
		else
			select @newid = parentTransactionID from reserveTransactions where customerid = @customerID and txID = @txID 

		select @newid 'id', @newid 'oldID'
	end
GO

ALTER proc [dbo].[spSaveTransaction]
@id int,
@customerID int,
@scheduleID int = null,
@parentTransactionID int = null,
@destinationProfileID int = null,
@fromWallet nvarchar(100) = null,
@toWallet nvarchar(600) = null,
@fromCoinCode nvarchar(20) = null,
@toCoinCode nvarchar(20) = null,
@fromAmount decimal(38,18) = null,
@fromAmountFiat money = null,
@fromAmountFixed bit = null,
@toAmount decimal(38,18) = null,
@toAmountFiat money = null,
@toAmountFixed bit = null,
@txID nvarchar(300) = null,
@confirmStatus int = null,
@confirmDate datetime = null,
@type int = null,
@createDate datetime = null, -- can be in the future
@createBy int,
@notes nvarchar(max) = null,
@externalPrivateInvoiceID int = null,
@externalPublicInvoiceID int = null,
@clonePrivateInvoiceID int = null,
@clonePublicInvoiceID int = null,
@externalSalesInvoiceID int = null,
@internalInvoiceID int = null,
@po nvarchar(100) = null,
@invoice nvarchar(100) = null,
@invoiceDate datetime = null,
@transactionSpeeed tinyint = null,
@allowedSlippage decimal(3,1) = null,
@exchangeTicketID int = null,
@exchangeState tinyint = null,
@lastError nvarchar(max) = null,
@agreementID int = null,
@timeToComplete bigint = null,
@replenishAmountFiat money = null,
@withdrawAmount money = null,
@withdrawCurrency nvarchar(5) = null,
@withdrawInvoiceID nvarchar(100) = null,
@exchangePauseReason int = null,
@exchangeData nvarchar(max) = null,
@refundTxID nvarchar(300) = null,
@outTxID nvarchar(300) = null,
@archiveDate datetime = null,
@estimateFee money = null,
@fromNetwork nvarchar(10) = null,
@network nvarchar(10) = null,
@exchangeProviderType int = null,
@exchangeProviderAppID int = null,
@reserveProfileID int = null,
@reserveAmount decimal(38,18) = null,
@lostTxID nvarchar(300) = null,
@dangerScore int = null,
@dangerScoreReason nvarchar(100) = null,
@sendTxDate datetime = null,
@fromWalletBB nvarchar(100) = null, 
@toWalletBB nvarchar(100) = null, 
@txIDBB nvarchar(300) = null, 
@confirmStatusBB int = null,

@approveRuleId int = null,
@approveById int = null,
@nftIncomeDistributionId int = null,
@nftIncomeDistributionIdForFee int = null,
@nftIncomeDistributionFeeTypeID int = null,
@logIndex int =null
as

--SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED

declare @runningBalanceDeposit money = null, @runningBalanceDepositCoin money = null, @depositWalletID int = null, @depositTypeID int = NULL, @depositAppId INT
declare @runningBalanceWithdraw money = null, @runningBalanceWithdrawCoin money = null, @withdrawWalletID int = null, @withdrawTypeID int = NULL, @withdrawAppId INT
DECLARE @availableBalanceDeposit DECIMAL(36,18), @availableBalanceWithdraw DECIMAL(36, 18), @availableBalanceFiatDeposit MONEY, @availableBalanceFiatWithdraw MONEY

declare @fromGroupID int = null, @toGroupID int = null
declare @mes nvarchar(500) 

if @confirmStatus not in(2,3) and (@fromAmountFiat<0 or ((@toAmount<=0 or @toAmountFiat<0) and isnull(@fromAmountFixed,0)=0)) 
begin
-- fromAmount can be negative in dust or percent transactions
	set @mes = 'Coin amounts must be non-negative';
	THROW 50000,@mes,1
end

--return existing pending-refund record if exists
if @id <= 0 and @type=8 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8)
begin
	select id,txID,fromAmount from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8
	return
end
--return existing pending-service fee replenishment record if exists
if @id <= 0 and @type=10 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10)))
begin
	select id,txID,fromAmount from transactions where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10))
	return
end
--return existing pending-reserve replenish record if exists
if @id <= 0 and exists(select 1 from transactions t
								inner join customer c on c.id = t.customerID 
								inner join theme th on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end)
begin
	select top 1 t.id,txID,fromAmount from transactions t
								inner join customer c on c.id = t.customerID 
								inner join theme th on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end
	return
end

if @id > 0 and (@fromWallet is null or @toWallet is null)
	select @fromWallet = isnull(@fromWallet,fromwallet),
		@toWallet = isnull(@towallet,toWallet),
		@fromCoinCode = isnull(@fromCoinCode,fromCoinCode),
		@toCoinCode = isnull(@toCoinCode,toCoinCode)  
	from transactions
	where id = @id
	
if @fromWallet not like 'accID:%'
	select @fromGroupID = groupID from customerApp where customerID = @customerID and bankID = @fromWallet and bankName = @fromCoinCode
else
	select @fromGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@fromWallet,'accID:','') as int)
if @toWallet not like 'accID:%'
	select @toGroupID = groupID from customerApp where customerID = @customerID and bankID = @toWallet and bankName = @toCoinCode
else
	select @toGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@toWallet,'accID:','') as int)

	
begin transaction

if isnull(@clonePrivateInvoiceID,0) > 0
begin
	insert into payoutInvoice (customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,createDate) 
	select customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,getdate() 
	from payoutInvoice 
	where id = @clonePrivateInvoiceID

	select @externalPrivateInvoiceID = SCOPE_IDENTITY()

	insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
	select @externalPrivateInvoiceID,description,qty,note,amountFiat 
	from payoutInvoiceItem 
	where invoiceID = @clonePrivateInvoiceID
end

if isnull(@clonePublicInvoiceID,0) > 0
begin
	insert into payoutInvoice (customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,createDate) 
	select customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,getdate() 
	from payoutInvoice 
	where id = @clonePublicInvoiceID

	select @externalPublicInvoiceID = SCOPE_IDENTITY()

	insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
	select @externalPublicInvoiceID,description,qty,note,amountFiat 
	from payoutInvoiceItem 
	where invoiceID = @clonePublicInvoiceID
end

if @toCoinCode is null and @id > 0
	select @toCoinCode = toCoinCode from transactions with (nolock) where id = @id
if @fromCoinCode is null and @id > 0
	select @fromCoinCode = fromCoinCode from transactions with (nolock) where id = @id

select top 1 @depositWalletID = id, @depositTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @toWallet and isnull(bankName,'USDC') = @toCoinCode and deleteDate is null) and deleteDate is null
select top 1 @withdrawWalletID = id, @withdrawTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @fromWallet and isnull(bankName,'USDC') = @fromCoinCode and deleteDate is null) and deleteDate is null

select @depositAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @toWallet and isnull(a.bankName,'USDC') = @toCoinCode AND a.bbWallet IS NOT NULL AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)
select @withdrawAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @fromWallet and isnull(a.bankName,'USDC') = @fromCoinCode AND a.bbWallet IS NOT NULL AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)

IF @depositWalletID = @withdrawWalletID
	set @withdrawWalletID = null --in case of refund depost and withdrawal wallets are the same, only one record needed 

if @id <= 0
begin
	if @destinationProfileID is null and @type in  (1,8)
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
	else if  @destinationProfileID is null and @type in (2,3)
	begin
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @destinationProfileID is null
			select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
		else if @fromAmountFiat > 500 and exists(select 1 from destinationProfile with (nolock) where id = @destinationProfileID and dateadd(day,1,createDate) > getdate())
		begin
			rollback transaction
			set @mes = 'UVE:Payee was recently added.  Payments may be processed in 24 hours after change took place';
			THROW 50000,@mes,1
		end
	end

	--if @fromAmount = -100 and exists(select 1 from transactions where fromGroupID = @fromGroupID and confirmStatus not in (2,3) )
	--begin
	--	rollback transaction
	--	set @mes = 'UVE:DUST is not allowed while another transaction from selected wallet in progress';
	--	THROW 50000,@mes,1
	--end

	if isnull(@toWallet,'') = '' and not exists(select 1 from destinationProfile where id = @destinationProfileID and withdrawAppID > 0)
	begin
		rollback transaction
		set @mes = 'UVE:WITHDRAW APP was not defined';
		THROW 50000,@mes,1
	end
	/*
	if @depositWalletID is not null
		select @runningBalanceDeposit = amountFiat, @runningBalanceDepositCoin = amountCoin from ftAvailableBalanace(@customerID,@toWallet,0,@toCoinCode)
	if @withdrawWalletID is not null
		select @runningBalanceWithdraw = amountFiat, @runningBalanceWithdrawCoin = amountCoin from ftAvailableBalanace(@customerID,@fromWallet,0,@fromCoinCode)
	*/

	--replace From Wallet in case refund came from tokenService or refund wallet
	if @type = 8 and isnull(@parentTransactionID,0) > 0
		select @fromWallet = left(toWallet,50) from transactions where id = @parentTransactionID 

	-- replace toAmount in case it is -100 in refund transaction
	if @type = 8 and @toAmount < 0 and isnull(@parentTransactionID,0) > 0
		select @toAmount = case when fromAmount>=0 then fromAmount else 1 end from transactions where id = @parentTransactionID 

	--add service and tax fees to the batch
	declare @batchID int = null
/*
	if @type = 2 or @type = 3
	begin
		select @batchID = id from transactionBatch with (nolock) where customerID = @customerID and cast(createDate as date) = cast(getdate() as date) and execDate is null and towallet = @toWallet
		
		if @batchID is null
		begin
			insert into transactionBatch (customerID,createDate,toWallet) select @customerID, getdate(),@toWallet 
			select @batchID = SCOPE_IDENTITY()
		end
	end
*/

	INSERT INTO [dbo].[transactions]
           ([customerID]
           ,[scheduleID]
           ,[parentTransactionID]
           ,[destinationProfileID]
           ,[fromWallet]
           ,[toWallet]
		   ,[fromGroupID] 
		   ,[toGroupID]
           ,[fromCoinCode]
           ,[toCoinCode]
           ,[fromAmount]
           ,[fromAmountFiat]
		   ,[fromAmountFixed]
           ,[toAmount]
           ,[toAmountFiat]
		   ,[toAmountFixed]
           ,[txID]
           ,[confirmStatus]
           ,[confirmDate]
           ,[type]
           ,[createDate]
           ,[createBy]
           ,[notes]
			,externalPrivateInvoiceID
			,externalPublicInvoiceID
			,externalSalesInvoiceID
			,internalInvoiceID
			,po
			,invoice
			,invoiceDate
			,transactionSpeeed 
			,allowedSlippage
			,exchangeTicketID
			,exchangeState
			,updateBy
			,updateDate
			,lastError
			,lastErrorDate 
			,agreementID
			,timeToComplete
			,replenishAmountFiat
			,withdrawAmount
			,withdrawCurrency
			,withdrawInvoiceID
			,exchangePauseReason
			,exchangeData
			,refundTxID
			,outTxID
			,estimateFee
			,fromNetwork
			,network
			,exchangeProviderType
			,exchangeProviderAppID
			,reserveProfileID
			,reserveAmount
			,lostTxID
			,sendTxDate
			,fromWalletBB
			,toWalletBB
			,txIDBB
			,confirmStatusBB
			,batchID
			,exchangeStateDate
			,logIndex)
	select	@customerID,
			@scheduleID,
			@parentTransactionID,
			@destinationProfileID,
			@fromWallet,
			@toWallet,
			@fromGroupID,
			@toGroupID, 
			@fromCoinCode,
			@toCoinCode,
			@fromAmount,
			@fromAmountFiat,
			@fromAmountFixed,
			@toAmount,
			@toAmountFiat,
			@toAmountFixed,
			@txID,
			@confirmStatus,
			@confirmDate,
			@type,
			isnull(@createDate,getdate()),
			@createBy,
			@notes,
			@externalPrivateInvoiceID,
			@externalPublicInvoiceID,
			@externalSalesInvoiceID,
			@internalInvoiceID,
			@po,
			@invoice,
			@invoiceDate,
			@transactionSpeeed,
			@allowedSlippage,
			@exchangeTicketID,
			@exchangeState, 
			@createBy,
			getdate(), 
			@lastError,
			case when isnull(@lastError,'') = '' then null else getdate() end,
			@agreementID,
			@timeToComplete,
			@replenishAmountFiat,
			@withdrawAmount,
			@withdrawCurrency,
			@withdrawInvoiceID,
			@exchangePauseReason,
			@exchangeData,
			@refundTxID,
			@outTxID,
			@estimateFee,
			@fromNetwork,
			@network,
			@exchangeProviderType,
			@exchangeProviderAppID,
			@reserveProfileID,
			@reserveAmount,
			@lostTxID,
			@sendTxDate,
			@fromWalletBB, 
			@toWalletBB, 
			@txIDBB, 
			@confirmStatusBB,
			@batchID,
			GETDATE(),
			@logIndex
	select @id = SCOPE_IDENTITY()

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,transactionID,profileID,details,dangerScore,dangerScoreReason)
	select getdate(), case when @type = 1 then 2 else 1 end, @createBy, @customerID,@id, @destinationProfileID,'',@dangerScore,@dangerScoreReason  

	if @approveRuleId is not null
		insert into transactionsApproval (customerID,transactionID,ruleID,approveBy1aID,approveBy1bID,approveBy1cID,approveBy2aID,approveBy2bID,approveBy2cID,approveBy3ID,approveBy4ID,approveBy5ID)
		select @customerID,@id,@approveRuleId, isnull(@approveById, approveBy1a),approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5  
		from customerApprovalRule 
		where id = @approveRuleId 
	else if @approveById is not null
		insert into transactionsApproval (customerID,transactionID,approveBy1aID)
		select @customerID,@id, @approveById

	if @nftIncomeDistributionId is not null
        UPDATE dbo.nftIncomeDistribution
        SET status = 20
           ,transactionId = @id
        WHERE id = @nftIncomeDistributionId	

	if @nftIncomeDistributionIdForFee is not null
		insert into nftIncomeDistributionFees (nftID,incomeID,distributionID,createDate,feeTypeID,feeTransactionID)
		select i.tokenId,i.id,d.id,GETDATE(),@nftIncomeDistributionFeeTypeID, @id 
		from nftIncomeDistribution d inner join nftIncome i on i.id = d.nftIncomeId 
		where d.id = @nftIncomeDistributionIdForFee

	--IF @depositAppId IS NOT NULL
	--	SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode) b
	--IF @withdrawAppId IS NOT NULL
	--	SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @toCoinCode) b

	--if @depositWalletID is not null
	--begin
	--	if @depositTypeID in (1,2)
	--		insert into customerAccountBalance (accountID,transactionID,balance)
	--		select @depositWalletID,@id, @availableBalanceFiatDeposit 
	--end
	--if @withdrawWalletID is not null
	--begin
	--	if @withdrawTypeID in (1,2)
	--		insert into customerAccountBalance (accountID,transactionID,balance)
	--		select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
	--END
    
	--IF @depositAppId IS NOT NULL
	--	EXEC spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

	--IF @withdrawAppId IS NOT NULL
	--	EXEC spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw
    
end
else
begin
	declare @extfromAmountFiat money, @extToAmountFiat money, @extfromAmountCoin money, @extToAmountCoin money, @extConfirmStatus int, @extFromWallet nvarchar(200)
	select  @extfromAmountFiat = isnull(fromAmountFiat,0), 
			@extfromAmountCoin = isnull(fromAmount,0),
			@extToAmountFiat = isnull(toAmountFiat,isnull(fromAmountFiat,0)),
			@extToAmountCoin = isnull(toAmount,isnull(toAmount,0)),
			@extConfirmStatus = confirmStatus,
			@type = isnull(type,@type),
			@parentTransactionID = isnull(parentTransactionID,@parentTransactionID)
	from [transactions] where id = @id

	if @extConfirmStatus = 2 and @confirmStatus != 2
	begin
		rollback transaction;
		THROW 50000,'UVE:Completed Transaction cannot be changed',1 
	end
	if @extConfirmStatus != 3 and @confirmStatus = 3 and @type = 6
	begin
		rollback transaction;
		THROW 50000,'UVE:Vendor Forced Transactions cannot be cancelled',1 
	end
	if @confirmStatus > 1 and @fromWallet != @extFromWallet
	begin
		rollback transaction;
		THROW 50000,'UVE:Source Wallet cannot be changed once transaction started processing',1 
	end

	--if @extConfirmStatus <>2 and @confirmStatus =2
	--begin
	--	if @depositWalletID is not null
	--	begin
	--		if @depositTypeID != 1
	--			insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
	--			select @depositWalletID, 
	--					getdate(), 
	--					amountFiat +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), 
	--					amountCoin + isnull(@toAmount,isnull(@fromAmount,isnull(@extToAmountCoin,0))),
	--					@toCoinCode, 0 			
	--			from ftAvailableBalanace(@customerID, @toWallet,@id, @toCoinCode) 
	--	end
	--	if @withdrawWalletID is not null
	--	begin
	--		if @withdrawTypeID != 1
	--			insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
	--			select @withdrawWalletID, 
	--					getdate(), 
	--					amountFiat + isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0)),
	--					amountCoin + isnull( @fromAmount,isnull(@extfromAmountCoin,0)), 
	--					@fromCoinCode,0 
	--			from ftAvailableBalanace(@customerID,@fromWallet,@id, @fromCoinCode)
	--	end
	--end

	if @confirmStatus=2 and @txID is not null --find possible incoming transactions that insterted before status updated
	begin
		declare @extraID int 
		select @extraID = id 
		from transactions
		where txID = @txID 
		and type = 1

		if @extraID is not null
		begin
			declare @dependID int 
			select @dependID = id from transactions where parentTransactionID = @extraID and type = 11 
			if @dependID is not null
			begin
				update transactions set parentTransactionID = @id where id = @dependID 
				update transactions set parentTransactionID = null where id = @extraID
			end

			declare @invoiceIDs table (id int)

			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where id = @extraID and externalPrivateInvoiceID is not null
			insert into @invoiceIDs 
			select internalInvoiceID from transactions where id = @extraID and internalInvoiceID is not null
			insert into @invoiceIDs 
			select externalSalesInvoiceID from transactions where id = @extraID and externalSalesInvoiceID is not null
			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID and externalPrivateInvoiceID is not null

			update transactionDetails set transactionID = @id where transactionid = @extraID

			delete from customerAccountBalance where transactionid in (select id from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID )
			delete from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID 

			delete from customerAccountBalance where transactionID = @extraID 
			delete from transactions where id = @extraID 

			delete from payoutInvoiceItem where invoiceID in (select id from @invoiceIDs)
			delete from payoutInvoice where id in (select id from @invoiceIDs)
		end
	end
	

	UPDATE [dbo].[transactions]
		SET 
		[scheduleID] = isnull(@scheduleID,[scheduleID])
	  ,[toWallet] = isnull(@toWallet,[toWallet])  -- will change in case of refund
      ,[fromAmountFiat] = isnull(@fromAmountFiat,[fromAmountFiat])
      ,[toAmountFiat] = isnull(@toAmountFiat,[toAmountFiat])
      ,[fromAmount] = case when fromAmount <0 and @confirmStatus =3 then 1 else isnull(@fromAmount,[fromAmount]) end
      ,[toAmount] = isnull(@toAmount,[toAmount])
      ,[txID] = isnull(@txID,[txID])
      ,[confirmStatus] = isnull(@confirmStatus,[confirmStatus])
      ,[confirmDate] = isnull(@confirmDate,[confirmDate])
      ,[notes] = isnull(@notes,[notes])
	  ,externalPrivateInvoiceID = isnull(@externalPrivateInvoiceID,externalPrivateInvoiceID)
	  ,externalPublicInvoiceID = isnull(@externalPublicInvoiceID,externalPublicInvoiceID)
	  ,externalSalesInvoiceID = isnull(@externalSalesInvoiceID,externalSalesInvoiceID)
	  ,internalInvoiceID = isnull(@internalInvoiceID,internalInvoiceID)
	  ,po = isnull(@po,po)
	  ,invoice = isnull(@invoice,invoice)
	  ,invoiceDate = isnull(@invoiceDate,invoiceDate)
	  ,transactionSpeeed = isnull(@transactionSpeeed,transactionSpeeed)
	  ,allowedSlippage = isnull(@allowedSlippage,allowedSlippage)
	  ,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	  ,exchangeState = isnull(@exchangeState,exchangeState)
	  ,agreementID = isnull(@agreementID,agreementID)
	  ,replenishAmountFiat = isnull(@replenishAmountFiat,replenishAmountFiat)
	  ,withdrawAmount = isnull(@withdrawAmount,withdrawAmount)
	  ,withdrawCurrency = isnull(@withdrawCurrency,withdrawCurrency)
	  ,withdrawInvoiceID = isnull(@withdrawInvoiceID,withdrawInvoiceID)
	  ,exchangePauseReason = isnull(@exchangePauseReason,exchangePauseReason)
	  ,exchangeData = isnull(@exchangeData,exchangeData)
	  ,refundTxID = isnull(@refundTxID,refundTxID)
	  ,outTxID = isnull(@outTxID,outTxID) 
	  ,archiveDate = case when @archiveDate = '1/1/2000' then null else isnull(@archiveDate, archiveDate) end
	  ,reserveProfileID = isnull(@reserveProfileID,reserveProfileID)
	  ,reserveAmount = isnull(@reserveAmount,reserveAmount)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	  ,createDate = case when createDate > getdate() and confirmStatus = 1 and @createDate > getdate() then @createDate else createDate end
	  ,lastError = case when @lastError = '' then null 
						when @confirmStatus = 2 or @extConfirmStatus = 2 then @lastError 
						when @confirmStatus != 3 and @extConfirmStatus != 3 and @confirmStatus > @extConfirmStatus then @lastError 
						else isnull(@lastError,lastError) end
      ,lastErrorDate = case when isnull(@lastError,'') = '' then null else getdate() end
	  ,lostTxID = case when @txID is null then isnull(@lostTxID,lostTxID) else null end
	  ,sendTxDate = isnull(@sendTxDate,sendTxDate)
	  ,fromWalletBB = isnull(@fromWalletBB,fromWalletBB)
	  ,toWalletBB = isnull(@toWalletBB,toWalletBB)
	  ,txIDBB = isnull(@txIDBB,txIDBB)
	  ,confirmStatusBB = isnull(@confirmStatusBB,confirmStatusBB)
	  ,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
	  ,logIndex = isnull(@logIndex,logIndex)
	WHERE id = @id

	--IF @depositAppId IS NOT NULL
	--	SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode) b
	--IF @withdrawAppId IS NOT NULL
	--	SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @toCoinCode) b


	----record running balance
	--if (@extConfirmStatus != 2 and @confirmStatus = 2) or (@extConfirmStatus !=3 and @confirmStatus = 3)
	--begin
	--	if @depositWalletID is not null
	--	begin
	--		if @depositTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @depositWalletID and transactionid = @id)
	--			insert into customerAccountBalance (accountID,transactionID,balance)
	--			select @depositWalletID,@id, @availableBalanceFiatDeposit 
	--	end
	--	if @withdrawWalletID is not null
	--	begin
	--		if @withdrawTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @withdrawWalletID and transactionid = @id)
	--			insert into customerAccountBalance (accountID,transactionID,balance)
	--			select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
	--	end
	--end

	--IF @depositAppId IS NOT NULL AND @extConfirmStatus <> @confirmStatus
	--	EXEC spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

	--IF @withdrawAppId IS NOT NULL AND @extConfirmStatus <> @confirmStatus
	--	EXEC spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw


	--manual funding of fee account
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type = 2 and @parentTransactionID is null
	begin
		INSERT transactionFees(transactionID,customerID,createDate,amount,spent,typeID,txID,transactionAmount,toCoinCode)
		SELECT id
			,customerID
			,getdate()
			,case 
				when fromAmountFiat = 1000 then fromAmountFiat * 1.03 
				when fromAmountFiat = 500 then fromAmountFiat * 1.02
				else fromAmountFiat
			end
			,fromAmountFiat
			,3
			,txID
			,fromAmountFiat 
			,toCoinCode 
		from [transactions]
		where id = @id
	end

	--refund fees for cancelled transaction
	if @extConfirmStatus != 3 and @confirmStatus = 3
	begin
		update transactionFees set amount=0, transactionAmount=0  where transactionID = @id and amount < 0
	end

	--zero out child service fee transaction that might be lost
	if @extConfirmStatus != 3 and @confirmStatus = 3
	begin
		update transactions set fromAmount = 0,toAmount=0, fromAmountFiat=0,toAmountFiat=0,confirmStatus=3, confirmDate=getdate() 
		where type=10 and parentTransactionID = @id and confirmStatus < 2
	end

	--commission payout
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type in (5,6,7) and @parentTransactionID is null
	begin
		declare @themeCommission decimal(18,4),@themeCommissionTo int
			,@friendCommission decimal(18,4),@friendCommissionTo int
			,@profit decimal(18,4)
		
		select @themeCommission = t.profitShareCustomerAmount
			,@themeCommissionTo = t.profitShareCustomerID 
			,@friendCommission = case when c.referredby is not null then t.profitShareFriendAmount else null end
			,@friendCommissionTo = c.referredby 
		from customer c inner join theme t on t.id = c.themeID 
		where c.id = @customerID 

		if @friendCommissionTo = @themeCommissionTo 
			set @friendCommissionTo = null

		if @friendCommissionTo is not null or @themeCommissionTo is not null
			select @profit = sum(amount - spent) * -1 from transactionFees where transactionID = @id and spent < 0
			 
		if @friendCommissionTo is not null and @friendCommission > 0 and @profit > 0
		begin
			insert into commission (createDate,customerID,typeID,transactionID, transactionAmount,transactionCustomerID, status,amount) select getdate()
			,@friendCommissionTo,1,@id,@extfromAmountFiat, @customerID,1,round(@profit * @friendCommission / 100,2)

			set @themeCommission = @themeCommission - @friendCommission
		end
		if @themeCommissionTo is not null and @themeCommission > 0 and @profit > 0
		begin
			insert into commission (createDate,customerID,typeID,transactionID,transactionAmount,transactionCustomerID,status,amount) select getdate()
			,@themeCommissionTo,2,@id,@extfromAmountFiat,@customerID,2,round(@profit * @themeCommission / 100,2)
		end
	end

	
	--create invoice for service fee replenishment (gas station)
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type=10
	begin
		declare @invoiceAddressID int
		select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @invoiceAddressID is null
			select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1

		insert into payoutInvoice (customerID,exchangeFee,networkFee,discount,shipping,tax,createDate,addressID ) 
		select @customerID,0,0,0,0,0,getdate(),@invoiceAddressID 

		select @externalPrivateInvoiceID = SCOPE_IDENTITY()

		insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
		select @externalPrivateInvoiceID,'service fee replenishment',1,'',(select fromAmountFiat from transactions where id = @id) 

		update transactions set externalPrivateInvoiceID = @externalPrivateInvoiceID where id = @id
	end
	
	--adjust fromFiatAmount in case fromAmount was different
	if @fromAmount > 0 and exists(select 1 from transactions where id = @id and fromAmount != fromAmountFiat and fromcoinCode = 'USDC')
	begin
		update payoutInvoiceItem set
			amountFiat = @fromAmount 
		from payoutInvoiceItem i inner join transactions t on t.externalPrivateInvoiceID = i.invoiceID 
															or t.externalPublicInvoiceID = i.invoiceID 
															or t.externalSalesInvoiceID = i.invoiceID 
		where t.id = @id		
		and amountFiat = t.fromAmountFiat 											

		update transactions set fromAmountFiat = @fromAmount where id = @id
	end

	--trigger transferRules for outgoing and transfers (new income is triggered in spInsertIncomingTransaction
	if @extConfirmStatus != 2 and @confirmStatus = 2
	begin
		update customerTransferRule set 
			lastCheckDate=DATEADD(day,-1,getdate()) 
		where appGroupID = (select toGroupID from transactions where id = @id and type=9) 
		and deleteDate is null and typeID != 4

		update customerTransferRule set 
			lastCheckDate=DATEADD(day,-1,getdate()) 
		where appGroupID = (select fromGroupID from transactions where id = @id and type in (5,6)) 
		and deleteDate is null and typeID = 4
	end

	--record system spending when replenishing system gas wallet
	if @extConfirmStatus != 2 and @confirmStatus = 2 and exists(select 1 from transactions where id = @id and notes like 'gas replenish:%')
	begin
		declare @fees money
		select @fees = isnull(
							(select sum(abs(amount)) from transactionFees where transactionid= @id),
							(select sum(isnull(gasFiat,0)) from transactionDetails where transactionID = @id)
							)
		insert into gasReplenishSpending (dt,coinCode,network,parentTransactionID,amountFiat)
		select getdate(), 
			toCoinCode,
			isnull(network,'eth'),
			id,
			(fromamountfiat - toamountfiat + isnull(@fees,0)) / toAmount
		from transactions where id = @id
	end
end

commit transaction

select t.customerID 
	  ,t.[id]
      ,t.[scheduleID]
      ,t.[parentTransactionID]
      ,'destinationProfileID' = isnull(t.destinationProfileID, (select top 1 id from destinationProfile where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null order by id))
      ,t.[fromWallet]
      ,t.[toWallet]
      ,t.[fromCoinCode]
      ,t.[toCoinCode]
      ,t.[fromAmount]
      ,t.[fromAmountFiat]
      ,t.[toAmount]
      ,t.[toAmountFiat]
      ,t.[txID]
      ,t.[confirmStatus]
      ,t.[confirmDate]
      ,t.[type]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[notes]
      ,t.[externalPrivateInvoiceID] 
      ,t.[externalPublicInvoiceID] 
	  ,t.[externalSalesInvoiceID]
      ,t.[internalInvoiceID]
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,t.archiveDate 
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
	  ,'feeStatus' = isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,c.themeID
from transactions t
left join (select d.transactionID, 'id' = max(d.id)
			from transactionDetails d
			where transactionID > 0
			and isGas = 1
			group by d.transactionID) as detailIDs2 on t.id = detailIDs2.transactionID 
left join transactionDetails dGas on dGas.id = detailIDs2.id 
left join (select parentTransactionID, id = max(id)
			from transactions
			where parentTransactionID > 0
			and type = 10
			group by parentTransactionID) as tFeeIDs on tFeeIDs.parentTransactionID = t.id 
left join transactions tFee on tFee.id = tFeeIDs.id 
LEFT JOIN dbo.customer c ON c.id = t.customerID
where t.id = @id

select d.* 
from transactionDetails d inner join transactions t on t.id = d.transactionID 
where t.id = @id
order by d.id 
GO

ALTER   proc [dbo].[spSaveTransferEvent]
	@id bigint=-1,
	@amount decimal(38,0)=null,
    @blockDate datetime=null,
    @blockNum bigint=null,
    @coinCode nvarchar(20)=null,
    @network nvarchar(10)=null,
    @fromAddress nvarchar(100)=null,
    @gasLimit bigint=null,
    @gasPrice bigint=null,
    @nonce bigint=null,
    @rawTx nvarchar(max)=null,
    @toAddress nvarchar(max)=null,
	@logIndex int=0,
    @txID nvarchar(300)
as
	if @id<=0
	begin
		if not exists(select * from transferEvents where txID=@txID and toAddress=@toAddress)
		begin
			insert transferEvents(amount,blockDate,blockNum,coinCode,network,fromAddress,gasLimit,gasPrice,nonce,rawTx,toAddress,txID,logIndex)
			select 	@amount,@blockDate,@blockNum,@coinCode,@network,@fromAddress,@gasLimit,@gasPrice,@nonce,@rawTx,@toAddress,@txID,@logIndex

			select SCOPE_IDENTITY() id 
		end
		else select id from transferEvents where txID=@txID
	end
	else
	begin
		if @txID is null
		begin
			delete from transferEvents where id=@id
			select @id id
		end
	end
GO

ALTER   proc [dbo].[spSaveBlockchainInfo]
	@blockchain nvarchar(10),
	@variant int=null,
	@lastblock bigint
as
	if exists(select * from blockchainInfo where blockchain=@blockchain AND ((variant is null and @variant is null) or (@variant is not null and variant=@variant)))
		update blockchainInfo set lastblock=isnull(@lastblock,lastblock) where blockchain=@blockchain and ((variant is null and @variant is null) or (@variant is not null and variant=@variant))
	else
		insert blockchainInfo(blockchain,variant,lastBlock) select @blockchain,@variant,isnull(@lastblock,0)
	select * from blockchainInfo where blockchain=@blockchain
GO

ALTER proc [dbo].[spSaveTransactionDetail]	
@id int = null,
@transactionID int = null,
@intermediateID int = NULL,
@reserveID int = NULL,
@investID int = NULL,
@txID nvarchar(300) = NULL,
@rawTx nvarchar(max) = NULL,
@fromWallet nvarchar(100) = NULL,
@toWallet nvarchar(100) = NULL,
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
		status = 1,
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

ALTER   PROCEDURE [dbo].[spAddUserCredentials]
	@id  NVARCHAR(128),
	@userId INT,
	@userHandle NVARCHAR(128),
	@rawDescriptor NVARCHAR(512),
	@signatureCounter INT,
	@publicKey NVARCHAR(512),
	@credType NVARCHAR(64),
	@aaGuid NVARCHAR(64)
AS
BEGIN
	INSERT INTO dbo.userCredential
	(
	    id,
	    userId,
	    userHandle,
	    rawDescriptor,
	    signatureCounter,
	    publicKey,
	    credType,
	    regDate,
	    aaGuid
	)
	VALUES
	(   @id,
	    @userId,
	    @userHandle,
	    @rawDescriptor,
	    @signatureCounter,
	    @publicKey,
	    @credType,
	    GETDATE(),
	    @aaGuid
	    )
END

GO

IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='userCredential')
begin
CREATE TABLE [dbo].[userCredential](
	[id] [NVARCHAR](128) NOT NULL,
	[userId] [INT] NOT NULL,
	[userHandle] [NVARCHAR](128) NOT NULL,
	[rawDescriptor] [NVARCHAR](512) NOT NULL,
	[signatureCounter] [INT] NOT NULL,
	[publicKey] [NVARCHAR](64) NULL,
	[credType] [NVARCHAR](64) NULL,
	[regDate] [DATETIME] NOT NULL,
	[aaGuid] [NVARCHAR](64) NULL,
 CONSTRAINT [PK_userCredentials] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[userCredential] ADD  CONSTRAINT [DF_userCredential_signatureCounter]  DEFAULT ((0)) FOR [signatureCounter]
END 

GO

ALTER TABLE dbo.userCredential ALTER COLUMN publicKey NVARCHAR(512) NULL
GO

CREATE OR ALTER PROCEDURE [dbo].[spAddUserCredentials]
	@id  NVARCHAR(128),
	@userId INT,
	@userHandle NVARCHAR(128),
	@rawDescriptor NVARCHAR(512),
	@signatureCounter INT,
	@publicKey NVARCHAR(512),
	@credType NVARCHAR(64),
	@aaGuid NVARCHAR(64)
AS
BEGIN
	INSERT INTO dbo.userCredential
	(
	    id,
	    userId,
	    userHandle,
	    rawDescriptor,
	    signatureCounter,
	    publicKey,
	    credType,
	    regDate,
	    aaGuid
	)
	VALUES
	(   @id,
	    @userId,
	    @userHandle,
	    @rawDescriptor,
	    @signatureCounter,
	    @publicKey,
	    @credType,
	    GETDATE(),
	    @aaGuid
	    )
END
GO



CREATE OR ALTER PROCEDURE [dbo].[spGetUserCredentials]
    @id NVARCHAR(128) = NULL,
	@userId INT = NULL
AS
BEGIN
	SELECT * FROM dbo.userCredential uc
	WHERE (@id IS NOT NULL AND uc.id = @id) OR
		(@userId IS NOT NULL AND uc.userId = @userId)
END
GO

CREATE OR ALTER PROCEDURE [dbo].[spUpdateUserCredentialsCounter]
	@id AS NVARCHAR(128),
	@signatureCounter INT
AS
BEGIN
	UPDATE dbo.userCredential SET signatureCounter = @signatureCounter WHERE id = @id
END

GO