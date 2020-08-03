if not exists(select top 1 1 from sys.columns where object_id = object_id('customerApp') and name = 'multisig')
	ALTER TABLE customerApp ADD multisig bit null
go
ALTER proc [dbo].[spGetCustomerApps]
@customerID int
as
	select 
		a.[id]
		,a.[customerID]
		,a.groupID 
		,a.recreateInterval
		,a.recreateCheckDate 
		,a.[name]
		,[exchangeID]
		,[apiKey]
		,a.[secretKeyID]
		,[signerKeyID]
		,[bankID]
		,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
		,[plaidID]
		,cardExternalID 
		,[proxyID]
		,[createDate]
		,a.[deleteDate]
		,a.[updateDate]
		,[updateBy]
		,[locked]
		,[lockedType]
		,autoReplinish 
		,autoReplinishMinTrigger
		,autoReplinishAmount
		,archiveDate 
		
		,investTypeID
		,investAccountID
		,investAccessKey
		,investSecretKeyID
		,investUsername
		,investPassword

		,multisig

	from customerApp  a
	where a.deleteDate is null
	and a.customerID = @customerID
	and a.archiveDate is null

	--dependancies
	select a.id, p.name, 1 'type'
	from customerApp  a inner join destinationProfile p on p.withdrawAppID =a.id
	where a.deleteDate is null and p.deleteDate is null
	and a.customerID = @customerID
	and a.archiveDate is null
	union
	select a.id, acc.name, 2 'type'
	from customerApp  a inner join customerAccount acc on acc.appGroupID = a.groupID   
	where a.deleteDate is null and acc.deleteDate is null
	and a.customerID = @customerID
	and a.archiveDate is null
	union
	select a.id, cast(d.frequency as nvarchar(50)), 3 'type'
	from customerApp  a inner join depositSchedule d on d.fromGroupAppID = a.groupID or d.toGroupAppID = a.groupID    
	where a.deleteDate is null and d.deleteDate is null
	and a.customerID = @customerID
	and a.archiveDate is null

	--floating wallet archived apps
	select a.id
		,a.groupID
		,a.name
		,[bankID]
		,a.secretKeyID 
		,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
		,[createDate]
		,archiveDate 
		,archiveScanDate
		,archiveLastTransferDate  
	from customerApp a
	where a.deleteDate is null
	and a.customerID = @customerID
	and a.archiveDate is not null
GO
if not exists (select * from sys.columns where object_id('investTransaction') = object_id and name='lostTxID')
	ALTER TABLE investTransaction ADD lostTxID nvarchar(300) null
GO
ALTER PROC [dbo].[spSaveInvestTransaction]
	@id INT,
	@customerID INT,
	@accountID int = null,
	@parentTransactionID INT=NULL,
	@fromWallet NVARCHAR(50)=null,
	@toWallet NVARCHAR(50)=null,
	@coinCode NVARCHAR(20)=null,
	@amount DECIMAL(38,18)= null,
	@amountFiat MONEY= null,
	@txID NVARCHAR(300)= null,
	@marketTxID NVARCHAR(300) = null,
	@confirmStatus TINYINT= null,
	@confirmDate DATETIME= null,
	@typeID INT=null,
	@userID INT= null,
	@lastError NVARCHAR(MAX)= null,
	@lostTxID NVARCHAR(300)= null
