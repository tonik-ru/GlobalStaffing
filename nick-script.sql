alter table transactions add externalSalesInvoiceID int null
go
alter table customeraddress add emailAddress nvarchar(100) null
go
alter table agreement add agreementType tinyint null
go
ALTER TABLE dbo.transactions ADD agreementID int NULL
GO
ALTER TABLE dbo.transactions ADD CONSTRAINT FK_transactions_agreement FOREIGN KEY (agreementID) REFERENCES dbo.agreement (id) ON UPDATE  NO ACTION  ON DELETE  NO ACTION 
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
@externalSalesInvoiceID int = null,
@internalInvoiceID int = null,
@po nvarchar(100) = null,
@invoice nvarchar(100) = null,
@invoiceDate datetime = null,
@transactionSpeeed tinyint = null,
@exchangeTicketID int = null,
@lastError nvarchar(max) = null,
@agreementID int = null
as

if @id <= 0
begin
	if @destinationProfileID is null and @type = 1
		select @destinationProfileID = id from destinationProfile where customerID = @customerID  and incomingTransfer =1
	else if  @destinationProfileID is null and @type in (2,3)
	begin
		select @destinationProfileID = id from destinationProfile where customerID = @customerID  and incomingTransfer =2
		if @destinationProfileID is null
			select @destinationProfileID = id from destinationProfile where customerID = @customerID  and incomingTransfer =1
	end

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
			,updateBy
			,updateDate
			,lastError
			,agreementID)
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
			@createBy,
			getdate(), 
			@lastError,
			@agreementID 
	select @id = SCOPE_IDENTITY()
end
else
	UPDATE [dbo].[transactions]
		SET 
		[scheduleID] = isnull(@scheduleID,[scheduleID])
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
	  ,agreementID = isnull(@agreementID,agreementID)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	  ,lastError = @lastError 
	WHERE id = @id

select 'id' = @id
GO
ALTER proc [dbo].[spSaveInvoice]
	@id int,
	@customerID int,
	@addressID int = null,
	@exchangeFee decimal(18,2) = null,
	@networkFee money = null,
	@discount money = null,
	@shipping money = null,
	@tax money = null,
	@memo nvarchar(max) = null,
	@attachment nvarchar(50) = null,
	@transactionID int = null,
	@invoiceType int = null,
	@accountingSyncDate datetime = null,
	@accountingError nvarchar(max) = null,
	@accountingID int = null,

	@deleteItems bit = null
as

if @customerID < 0
begin
	if exists(select 1 from transactions where externalPrivateInvoiceID = @id)
		RAISERROR (N'Invoice used as Private', 16, 1)

	update payoutInvoice set deleteDate = getdate() where id = @id
	update transactions set externalPublicInvoiceID = null where externalPublicInvoiceID = @id
	update transactions set internalInvoiceID = null where internalInvoiceID = @id
	update transactions set externalSalesInvoiceID = null where externalSalesInvoiceID = @id
end
else if @id <= 0
begin
	if @addressID is null and @transactionID is not null
	begin
		declare @tType int
		select @tType = type from transactions where id = @transactionID 

		if @invoiceType = 1
			select @addressID = addressID  
			from destinationProfile 
			where (
					(@tType= 1 and  incomingTransfer=1) --incoming income
					or 
					(@tType in(2,3) and  incomingTransfer=2) --service fees
				 )
			and customerID= @customerID 
			and profileType = 1 --wallet/wallet
		else if @invoiceType = 2
			select @addressID = publicAddressID   
			from destinationProfile 
			where (
					(@tType= 1 and  incomingTransfer=1) --incoming income
					or 
					(@tType in(2,3) and  incomingTransfer=2) --service fees
				 )
			and customerID= @customerID 
			and profileType = 1 --wallet/wallet
		else
			select @addressID = addressID 
			from transactions t inner join destinationProfile d on d.id = t.destinationProfileID and t.id = @transactionID 
	end

	if @invoiceType = 1 and @addressID is null
		RAISERROR (N'Recipient Address missing', 16, 1)
	else if @addressID is null
		select @id = 0
	else
	begin		 
		insert into payoutInvoice (
			customerID,
			addressID,
			exchangeFee,
			networkFee,
			discount,
			shipping,
			tax,
			memo,
			attachment,
			createDate)
		select @customerID,
			@addressID,
			@exchangeFee,
			@networkFee,
			@discount,
			@shipping,
			@tax,
			@memo,
			@attachment,
			getdate()

		select @id = SCOPE_IDENTITY()

		if @invoiceType = 1
			update transactions set externalPrivateInvoiceID = @id where id = @transactionID 
		else if @invoiceType = 2
			update transactions set externalPublicInvoiceID = @id where id = @transactionID 
		else if @invoiceType = 3
			update transactions set externalSalesInvoiceID = @id where id = @transactionID 
		else if @invoiceType = 4
			update transactions set internalInvoiceID = @id where id = @transactionID 
	end
