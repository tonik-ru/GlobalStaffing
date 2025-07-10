if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name='transactionID')
	ALTER TABLE invest ADD transactionID int null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name='expectedTx')
	ALTER TABLE invest ADD expectedTx int null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('investBalance') and name='deposits')
	ALTER TABLE investBalance ADD deposits decimal null, withdrawals decimal null
go
create or alter proc spSaveInvestment
	@id int,
	@status int,
	@customerID int = NULL,
	@transactionID int = NULL,
	@appGroupID int = NULL,
	@providerID int = NULL,
	@offerID int = NULL,
	@providerAccountID nvarchar(100) = NULL,
	@createBy int = NULL,
	@expectedTx int = NULL
as
begin
	if @id<=0 and exists(select top 1 1 from invest where transactionID=@transactionID)
		select @id= id from invest where transactionID=@transactionID
	if @id<=0
	begin
		insert invest(customerID,transactionID,appGroupID,providerID,offerID,providerAccountID,createBy,createDate,status,expectedTx)
		select @customerID,@transactionID,@appGroupID,@providerID,@offerID,@providerAccountID,@createBy,getdate(),@status,@expectedTx
		select @id = SCOPE_IDENTITY()
	end
	else
	begin
		update invest
		set status = @status,
			expectedTx = isnull(@expectedTx,expectedTx)
		where id=@id	
	end
	select * from invest where id=@id
end
go
create or alter proc spSaveInvestBalance
	@id int,
	@investID int,
	@principalBalanceCoin decimal(38, 18) = NULL,
	@principalBalanceFiat money = NULL,
	@deposits decimal(38, 18) = NULL,
	@withdrawals decimal(38, 18) = NULL,
	@principalRunningBalanceCoin decimal(38, 18) = NULL,
	@principalRunningBalanceFiat money = NULL,
	@earnBalanceCoin decimal(38, 18) = NULL,
	@earnBalanceFiat money = NULL
AS
begin
	if @id<0
	begin
		insert investBalance(investID,principalBalanceCoin,principalBalanceFiat,deposits,withdrawals,
			principalRunningBalanceCoin,principalRunningBalanceFiat,earnBalanceCoin,earnBalanceFiat,createDate)
		select @investID,@principalBalanceCoin,@principalBalanceFiat,@deposits,@withdrawals,
			@principalRunningBalanceCoin,@principalRunningBalanceFiat,@earnBalanceCoin,@earnBalanceFiat,getdate()
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investBalance
		set principalBalanceCoin=isnull(@principalBalanceCoin,principalBalanceCoin),
			principalBalanceFiat=isnull(@principalBalanceFiat,principalBalanceFiat),
			deposits=isnull(@deposits,deposits),
			withdrawals=isnull(@withdrawals,withdrawals),
			principalRunningBalanceCoin=isnull(@principalRunningBalanceCoin,principalRunningBalanceCoin),
			principalRunningBalanceFiat=isnull(@principalRunningBalanceFiat,principalRunningBalanceFiat),
			earnBalanceCoin=isnull(@earnBalanceCoin,earnBalanceCoin),
			earnBalanceFiat=isnull(@earnBalanceFiat,earnBalanceFiat),
			createDate = getdate()
		where id=@id
		select * from investBalance where id=@id
	end
end
go
ALTER proc [dbo].[spSaveTransaction]
@saveLevel tinyint=1, -- 1=full; 2=lasterror and status only; 3-exchangeState only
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
@allowedFiatLoss money = NULL, 
@allowedRetries int = NULL, 
@maxAmountOverride bit = NULL,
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
@logIndex int =null,
@estimateCoinAmount decimal(38,18) =null,
@investID int=null
as

--SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED

declare @originalID int = @id
declare @fromGroupID int = null, @toGroupID int = null
declare @mes nvarchar(500) 

if @confirmStatus not in(2,3) and (@fromAmountFiat<0 or ((@toAmount<=0 or @toAmountFiat<0) and isnull(@fromAmountFixed,0)=0)) 
begin
-- fromAmount can be negative in dust or percent transactions
	set @mes = 'Coin amounts must be non-negative';
	THROW 50000,@mes,1
end

--return existing pending-refund record if exists
if @id <= 0 and @type=8 and @parentTransactionID is not null and exists(select 1 from transactions with (readpast) where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8)
begin
	select id,txID,fromAmount from transactions with (readpast) where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8
	return
end
--return existing pending-service fee replenishment record if exists
if @id <= 0 and @type=10 and @parentTransactionID is not null and exists(select 1 from transactions with (readpast) where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10)))
begin
	select id,txID,fromAmount from transactions with (readpast) where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10))
	return
