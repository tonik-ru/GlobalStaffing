
IF EXISTS (SELECT TOP 1 1 FROM sys.columns WHERE object_id=OBJECT_ID('transactionFees') AND name='craeteBy')
BEGIN
	BEGIN TRANSACTION
		EXECUTE sp_rename N'dbo.transactionFees.craeteBy', N'Tmp_createBy', 'COLUMN' 
		EXECUTE sp_rename N'dbo.transactionFees.Tmp_createBy', N'createBy', 'COLUMN' 
		ALTER TABLE dbo.transactionFees SET (LOCK_ESCALATION = TABLE)
	COMMIT
END
GO
IF NOT EXISTS(SELECT TOP 1 1 FROM sys.columns WHERE object_id=OBJECT_ID('transactionFees') AND name='txID')
	ALTER TABLE transactionFees
	ADD txID NVARCHAR(300) NULL, taskID INT NULL
GO
IF EXISTS(SELECT TOP 1 1 FROM sys.procedures WHERE name='spInsertTransactionFee')
	DROP PROC spInsertTransactionFee
GO
CREATE PROC spInsertTransactionFee
	@transactionID INT,
	@customerID INT,
	@userID INT,
	@amount MONEY,
	@spent MONEY,
	@typeID INT,
	@txID NVARCHAR(300)=NULL,
	@taskID INT=NULL 
AS
	INSERT transactionFees(transactionID,customerID,createDate,createBy,amount,spent,typeID,txID,taskID)
	SELECT @transactionID,@customerID,GETDATE(),@userID,@amount,@spent,@typeID,@txID,@taskID
	SELECT SCOPE_IDENTITY() id
GO
if not exists(select top 1 1 from sys.tables where name='reserveTransactions')
	create table reserveTransactions(
		id int IDENTITY(1,1) PRIMARY KEY,
		customerID int,
		parentTransactionID int,
		fromWallet nvarchar(50),
		toWallet nvarchar(50),
		coinCode nvarchar(20),
		amount decimal(38,18),
		txID nvarchar(300),
		confirmStatus int null,
		confirmDate datetime null)
GO
if exists(select top 1 1 from sys.procedures where name='spSaveReserveTransaction')
	drop proc spSaveReserveTransaction
go
create proc spSaveReserveTransaction
	@id int,
	@customerID int=null,
	@parentTransactionID int=null,
	@fromWallet nvarchar(50)=null,
	@toWallet nvarchar(50)=null,
	@coinCode nvarchar(20)=null,
	@amount decimal(38,18)=null,
	@txID nvarchar(300)=null,
	@confirmStatus int =null
as
	if @id<=0
	begin
		if @customerID is null or @parentTransactionID is null or @fromWallet is null or @toWallet is null or @coinCode is null or @amount is null
			THROW 50000,'Invalid Argument',1
		insert reserveTransactions (customerID,parentTransactionID,fromWallet,toWallet,coinCode,amount,txID,confirmStatus,confirmDate)
		select @customerID,@parentTransactionID,@fromWallet,@toWallet,@coinCode,@amount,@txID,@confirmStatus,getdate()
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update reserveTransactions
		set txID = isnull(@txid,txID),
			confirmStatus = isnull(@confirmStatus, confirmStatus ),
			confirmDate = getDate()
		where id=@id
		select id from reserveTransactions where id=@id
	end
go
if exists(select top 1 1 from sys.procedures where name='spGetReserveTransaction')
	drop proc spGetReserveTransaction
go
create proc spGetReserveTransaction
	@customerID int,
	@parentTransactionID int=null
as
	select * from reserveTransactions 
	where customerID=@customerID and (@parentTransactionID is null or parentTransactionID = @parentTransactionID)
GO
if not exists (select top 1 1 from sys.columns where object_id = object_id('transactions') and name = 'reserveProfileID')
	alter table transactions add reserveProfileID int null, reserveAmount decimal(38,18) null