end
else
	update payoutInvoice set
		exchangeFee = isnull(@exchangeFee,exchangeFee),
		networkFee = isnull(@networkFee,networkFee),
		discount = isnull(@discount,discount),
		shipping = isnull(@shipping,shipping),
		tax = isnull(@tax,tax),
		memo = isnull(@memo,memo),
		attachment = isnull(@attachment,attachment),
		accountingSyncDate = isnull(@accountingSyncDate, accountingSyncDate),
		accountingError = isnull(@accountingError,accountingError),
		accountingID = isnull(@accountingID,accountingID),
		updatedate = getdate()
	where id = @id

if @deleteItems = 1
	delete from payoutInvoiceItem where invoiceID = @id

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
@parentTransactionID int = null
as
	SELECT t.[id]
      ,[scheduleID]
      ,[parentTransactionID]
      ,[destinationProfileID]
      ,[fromWallet]
      ,[toWallet]
      ,[fromCoinCode]
      ,t.[toCoinCode]
      ,[fromAmount]
      ,[fromAmountFiat]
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
	  ,p.name 
	  ,p.profileType 
	  ,[invoice]
	  ,[po]
	  ,transactionSpeeed
	  ,exchangeTicketID

	  ,'publicInvoiceID' = iPublic.id
	  ,'publicInvoiceStatus' = case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'privateInvoiceID' = iPrivate.id
	  ,'privateInvoiceStatus' = iPrivate.status
	  ,'salesInvoiceID' = iSales.id
	  ,'salesInvoiceStatus' = case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'subTotal' = iPrivate.subTotal 
	FROM [dbo].[transactions] t
		inner join [destinationProfile] p on p.id = t.destinationProfileID 
		inner join customerAddress a on a.id = p.addressID 
		left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		left join (select i.id, 
					'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
					'subTotal' = sum(item.amountFiat + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0))
				   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
				   group by i.id, i.accountingError, i.accountingSyncDate
				  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		
	where t.customerID = @customerID 
		and (@type=-1 or t.[type] = @type)
		and (@fromDt is null or t.createDate >= @fromDt)
		and (@toDt is null or t.createDate <= @toDt)
		and (@profileID is null or destinationProfileID = @profileID)
		and (@status is null or confirmStatus = @status)
		and (@scheduleID is null or scheduleID = @scheduleID) 
		and (@parentTransactionID is null or parentTransactionID = @parentTransactionID)
		and (@invoice is null 
				or (@invoice=1 and [externalPublicInvoiceID] is not null and [externalPrivateInvoiceID] is not null and [internalInvoiceID] is not null)
				or (@invoice=2 and [internalInvoiceID] is not null)
				or (@invoice=3 and [externalPublicInvoiceID] is not null )
				or (@invoice=4 and [externalPrivateInvoiceID] is not null )
				or (@invoice=5 and [internalInvoiceID] is null)
				or (@invoice=6 and [externalPublicInvoiceID] is null )
				or (@invoice=7 and [externalPrivateInvoiceID] is null )
			)
	order by t.[createDate] desc
GO
ALTER proc [dbo].[spGetInvoiceToSync]
@customerID int 
as

declare @ids table (id int primary key, dt datetime, toCoin nvarchar(10), transactionType int)

insert into @ids
select 
	[pi1].id,
	isnull(t.invoiceDate, pi1.createDate),
	t.toCoinCode,
	t.type  
from transactions t 
		inner join payoutInvoice [pi1] on [pi1].id = t.externalPrivateInvoiceID
		inner join customerAddress ca1 on ca1.id = [pi1].addressID 
where
ca1.type=1 and t.externalPrivateInvoiceID is not null and [pi1].accountingError is null and [pi1].accountingSyncDate is null
and confirmStatus = 2 --completed
and t.customerID = @customerID 

UNION -- add public

select 
	[pi2].id,
	isnull(t.invoiceDate, pi2.createDate),
	t.toCoinCode,
	t.type  
from transactions t 
		inner join payoutInvoice [pi2] on [pi2].id = t.externalPublicInvoiceID 
		inner join customerAddress ca2 on ca2.id = [pi2].addressID 
where
ca2.type=2 and t.externalPublicInvoiceID is not null and [pi2].accountingError is null and [pi2].accountingSyncDate is null
and confirmStatus = 2 --completed
and t.customerID = @customerID 