AS
	IF @id<=0
	BEGIN
		--check for existing
		select @id = id from investTransaction where parentTransactionID = @parentTransactionID and typeID = @typeID
		if @id > 0
		begin
			SELECT @id id
			return
		end
		

		INSERT dbo.investTransaction
		(
		    customerID,
		    accountID,
			parentTransactionID,
		    fromWallet,
		    toWallet,
		    coinCode,
		    amount,
		    amountFiat,
		    txID,
			marketTxID,
		    confirmStatus,
		    confirmDate,
		    typeID,
		    createDate,
		    createBy,
		    updateDate,
		    updateBy,
		    lastError,
			lostTxID
		)
		VALUES
		(   @customerID,
		    @accountID,
			@parentTransactionID,
		    @fromWallet,
		    @toWallet,  
		    @coinCode,  
		    @amount,    
		    @amountFiat,
		    @txID,      
			@marketTxID,
		    @confirmStatus,
		    @confirmDate, 
		    @typeID,      
		    GETDATE(), -- createDate - datetime
		    @userID, 
		    GETDATE(), -- updateDate - datetime
		    @userID, 
		    @lastError,
			@lostTxID
		    )
		SELECT SCOPE_IDENTITY() id
    END
	ELSE
    BEGIN
		UPDATE dbo.investTransaction
		SET fromWallet=ISNULL(@fromWallet,fromWallet),
			toWallet=ISNULL(@toWallet,toWallet),
			coinCode=ISNULL(@coinCode,coinCode),
			amount=ISNULL(@amount,amount),
			amountFiat=ISNULL(@amountFiat,amountFiat),
			txID=ISNULL(@txID,txID),
			marketTxID=ISNULL(@marketTxID,marketTxID),
			confirmStatus=ISNULL(@confirmStatus,confirmStatus),
			confirmDate=ISNULL(@confirmDate,confirmDate),
			typeID=ISNULL(@typeID,typeID),
			updateBy=ISNULL(@userID,updateBy),
			lastError=ISNULL(@lastError,lastError),
			lostTxID =ISNULL(@lostTxID,lostTxID),
			updateDate=GETDATE()
		WHERE id=@id
		IF @@ROWCOUNT>0
			SELECT @id id
		ELSE
			SELECT 0 id
    END
GO

if not exists (select * from sys.columns where object_id('transactions') = object_id and name='lostTxID')
	ALTER TABLE transactions ADD lostTxID nvarchar(300) null