GO
ALTER proc [dbo].[spSaveTransaction]
	@id int,
	@customerID int,
	@scheduleID int = null,
	@parentTransactionID int = null,
	@destinationProfileID int = null,
	@fromWallet nvarchar(50) = null,
	@toWallet nvarchar(50) = null,
	@fromCoinCode nvarchar(20) = null,
	@toCoinCode nvarchar(20) = null,
	@fromAmount decimal(38,18) = null,
	@fromAmountFiat money = null,
	@toAmount decimal(38,18) = null,
	@toAmountFiat money = null,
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
	@reserveProfileID int = null,
	@reserveAmount decimal(38,18) = null
as

declare @runningBalanceDeposit money = null, @depositWalletID int = null, @depositTypeID int = null
declare @runningBalanceWithdraw money = null, @withdrawWalletID int = null, @withdrawTypeID int = null

--return existing pending-refund record if exists
if @id <= 0 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8 and txID is null)
begin
	select id from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8 and txID is null
	return
end
	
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
	select @toCoinCode = toCoinCode from transactions where id = @id
if @fromCoinCode is null and @id > 0
	select @fromCoinCode = fromCoinCode from transactions where id = @id

select top 1 @depositWalletID = id, @depositTypeID = typeID  from customerAccount where appid = (select top 1 id from customerApp where customerID = @customerID and bankID = @toWallet and isnull(bankName,'USDC') = @toCoinCode and deleteDate is null) and deleteDate is null
select top 1 @withdrawWalletID = id, @withdrawTypeID = typeID  from customerAccount where appid = (select top 1 id from customerApp where customerID = @customerID and bankID = @fromWallet and isnull(bankName,'USDC') = @fromCoinCode and deleteDate is null) and deleteDate is null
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
           ,[fromCoinCode]
           ,[toCoinCode]
           ,[fromAmount]
           ,[fromAmountFiat]
           ,[toAmount]
           ,[toAmountFiat]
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
			,reserveProfileID
			,reserveAmount)
	select	@customerID,
			@scheduleID,
			@parentTransactionID,
			@destinationProfileID,
			@fromWallet,
			@toWallet,
			@fromCoinCode,
			@toCoinCode,
			@fromAmount,
			@fromAmountFiat,
			@toAmount,
			@toAmountFiat,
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
			@reserveProfileID,
			@reserveAmount
	select @id = SCOPE_IDENTITY()

	if @depositWalletID is not null
	begin
		if @depositTypeID = 1
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @depositWalletID,@id,@runningBalanceDeposit   
		else
			insert into customerAccountBankBalance (accountID,createDate,amount,currency,pending)
			select @depositWalletID, getdate(), @runningBalanceDeposit, @toCoinCode, 0 
	end
	if @withdrawWalletID is not null
	begin
		if @withdrawTypeID = 1
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @withdrawWalletID,@id,@runningBalanceWithdraw   
		else
			insert into customerAccountBankBalance (accountID,createDate,amount,currency,pending)
			select @withdrawWalletID, getdate(), @runningBalanceWithdraw , @fromCoinCode, 0 
	end
end
else
begin
	declare @extfromAmountFiat money, @extToAmountFiat money
	select @extfromAmountFiat = isnull(fromAmountFiat,0), @extToAmountFiat = isnull(toAmountFiat,isnull(fromAmountFiat,0)) from [transactions] where id = @id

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
			insert into customerAccountBankBalance (accountID,createDate,amount,currency,pending)
			select @depositWalletID, getdate(), dbo.fAvailableBalanace(@customerID,@toWallet, @id, '') +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), @toCoinCode, 0 			
	end
	if @withdrawWalletID is not null
	begin
		if @withdrawTypeID = 1
			update customerAccountBalance set
				balance = balance + isnull(@extfromAmountFiat,0) - isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0))
			where transactionID = @id and accountID = @withdrawWalletID 
		else
			insert into customerAccountBankBalance (accountID,createDate,amount,currency,pending)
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
	  ,lastError = @lastError
	WHERE id = @id