UNION -- add sale

select 
	[pi3].id,
	isnull(t.invoiceDate, pi3.createDate),
	t.toCoinCode,
	100  
from transactions t 
		inner join payoutInvoice [pi3] on [pi3].id = t.externalSalesInvoiceID 
where
t.externalSalesInvoiceID is not null and [pi3].accountingError is null and [pi3].accountingSyncDate is null
and confirmStatus = 2 --completed
and t.customerID = @customerID 

--and (accountingSyncDate is null or accountingSyncDate < [pi].updateDate)

select i.id,
	'invoiceDate' = ids.dt,
	ids.toCoin, 
	ids.transactionType,
	i.customerID,
	'accountingCompany'= case when ca.type=1 then c.accountingCompanyPrivate 
							when ca.type=2 then c.accountingCompanyPublic end,
	'accountingToken' = case when ca.type=1 then c.accountingTokenPrivate 
					when ca.type=2 then c.accountingTokenPublic end,
	'accountingTokenExpireDate' = case when ca.type=1 then c.accountingTokenExpireDatePrivate 
					when ca.type=2 then c.accountingTokenExpireDatePublic end,
	ca.accountingVendor,
	ca.accountingCategory,
	ca.type,
	discount,
	shipping,
	tax,
	i.exchangeFee,
	networkFee,
	i.accountingID,
	'accountingCustomer'= case when ca.type=1 then cc.accountingCustomerIDPrivate 
					when ca.type=2 then cc.accountingCustomerIDPublic end,
	'coinID' = cc.id  
from payoutInvoice i inner join @ids as ids on i.id = ids.id
	inner join customer c on c.id = i.customerID 
	inner join customerAddress ca on ca.id = i.addressID 
	inner join customerCoinCode cc on c.id = cc.customerID  and ids.toCoin = cc.coinCode 

UNION -- add sale

select i.id,
	'invoiceDate' = ids.dt,
	ids.toCoin, 
	ids.transactionType,
	i.customerID,
	'accountingCompany'= p.accountingCompanySale ,
	'accountingToken' = p.accountingTokenSale ,
	'accountingTokenExpireDate' = p.accountingTokenExpireDateSale ,
	'accountingVendor' = '',
	'accountingCategory' = '',
	'type' = '',
	discount,
	shipping,
	tax,
	i.exchangeFee,
	networkFee,
	i.accountingID,
	'accountingCustomer'= ip.name + '|' + ip.company +'|' + ip.address1 +'|' + ip.address2 +'|' + ip.city +'|' + ip.state +'|' + ip.country +'|' + ip.phone +'|' + ip.emailAddress,
	'coinID' = 0  
from payoutInvoice i inner join @ids as ids on i.id = ids.id and ids.transactionType = 100
	inner join intermediateTransaction it on it.parentTransactionID = ids.id 
	inner join intermediateProfile ip on ip.id = it.intermediateProfileID 
	inner join destinationProfile p on it.destinationProfileID = p.id 
	inner join customer c on c.id = i.customerID 




select invoiceID,
 	description,
	'amount' = item.qty * item.amountFiat
from payoutInvoiceItem item inner join @ids as ids on item.invoiceID = ids.id 
GO
ALTER proc [dbo].[spGetAddresses]
@customerID int
as
	SELECT a.[id]
		  ,[company]
		  ,[address1]
		  ,[address2]
		  ,[city]
		  ,[state]
		  ,[zip]
		  ,[country]
		  ,a.[name]
		  ,[phone]
		  ,a.[createDate]
		  ,[type]
		  ,[accountingVendor]
		  ,[accountingCategory]
		  ,[emailAddress]
		  ,'locked' = p.locked
	  FROM [dbo].[customerAddress] a left join destinationProfile p on p.locked = 1 and ( a.id = p.addressID or a.id = p.publicAddressID )
	where a.deleteDate is null and a.customerID = @customerID 
	order by a.name
GO
ALTER proc [dbo].[spSaveAddress]
	@id int = null,
	@customerID int = null,
    @company nvarchar(50) = null,
	@address1 nvarchar(50) = null,
	@address2 nvarchar(50) = null,
	@city nvarchar(50) = null,
	@state nvarchar(50) = null,
	@zip nvarchar(50) = null,
	@country nvarchar(50) = null,
	@name nvarchar(50) = null,
    @phone nvarchar(50) = null,
	@type int,
	@accountingVendor nvarchar(50) = null,
	@accountingCategory nvarchar(50) = null,
	@emailAddress nvarchar(100) = null,
	@createBy int = null