end
--return existing pending-reserve replenish record if exists
if @id <= 0 and exists(select 1 from transactions t with (nolock)
								inner join customer c with (nolock) on c.id = t.customerID 
								inner join theme th with (nolock) on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end)
begin
	select top 1 t.id,txID,fromAmount from transactions t with (nolock)
								inner join customer c with (nolock) on c.id = t.customerID 
								inner join theme th with (nolock) on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end
	return
end

--skip for status updates
if @saveLevel=1
begin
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

	if @toCoinCode is null and @id > 0
		select @toCoinCode = toCoinCode from transactions with (nolock) where id = @id
	if @fromCoinCode is null and @id > 0
		select @fromCoinCode = fromCoinCode from transactions with (nolock) where id = @id
end


--PRE begin trans
declare @extfromAmountFiat money, @extToAmountFiat money, @extfromAmountCoin money, @extToAmountCoin money, @extConfirmStatus int, @extFromWallet nvarchar(200), @extLastError nvarchar(max)

if @originalID <= 0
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

	if isnull(@toWallet,'') = '' and not exists(select 1 from destinationProfile where id = @destinationProfileID and withdrawAppID > 0)
	begin
		rollback transaction
		set @mes = 'UVE:WITHDRAW APP was not defined';
		THROW 50000,@mes,1
	end

	--replace From Wallet in case refund came from tokenService or refund wallet
	if @type = 8 and isnull(@parentTransactionID,0) > 0
		select @fromWallet = left(toWallet,50) from transactions where id = @parentTransactionID 

	-- replace toAmount in case it is -100 in refund transaction
	if @type = 8 and @toAmount < 0 and isnull(@parentTransactionID,0) > 0
		select @toAmount = case when fromAmount>=0 then fromAmount else 1 end from transactions where id = @parentTransactionID 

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

	if isnull(@toWalletBB,'')='' and exists(select * from customerApp where bankid=@toWallet and bbWallet is not null and bankName = @toCoinCode and network=@network)
	begin
		declare @toCust int, @toCustReserve int, @reserveID int
		declare @bbW nvarchar(300)
		select @toCust = customerID, @bbW=bbWallet from customerApp where bankid=@toWallet and bbWallet is not null and bankName = @toCoinCode and network=@network
		select @toCustReserve = reserveID from customer where id=@toCust
		select @reserveID = reserveID from customer where id=@customerID
		if @reserveID=@toCustReserve select @toWalletBB = @bbW
	end
end
else --update
begin
	select  @extfromAmountFiat = isnull(fromAmountFiat,0), 
			@extfromAmountCoin = isnull(fromAmount,0),
			@extToAmountFiat = isnull(toAmountFiat,isnull(fromAmountFiat,0)),
			@extToAmountCoin = isnull(toAmount,isnull(toAmount,0)),
			@extConfirmStatus = confirmStatus,
			@type = isnull(type,@type),
			@parentTransactionID = isnull(parentTransactionID,@parentTransactionID),
			@extLastError = lastError 
	from [transactions] where id = @id

	select @lastError = 
			case when @lastError = '' then null 
				when isnull(@lastError,'') != '' then @lastError 
				when isnull(@confirmStatus,@extConfirmStatus) = 2 or @extConfirmStatus = 2 then @lastError 
				when isnull(@confirmStatus,@extConfirmStatus) != 3 and @extConfirmStatus != 3 and isnull(@confirmStatus,@extConfirmStatus) > @extConfirmStatus then @lastError 
				else isnull(@lastError,@extLastError) end

	if @extConfirmStatus = 2 and @confirmStatus != 2
		THROW 50000,'UVE:Completed Transaction cannot be changed',1 

	if @extConfirmStatus = 3 and @confirmStatus != 3
		THROW 50000,'UVE:Cancelled Transaction cannot be changed',1 

	if @extConfirmStatus != 3 and @confirmStatus = 3 and @type = 6
		THROW 50000,'UVE:Vendor Forced Transactions cannot be cancelled',1 

	if @confirmStatus > 1 and @fromWallet != @extFromWallet
		THROW 50000,'UVE:Source Wallet cannot be changed once transaction started processing',1 

	if @confirmStatus=2 and @txID is not null --find possible incoming transactions that insterted before status updated
	begin
		declare @extraID int 
		select @extraID = id 
		from transactions
		where txID = @txID 
		and type = 1
		and customerID = @customerID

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

			delete from customerAccountBalance where transactionid in (select id from transactions with (nolock) where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID )
			delete from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID 

			delete from customerAccountBalance where transactionID = @extraID 
			delete from transactions where id = @extraID 

			delete from payoutInvoiceItem where invoiceID in (select id from @invoiceIDs)
			delete from payoutInvoice where id in (select id from @invoiceIDs)
		end
	end