GO
ALTER proc [dbo].[spGetTransactions]
@customerID int,
@type int,
@fromDt datetime = null,
@toDt datetime = null,
@profileID int = null,
@status int = null,
@invoice int = null,
@scheduleID int = null,
@parentTransactionID int = null,
@exchangeTicketID int = null,
@toWallet nvarchar(50) = null,
@archived bit = null,
@id int = null,
@walletAddress nvarchar(50) = null
as
	declare @groupID int 
	select @groupID = groupID from customerApp where bankID = @walletAddress 

	SELECT distinct
		'sortOrder' = case when confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
						  when confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
						  else t.createDate end
	  ,t.[id]
      ,[scheduleID]
      ,[parentTransactionID]
      ,[destinationProfileID]
      ,[fromWallet]
      ,[toWallet]
      ,[fromCoinCode]
      ,t.[toCoinCode]
      ,[fromAmount]
      ,[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
      ,[toAmount]
      ,[toAmountFiat]
      ,[txID]
      ,[confirmStatus]
      ,[confirmDate]
      ,t.[type]
      ,t.[createDate]
      ,t.[createBy]
      ,[notes]
      ,[externalPrivateInvoiceID] 
      ,[externalPublicInvoiceID] 
	  ,[externalSalesInvoiceID]
      ,[internalInvoiceID]
	  ,'name' = case when t.type = 2 then 'Fee Replenish'
					when t.type = 3 then 'Tax Fee'
					when t.type != 9 then p.name 
					when w1.id is not null and (@walletAddress is null or t.toGroupID != @groupID)  then 'To'
					when w2.id is not null then 'From'
					else 'unknown'
			    end
	  ,'description' = case when t.type = 2 then ''
							when t.type != 9 then left(p.description,20)
							when w2.id is not null and (@walletAddress is null or t.toGroupID != @groupID) then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
							when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
							else 'unknown'
					end
	  ,p.profileType 
	  ,'withdrawExchangeID' = app.exchangeID 
	  ,[invoice]
	  ,[po]
	  ,transactionSpeeed
	  ,exchangeTicketID
	  ,exchangeState
	  ,exchangePauseReason 
	  ,exchangeData 
	  ,agreementID
	  ,'runningBalance' = b.balance 
	  ,timeToComplete
	  ,replenishAmountFiat
	  ,'lastError' = left(lastError,300)
	  ,'publicInvoiceID' = iPublic.id
	  ,'publicInvoiceStatus' = case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'privateInvoiceID' = iPrivate.id
	  ,'privateInvoiceStatus' = iPrivate.status
	  ,'salesInvoiceID' = iSales.id
	  ,'salesInvoiceStatus' = case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'subTotal' = case when t.type in (8,9) then toAmountFiat else iPrivate.subTotal end
	  ,iPrivate.networkFee 
	  ,iPrivate.exchangeFee
	  ,withdrawInvoiceID   
	  ,refundTxID  
	  ,'withdrawBankName' = app.bankName 
	  ,'publicQBcat' = aPu.accountingCategory
	  ,'privateQBcat' = aPr.accountingCategory 
	  ,t.archiveDate 
	  ,'createByName' = u.fname
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,'additionalReserve' = reserves.amount 
	  ,t.cancelBy
	  ,t.lostTxID
	FROM [dbo].[transactions] t
		inner join [destinationProfile] p on p.id = t.destinationProfileID 
		inner join customerAddress aPr on aPr.id = p.addressID 
		left join customerApp app on app.id = p.withdrawAppID 
		left join customerAddress aPu on apu.id = p.publicAddressID 
		left join customerApp w1 on w1.customerID = t.customerID and t.fromGroupID = w1.groupID and t.fromCoinCode = isnull(w1.bankName,'USDC') --and t.fromWallet = @walletAddress 
		left join customerApp w2 on w2.customerID = t.customerID and t.toGroupID = w2.groupID and t.toCoinCode = isnull(w2.bankName,'USDC')  --and t.toWallet = @walletAddress 
		left join customerAccount ca1 on w1.groupID = ca1.appGroupID 
		left join customerAccount ca2 on w2.groupID = ca2.appGroupID 
		left join customerAccountBalance b on t.id = b.transactionID and ( 
			(t.type in (1,8)  and b.accountID = ca2.id)
			or
			(t.type not in (1,8,9) and b.accountID = ca1.id)
			or 
			(t.type = 9 and ca2.id = b.accountID and w1.groupID  != @groupID )
			or 
			(t.type = 9 and ca1.id = b.accountID and w1.groupID = @groupID )
			)
		left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		left join (select i.id, 
					'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
					'subTotal' = sum(item.amountFiat + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
					i.networkFee,
					i.exchangeFee 
				   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
				   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee 
				  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
		left join users u on u.id = t.createBy 
	where t.customerID = @customerID 
		and (@type=-1 or t.[type] = @type)
		and (@type<>8 or destinationProfileID >0)
		and (@fromDt is null or t.createDate >= @fromDt)
		and (@toDt is null or t.createDate <= @toDt)
		and (@profileID is null or destinationProfileID = @profileID)
		and (@status is null or confirmStatus = @status)
		and (@scheduleID is null or scheduleID = @scheduleID) 
		and (@parentTransactionID is null or parentTransactionID = @parentTransactionID)
		and (@exchangeTicketID is null or exchangeTicketID = @exchangeTicketID)
		and (@toWallet is null or toWallet like @toWallet + '%')
		and (@archived is null or (@archived = 0 and t.archiveDate is null) or (@archived = 1 and t.archiveDate is not null))
		and (@invoice is null 
				or (@invoice=1 and [externalPublicInvoiceID] is not null and [externalPrivateInvoiceID] is not null and [internalInvoiceID] is not null)
				or (@invoice=2 and [internalInvoiceID] is not null)
				or (@invoice=3 and [externalPublicInvoiceID] is not null )
				or (@invoice=4 and [externalPrivateInvoiceID] is not null )
				or (@invoice=5 and [internalInvoiceID] is null)
				or (@invoice=6 and [externalPublicInvoiceID] is null )
				or (@invoice=7 and [externalPrivateInvoiceID] is null )
			)
		and (@id is null or t.id = @id)
		and (@walletAddress is null or t.fromGroupID = @groupID or t.toGroupID = @groupID)
	order by sortOrder desc
GO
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
@confirmStatus tinyint = null,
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
end
else
begin
	declare @extfromAmountFiat money, @extToAmountFiat money, @extConfirmStatus tinyint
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
	  ,lostTxID = isnull(@lostTxID,lostTxID)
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
end

commit transaction

select id, txID 
from transactions 
where id = @id
GO