as
	if @type <= 0
	begin
		if exists(select 1 from destinationProfile where locked = 1 and deleteDate is null and (addressID = @id or publicAddressID = @id))
			RAISERROR (N'Recipient mapped to locked profile', 16, 1)

		update [customerAddress] set deleteDate = getdate(), updateby = @createBy, updateDate=getdate()  where id = @id
	end
	else if @id <= 0
	begin
		INSERT INTO [dbo].[customerAddress]
           ([customerID]
           ,[company]
           ,[address1]
           ,[address2]
           ,[city]
           ,[state]
           ,[zip]
           ,[country]
           ,[name]
           ,[phone]
           ,[createDate]
           ,[createBy]
           ,[type]
           ,[accountingVendor]
           ,[accountingCategory]
		   ,emailAddress 
		   ,updateBy
		   ,updateDate )
		select
			@customerID,
			@company, 
			@address1,
			@address2,
			@city,
			@state,
			@zip,
			@country,
			@name,
			@phone,
			getdate(),
			@createBy,
			@type,
			@accountingVendor,
			@accountingCategory,
			@emailAddress,
			@createBy,
			getdate()    

		select @id = SCOPE_IDENTITY()
	end
	else
		UPDATE [dbo].[customerAddress]
		   SET [company] = @company 
			  ,[address1] = @address1 
			  ,[address2] = @address2 
			  ,[city] = @city 
			  ,[state] = @state 
			  ,[zip] = @zip 
			  ,[country] = @country 
			  ,[name] = @name 
			  ,[phone] = @phone 
			  ,[updateDate] = GETDATE() 
			  ,[updateBy] = @createBy 
			  ,[type] = @type 
			  ,[accountingVendor] = @accountingVendor 
			  ,[accountingCategory] = @accountingCategory
			  ,[emailAddress] = @emailAddress
		WHERE id = @id 

	select 'id' = @id
GO
ALTER proc [dbo].[spCreateAgreement]
@customerID int,
@amount money,
@source tinyint,
@type tinyint,
@tempWalletTxID nvarchar(300) = null
as

begin transaction
	if @tempWalletTxID is null or not exists(select 1 from agreement where tempWalletTxID = @tempWalletTxID)
	begin
		insert into agreement (customerID, createDate, counterID, amount, source, agreementType, tempWalletTxID)
		select @customerID,
			GETDATE(),
			isnull((select max(counterID) from agreement where customerID = @customerID),0) + 1 ,
			@amount,
			@source,
			@type,
			@tempWalletTxID
 
		select top 1 id, counterID from agreement where @customerID = @customerID order by id desc
	end
	else
	begin
		select top 1 id, counterID from agreement where tempWalletTxID = @tempWalletTxID
	end
	
commit transaction
GO



if exists(select top 1 1 from sys.procedures where name='spGetRandomIntermediateProfile')
	drop proc spGetRandomIntermediateProfile
GO
create proc spGetRandomIntermediateProfile
	@customerID int
as
	select top 1 * from intermediateProfile
	where id not in(
		select intermediateProfileID
		from intermediateTransaction
		where customerID = @customerID and dt>DATEADD(m,-1,getdate()))
	order by newid()
GO
if exists(select top 1 1 from sys.procedures where name='spUpdateIntermediateProfile')
	drop proc spUpdateIntermediateProfile
go
create proc spUpdateIntermediateProfile
	@id int,
	@entryWallet nvarchar(50),
	@privateKeyID nvarchar(500)
as
	select id from intermediateProfile where id = @id and privateKeyID is null
	update intermediateProfile set entryWallet = @entryWallet, privateKeyID= @privateKeyID
	where id = @id and privateKeyID is null
GO
if exists(select top 1 1 from sys.procedures where name='spSaveIntermediateTransaction')
	drop proc spSaveIntermediateTransaction
go
create proc spSaveIntermediateTransaction
	@id int,
	@customerID int = NULL,
	@destinationProfileID int = NULL,
	@intermediateProfileID int = NULL,
	@parentTransactionID int = NULL,
	@dt datetime = NULL,
	@amount decimal(38, 18) = NULL,
	@txID nvarchar(300) = NULL,
	@confirmStatus tinyint = NULL,
	@accountingSyncDate datetime = NULL,
	@accountingError nvarchar(max) = NULL,
	@accountingID int = NULL
