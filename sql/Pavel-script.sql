
ALTER proc [dbo].[spSaveTransaction]
@id int,
@customerID int,
@scheduleID int = null,
@parentTransactionID int = null,
@destinationProfileID int = null,
@fromWallet nvarchar(50) = null,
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
@reserveProfileID int = null,
@reserveAmount decimal(38,18) = null,
@lostTxID nvarchar(300) = null
as

declare @runningBalanceDeposit money = null, @depositWalletID int = null, @depositTypeID int = null
declare @runningBalanceWithdraw money = null, @withdrawWalletID int = null, @withdrawTypeID int = null

declare @fromGroupID int = null, @toGroupID int = null

--return existing pending-refund record if exists
if @id <= 0 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8 and txID is null)
begin
	select id,txID from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8 and txID is null
	return
end
--return existing pending-service fee replenishment record if exists
if @id <= 0 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 2 and txID is null)
begin
	select id,txID from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 2 and txID is null
	return
end
--return existing pending-reserve replenish record if exists
if @id <= 0 and exists(select 1 from transactions 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then (select reserveReplenishProfileIDETH from config) 
																 when @toCoinCode = 'USDC' then (select reserveReplenishProfileIDUSDC from config) 
																 when @toCoinCode = 'USDT' then (select reserveReplenishProfileIDUSDT from config) 
																 when @toCoinCode = 'BTC' then (select reserveReplenishProfileIDBTC from config) 
															end)
begin
	select 'id' = 1
	return
end
	
begin transaction

select @fromGroupID = groupID from customerApp where customerID = @customerID and bankID = @fromWallet 
select @toGroupID = groupID from customerApp where customerID = @customerID and bankID = @toWallet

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
	select @toCoinCode = toCoinCode from transactions where id = @id
if @fromCoinCode is null and @id > 0
	select @fromCoinCode = fromCoinCode from transactions where id = @id

select top 1 @depositWalletID = id, @depositTypeID = typeID  from customerAccount where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @toWallet and isnull(bankName,'USDC') = @toCoinCode and deleteDate is null) and deleteDate is null
select top 1 @withdrawWalletID = id, @withdrawTypeID = typeID  from customerAccount where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @fromWallet and isnull(bankName,'USDC') = @fromCoinCode and deleteDate is null) and deleteDate is null
if @depositWalletID = @withdrawWalletID
	set @withdrawWalletID = null --in case of refund depost and withdrawal wallets are the same, only one record needed 

if @id <= 0
begin
	if @destinationProfileID is null and @type in  (1,8)
		select @destinationProfileID = id from destinationProfile where customerID = @customerID  and incomingTransfer =1
	else if  @destinationProfileID is null and @type in (2,3)
	begin
		select @destinationProfileID = id from destinationProfile where customerID = @customerID  and incomingTransfer =2
		if @destinationProfileID is null
			select @destinationProfileID = id from destinationProfile where customerID = @customerID  and incomingTransfer =1
	end

	if @depositWalletID is not null
		select @runningBalanceDeposit = dbo.fAvailableBalanace(@customerID, @toWallet, 0, '') + isnull(@fromAmountFiat,0)
	if @withdrawWalletID is not null
		select @runningBalanceWithdraw = dbo.fAvailableBalanace(@customerID, @fromWallet, 0, '') - isnull(@fromAmountFiat,0)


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
			,exchangeTicketID
			,exchangeState
			,updateBy
			,updateDate
			,lastError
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
			,reserveProfileID
			,reserveAmount
			,lostTxID)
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
			@exchangeTicketID,
			@exchangeState, 
			@createBy,
			getdate(), 
			@lastError,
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
			@reserveProfileID,
			@reserveAmount,
			@lostTxID
	select @id = SCOPE_IDENTITY()

	if @depositWalletID is not null
	begin
		if @depositTypeID = 1
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @depositWalletID,@id,@runningBalanceDeposit   
		else
			insert into customerAccountBankBalance (accountID,createDate,amountFiat,currency,pending)
			select @depositWalletID, getdate(), @runningBalanceDeposit, @toCoinCode, 0 
	end
	if @withdrawWalletID is not null
	begin
		if @withdrawTypeID = 1
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @withdrawWalletID,@id,@runningBalanceWithdraw   
		else
			insert into customerAccountBankBalance (accountID,createDate,amountFiat,currency,pending)
			select @withdrawWalletID, getdate(), @runningBalanceWithdraw , @fromCoinCode, 0 
	end

	insert into eventLog (dt,typeid,createdBy,customerID,transactionID,profileID,details)
	select getdate(), case when @type = 1 then 2 else 1 end, @createBy, @customerID,@id, @destinationProfileID,''
end
else
begin
	declare @extfromAmountFiat money, @extToAmountFiat money, @extConfirmStatus int
	select @extfromAmountFiat = isnull(fromAmountFiat,0), 
			@extToAmountFiat = isnull(toAmountFiat,isnull(fromAmountFiat,0)),
			@extConfirmStatus = confirmStatus,
			@type = isnull(@type,type),
			@parentTransactionID = isnull(@parentTransactionID,parentTransactionID)
	from [transactions] where id = @id

	if @depositWalletID is not null
	begin
		if @depositTypeID = 1
		begin
			update customerAccountBalance set
				balance = balance - isnull(@extToAmountFiat,0) + isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0)))
			where transactionID = @id and accountID = @depositWalletID 
			if @@ROWCOUNT = 0
				insert into customerAccountBalance (transactionID,accountID,balance )
				select @id,@depositWalletID,  dbo.fAvailableBalanace(@customerID,@toWallet, @id, '') + isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0)))
		end
		else
			insert into customerAccountBankBalance (accountID,createDate,amountFiat,currency,pending)
			select @depositWalletID, getdate(), dbo.fAvailableBalanace(@customerID,@toWallet, @id, '') +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), @toCoinCode, 0 			
	end
	if @withdrawWalletID is not null
	begin
		if @withdrawTypeID = 1
			update customerAccountBalance set
				balance = balance + isnull(@extfromAmountFiat,0) - isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0))
			where transactionID = @id and accountID = @withdrawWalletID 
		else
			insert into customerAccountBankBalance (accountID,createDate,amountFiat,currency,pending)
			select @withdrawWalletID, getdate(), dbo.fAvailableBalanace(@customerID,@fromWallet, @id, '') + isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0)), @fromCoinCode, 0 			

	end

	UPDATE [dbo].[transactions]
		SET 
		[scheduleID] = isnull(@scheduleID,[scheduleID])
	  ,[toWallet] = isnull(@toWallet,[toWallet])  -- will change in case of refund
      ,[fromAmountFiat] = isnull(@fromAmountFiat,[fromAmountFiat])
      ,[toAmountFiat] = isnull(@toAmountFiat,[toAmountFiat])
      ,[fromAmount] = isnull(@fromAmount,[fromAmount])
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
	  ,lostTxID = case when @txID is null then isnull(@lostTxID,lostTxID) else null end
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
		from [transactions]
		where id = @id
	end

	--refund fees for cancelled transaction
	if @extConfirmStatus != 3 and @confirmStatus = 3
	begin
		update transactionFees set amount=0, transactionAmount=0  where transactionID = @id and amount < 0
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
end

commit transaction

select id, txID 
from transactions 
where id = @id
go