end
--end PRE begin trans


begin transaction

if @id <= 0
begin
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
			,allowedFiatLoss
			,allowedRetries
			,maxAmountOverride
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
			,logIndex
			,estimateCoinAmount
			,investID)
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
			@allowedFiatLoss,
			@allowedRetries, 
			@maxAmountOverride,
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
			null,--@batchID,
			GETDATE(),
			@logIndex,
			@estimateCoinAmount,
			@investID 
	select @id = SCOPE_IDENTITY()

	if @approveRuleId is not null
		insert into transactionsApproval (customerID,transactionID,ruleID,approveBy1aID,approveBy1bID,approveBy1cID,approveBy2aID,approveBy2bID,approveBy2cID,approveBy3ID,approveBy4ID,approveBy5ID)
		select @customerID,@id,@approveRuleId, isnull(@approveById, approveBy1a),approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5  
		from customerApprovalRule with (nolock)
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
		from nftIncomeDistribution d with (nolock) inner join nftIncome i with (nolock) on i.id = d.nftIncomeId 
		where d.id = @nftIncomeDistributionIdForFee
end
else if @saveLevel = 2 -- error and status plus exchangeState only
begin 
	UPDATE [dbo].[transactions]
		SET 
      [confirmStatus] = isnull(@confirmStatus,[confirmStatus])
      ,[confirmDate] = isnull(@confirmDate,[confirmDate])
	  ,exchangeState = isnull(@exchangeState,exchangeState)
	  ,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
	  ,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	  ,lastError =@lastError
	  ,lastErrorDate = case when @lastError is null then null else getdate() end
	WHERE id = @id
end
else if @saveLevel = 3 -- exchangeState only
begin
	UPDATE [dbo].[transactions]
		SET 
		exchangeState = isnull(@exchangeState,exchangeState)
		,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
		,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	WHERE id = @id
end
else
begin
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
	  ,allowedFiatLoss = isnull(@allowedFiatLoss,allowedFiatLoss)
	  ,allowedRetries = isnull(@allowedRetries,allowedRetries)
	  ,maxAmountOverride = isnull(@maxAmountOverride,maxAmountOverride)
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
	  ,lastError = @lastError
      ,lastErrorDate = case when @lastError is null then null else getdate() end
	  ,lostTxID = case when @txID is null then isnull(@lostTxID,lostTxID) else null end
	  ,sendTxDate = isnull(@sendTxDate,sendTxDate)
	  ,fromWalletBB = isnull(@fromWalletBB,fromWalletBB)
	  ,toWalletBB = isnull(@toWalletBB,toWalletBB)
	  ,txIDBB = isnull(@txIDBB,txIDBB)
	  ,confirmStatusBB = isnull(@confirmStatusBB,confirmStatusBB)
	  ,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
	  ,logIndex = isnull(@logIndex,logIndex)
	  ,estimateCoinAmount = case when @estimateCoinAmount = -1 then null else isnull(@estimateCoinAmount,estimateCoinAmount) end
	  ,investID = isnull(@investID,investID)
	WHERE id = @id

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
		from [transactions] with (nolock)
		where id = @id
	end

	--refund fees for cancelled transaction
	--if @extConfirmStatus != 3 and @confirmStatus = 3
	--begin
	--	update transactionFees set amount=0, transactionAmount=0  where transactionID = @id and amount < 0
	--end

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
		from customer c  with (nolock) inner join theme t with (nolock) on t.id = c.themeID 
		where c.id = @customerID 

		if @friendCommissionTo = @themeCommissionTo 
			set @friendCommissionTo = null

		if @friendCommissionTo is not null or @themeCommissionTo is not null
			select @profit = sum(amount - spent) * -1 from transactionFees  with (nolock) where transactionID = @id and spent < 0
			 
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
end

commit transaction


--POST commint transaction
if @originalID <=0
begin
	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,transactionID,profileID,details,dangerScore,dangerScoreReason)
	select getdate(), case when @type = 1 then 2 else 1 end, @createBy, @customerID,@id, @destinationProfileID,'',@dangerScore,@dangerScoreReason  