as
	if @id<=0
	begin
		insert intermediateTransaction(customerID,destinationProfileID,intermediateProfileID,parentTransactionID,dt,amount,txID,confirmStatus,accountingSyncDate,accountingError,accountingID)
		select @customerID,@destinationProfileID,@intermediateProfileID,@parentTransactionID,@dt,@amount,@txID,@confirmStatus,@accountingSyncDate,@accountingError,@accountingID 
		select SCOPE_IDENTITY() id
	end
	else
		if @customerID is null
		begin
			delete from intermediateTransaction  where id=@id
			select @id id
		end
		else
		begin
			update intermediateTransaction
			set customerID = @customerID,
				destinationProfileID  = ISNULL(@destinationProfileID,destinationProfileID),
				intermediateProfileID  = ISNULL(@intermediateProfileID,intermediateProfileID),
				parentTransactionID  = ISNULL(@parentTransactionID,parentTransactionID),
				dt  = ISNULL(@dt,dt),
				amount  = ISNULL(@amount,amount),
				txID  = ISNULL(@txID,txID),
				confirmStatus  = ISNULL(@confirmStatus,confirmStatus),
				accountingSyncDate  = ISNULL(@accountingSyncDate,accountingSyncDate),
				accountingError  = @accountingError,
				accountingID  = ISNULL(@accountingID,accountingID)
			where id=@id
			select id from intermediateTransaction where id=@id
		end
GO
if exists(select top 1 1 from sys.procedures where name='spGetIntermediateProfile')
	drop proc spGetIntermediateProfile
go
create proc spGetIntermediateProfile
	@id int
as
	select * from intermediateProfile where id=@id
GO
if exists(select top 1 1 from sys.procedures where name='spGetIntermediateTransaction')
	drop proc spGetIntermediateTransaction
GO
create proc spGetIntermediateTransaction
	@customerID int,
	@parentTransactionID int
as
	select * from intermediateTransaction
	where customerID = @customerID and parentTransactionID = @parentTransactionID 
GO
if exists(select top 1 1 from sys.tables where name='intermediateTransaction')
	drop table [dbo].[intermediateTransaction]
go
CREATE TABLE [dbo].[intermediateTransaction](
	[id] [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[customerID] [int] NULL,
	[destinationProfileID] [int] NULL,
	[intermediateProfileID] [int] NULL,
	[parentTransactionID] [int] NULL,
	[dt] [datetime] NULL,
	[amount] [decimal](38, 18) NULL,
	[txID] [nvarchar](300) NULL,
	[confirmStatus] [tinyint] NULL,
	[accountingSyncDate] [datetime] NULL,
	[accountingError] [nvarchar](max) NULL,
	[accountingID] [int] NULL
)
GO
ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_customer] FOREIGN KEY([customerID])
REFERENCES [dbo].[customer] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_customer]
GO

ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_destinationProfile] FOREIGN KEY([destinationProfileID])
REFERENCES [dbo].[destinationProfile] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_destinationProfile]
GO

ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_intermediateProfile] FOREIGN KEY([intermediateProfileID])
REFERENCES [dbo].[intermediateProfile] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_intermediateProfile]
GO

ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_transactions] FOREIGN KEY([parentTransactionID])
REFERENCES [dbo].[transactions] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_transactions]
GO

ALTER proc [dbo].[spInsertIncomingTransaction]
	@id int,
	@customerID int,
	@fromWallet nvarchar(50),
	@toWallet nvarchar(50),
	@coinCode nvarchar(20),
	@amount decimal(38,18),
	@amountFiat money,
	@txID nvarchar(128),
	@confirmStatus tinyint=null,
	@confirmDate datetime=null,
	@createBy int=null,
	@notes nvarchar(max)=null,
	@agreementID int=null
AS
	if @id<=0 and not exists(select top 1 1 from transactions where customerID = @customerID and txID =@txid)
	begin
		declare @profileID int
		select @profileID=id from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1

		if @agreementID is null 
			select @agreementID = id from agreement where entryWalletTxID = @txID 

		insert transactions (
			customerID,
			destinationProfileID,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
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
			agreementID)
		select @customerID,
			@profileID,
			@fromWallet,
			@toWallet,
			@coinCode,
			@coinCode,
			@amount,
			@amountFiat,
			@amount,
			@amountFiat,
			@txID,
			@confirmStatus,
			@confirmDate,
			1,
			getdate(),
			@createBy,
			@notes,
			@agreementID 

		select SCOPE_IDENTITY() id, @id oldID
	end
	else
	begin
		select id, id oldID from transactions where customerID = @customerID and txID =@txid
		update transactions
		set confirmStatus =@confirmStatus, 
			confirmDate = @confirmDate,
			createBy = @createBy,
			notes = @notes,
			agreementID = isnull(@agreementID,agreementID)
		where customerID = @customerID and txID =@txid
	end
GO