end

commit transaction

select 'id' = @id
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
	SELECT distinct
		'sortOrder' = case when confirmStatus = 1 then dateadd(DAY,1,getdate())
						  when confirmStatus in (4,5) then getdate()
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
	  ,'name' = case when t.type != 9 then p.name 
					when w1.id is not null and (@walletAddress is null or t.toWallet != @walletAddress)  then 'To'
					when w2.id is not null then 'From'
					else 'unknown'
			    end
	  ,'description' = case when t.type != 9 then left(p.description,20)
							when w2.id is not null and (@walletAddress is null or t.toWallet != @walletAddress) then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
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
	  ,network.networkID
	  ,withdrawInvoiceID   
	  ,refundTxID  
	  ,'withdrawBankName' = app.bankName 
	  ,'publicQBcat' = aPu.accountingCategory
	  ,'privateQBcat' = aPr.accountingCategory 
	  ,t.archiveDate 
	  ,'createByName' = u.fname
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	FROM [dbo].[transactions] t
		inner join [destinationProfile] p on p.id = t.destinationProfileID 
		inner join customerAddress aPr on aPr.id = p.addressID 
		left join customerApp app on app.id = p.withdrawAppID 
		left join customerAddress aPu on apu.id = p.publicAddressID 
		left join customerApp w1 on w1.customerID = t.customerID and t.fromWallet = w1.bankID and t.fromCoinCode = isnull(w1.bankName,'USDC') --and t.fromWallet = @walletAddress 
		left join customerApp w2 on w2.customerID = t.customerID and t.toWallet = w2.bankID and t.toCoinCode = isnull(w2.bankName,'USDC')  --and t.toWallet = @walletAddress 
		left join customerAccount ca1 on w1.id = ca1.appID 
		left join customerAccount ca2 on w2.id = ca2.appID 
		left join customerAccountBalance b on t.id = b.transactionID and ( 
			(t.type in (1,8)  and b.accountID = ca2.id)
			or
			(t.type not in (1,8,9) and b.accountID = ca1.id)
			or 
			(t.type = 9 and ca2.id = b.accountID and w1.bankID  != @walletAddress )
			or 
			(t.type = 9 and ca1.id = b.accountID and w1.bankID = @walletAddress )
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
		left join (select transactionID, max(id) 'networkID', sum(networkFee) 'networkfee'  from networkTransaction group by transactionID) as network on t.id = network.transactionID   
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
		and (@archived is null or (@archived = 0 and archiveDate is null) or (@archived = 1 and archiveDate is not null))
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
		and (@walletAddress is null or t.fromWallet = @walletAddress or t.toWallet = @walletAddress)
	order by sortOrder desc
GO
if exists(select top 1 1 from sys.procedures where name='spSaveCustomerReserveWallet' )
	drop proc spSaveCustomerReserveWallet
GO
create proc spSaveCustomerReserveWallet
	@id int,
	@reserveID int = null,
	@address nvarchar(50) = null,
	@privateKeyID nvarchar(500) = null,
	@signerKeyID nvarchar(500) = null,
	@coinCode nchar(10) = null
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
			coinCode = isnull(@coinCode,coinCode)
		where id=@id
		select id from customerReserveWallet where id=@id
	end
GO
if exists(select top 1 1 from sys.procedures where name='spGetReservePool')
	drop proc spGetReservePool
GO
create proc spGetReservePool
	@customerID int=-1
AS
	if @customerID <=0
	begin
		select * from customerReserve
		select w.* from customerReserveWallet w
		inner join customerReserve r on r.id = w.reserveID 
	end
	else
	begin
		select cr.* from customerReserve cr
		inner join customer c on c.reserveID = cr.id
		where c.id = @customerID

		select * from customerReserveWallet w
		inner join  customerReserve r on r.id = w.reserveID
		inner join customer c on c.reserveID = r.id
		where c.id = @customerID
	end