end
else if @saveLevel = 1 or (@saveLevel = 2 and @confirmStatus = 2)
begin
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
		select @externalPrivateInvoiceID,'service fee replenishment',1,'',(select fromAmountFiat from transactions with (nolock) where id = @id) 

		update transactions set externalPrivateInvoiceID = @externalPrivateInvoiceID where id = @id
	end

	--adjust fromFiatAmount in case fromAmount was different
	if @fromAmount > 0 and exists(select 1 from transactions with (nolock) where id = @id and fromAmount != fromAmountFiat and fromcoinCode = 'USDC')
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
		where appGroupID = (select toGroupID from transactions with (nolock) where id = @id and type=9) 
		and deleteDate is null and typeID != 4

		update customerTransferRule set 
			lastCheckDate=DATEADD(day,-1,getdate()) 
		where appGroupID = (select fromGroupID from transactions with (nolock) where id = @id and type in (5,6)) 
		and deleteDate is null and typeID = 4
	end

	--record system spending when replenishing system gas wallet
	if @extConfirmStatus != 2 and @confirmStatus = 2 and exists(select 1 from transactions with (nolock) where id = @id and notes like 'gas replenish:%')
	begin
		declare @fees money
		select @fees = isnull(
							(select sum(abs(amount)) from transactionFees with (nolock) where transactionid= @id),
							(select sum(isnull(gasFiat,0)) from transactionDetails with (nolock) where transactionID = @id)
							)
		insert into gasReplenishSpending (dt,coinCode,network,parentTransactionID,amountFiat)
		select getdate(), 
			toCoinCode,
			isnull(network,'eth'),
			id,
			(fromamountfiat - toamountfiat + isnull(@fees,0)) / toAmount
		from transactions with (nolock) where id = @id
	end

	--zero out child service fee transaction that might be lost
	--if @extConfirmStatus != 3 and @confirmStatus = 3
	--begin
	--	update transactions set fromAmount = 0,toAmount=0, fromAmountFiat=0,toAmountFiat=0,confirmStatus=3, confirmDate=getdate() 
	--	where type=10 and parentTransactionID = @id and confirmStatus < 2
	--end
end

--END post commint transaction


if @saveLevel = 1
begin
	declare @feeTransID int = null
	select @feeTransID = max(id)
	from transactions
	where parentTransactionID = @originalID 
	and type = 10

	select t.customerID 
		  ,t.[id]
		  ,t.[scheduleID]
		  ,t.[parentTransactionID]
		  ,'destinationProfileID' = isnull(t.destinationProfileID, (select top 1 id from destinationProfile with (readpast) where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null order by id))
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
  		  ,t.allowedFiatLoss
		  ,t.allowedRetries
		  ,t.maxAmountOverride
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
		  ,'gasStatus' = 0-- case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
		  ,'feeStatus' = isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
		  ,t.fromWalletBB
		  ,t.toWalletBB
		  ,t.txIDBB
  		  ,t.confirmStatusBB
		  ,t.lastError
		  ,t.exchangeStateDate
		  ,t.notVisible
		  ,c.themeID
		  ,c.notificationChatID
		  ,'customerName' = c.name
		  ,t.estimateCoinAmount
		  ,'versionStamp' = convert(bigint,t.versionStamp) 
	from transactions t with (nolock) 
	left join transactions tFee with (nolock) on tFee.id = @feeTransID
	LEFT JOIN dbo.customer c with (nolock) ON c.id = t.customerID
	where t.id = @id

	select d.* 
		, isnull(t.customerID,c2.id) 'customerID', t.transactionSpeeed , 'fiatCode' = isnull(c.fiatCode,c2.fiatCode)
	from transactionDetails d  with (nolock)
		left join transactions t with (nolock) on d.transactionID = t.id
		left join customer c on t.customerID = c.id
		left join customer c2 on d.transactionID is null and d.groupID like 'tw-%' and c2.tempWallet = d.fromWallet 
	where d.transactionID = @id
	order by d.id 
end
else
begin
	select id 
	,'versionStamp' = convert(bigint,t.versionStamp) 
	from transactions t
	where t.id = @id 
end
go
create or alter proc spGetInvestBook
	@customerID int,
	@investID int = null,
	@transactionID int = null,
	@fromDt datetime = null,
	@toDt datetime = null
as
	select *
	from investBook l
	inner join invest i on l.investID=i.id
	where i.customerID = @customerID and
		(@investID is null or investID=@investID) and
		(@fromDt is null or dt>=@fromDt) and
		(@toDt is null or dt<=@toDt) and
		(@transactionID is null or l.transactionID=@transactionID)
go
