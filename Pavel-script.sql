ALTER function [dbo].[NextTransaction] (@startDate datetime, @interval int, @stopDate datetime)
returns datetime
begin
	declare @dt datetime,@prevDt datetime, @counter int, @today datetime = convert(datetime,Convert(date, getdate()))

	if @stopDate is not null and @startDate > @stopDate
		return @startDate

	select @dt = null, @prevDt =convert(datetime,Convert(date, @startDate)), @counter = 0

	while 1=1
	begin
		if @interval = 1 --daily
			select @dt = DATEADD(Day, 1,@prevDt)
		else if @interval = 2 --weekly
			select @dt = DATEADD(WEEK, 1,@prevDt)
		else if @interval = 3 --month
			select @dt = DATEADD(MONTH, 1,@prevDt)
		else
		begin
			--invalid interval
			select @dt = null
			break	
		end
		
		if @startDate > @stopDate
		begin
			select @counter = @counter + 1 --make sure @dt will not be reset at the end of the script
			break
		end

		if @stopDate is not null and @dt >= @stopDate and @prevDt <= @stopDate --if @stopDate is null, show the end of billing cycle in the date range provided
		begin
			select @counter = @counter + 1 --make sure @dt will not be reset at the end of the script
			break
		end

		select @prevDt = @dt, 
			   @counter = @counter + 1

		if @stopDate is null and @dt > getdate()
			break

	end

	--return createDate if this is new subscription that were never charged yet
	if @counter = 0
		select @dt = @startDate
		
	return @dt
end
GO
if not exists(select top 1 1 from sys.tables where name='etherToken')
	CREATE TABLE etherToken(
		id int IDENTITY(1,1) PRIMARY KEY not null,
		code nvarchar(10) not null,
		contractAddress nvarchar(128) not null)
GO
if exists(select top 1 1 from sys.procedures where name='spGetCustomers')
	drop proc spGetCustomers
GO
CREATE PROC spGetCustomers
	@getAll as integer=1
AS
	declare @customerSubject table (customerID int primary key)

	insert @customerSubject
	select id from customer 
	where @getAll>0 or (DATALENGTH (entryWallet)>0 and DATALENGTH (privateKeyID)>0 and DATALENGTH (serviceWallet)>0)

	select *
	from customer c
	inner join @customerSubject s on c.id = s.customerID 

	select cc.*, et.contractAddress, et.decimals 
	from dbo.customerCoinCode cc
	inner join @customerSubject s on cc.customerID = s.customerID
	left outer join etherToken et on cc.coinCode = et.coinCode 
GO
if exists(select top 1 1 from sys.procedures where name='spInsertIncomingTransaction')
	drop proc spInsertIncomingTransaction
GO
create proc spInsertIncomingTransaction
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
	@notes nvarchar(max)=null
AS
	if @id<=0 and not exists(select top 1 1 from transactions where customerID = @customerID and txID =@txid)
	begin
		declare @profileID int 
		select @profileID=id from destinationProfile where incomingTransfer=1 and customerID= @customerID 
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
			notes)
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
			@notes

		select SCOPE_IDENTITY() id, @id oldID
	end
	else
	begin
		select id, id oldID from transactions where customerID = @customerID and txID =@txid
		update transactions
		set confirmStatus =@confirmStatus, 
			confirmDate = @confirmDate,
			createBy = @createBy,
			notes = @notes
		where customerID = @customerID and txID =@txid
	end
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
@fromAmount money = null,
@fromAmountFiat money = null,
@toAmount money = null,
@toAmountFiat money = null,
@txID nvarchar(300) = null,
@confirmStatus tinyint = null,
@confirmDate datetime = null,
@type int = null,
@createBy int,
@notes nvarchar(max) = null,
@externalPrivateInvoiceID int = null,
@externalPublicInvoiceID int = null,
@internalInvoiceID int = null,
@po nvarchar(100) = null,
@invoice nvarchar(100) = null,
@invoiceDate datetime = null,
@transactionSpeeed tinyint = null
as

if @id <= 0
begin
	if @destinationProfileID is null and @type in (1,2,3)
		select @destinationProfileID = id from destinationProfile where customerID = @customerID  and incomingTransfer =1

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
			,internalInvoiceID
			,po
			,invoice
			,invoiceDate
			,transactionSpeeed 
			,updateBy
			,updateDate)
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
			getdate(),
			@createBy,
			@notes,
			@externalPrivateInvoiceID,
			@externalPublicInvoiceID,
			@internalInvoiceID,
			@po,
			@invoice,
			@invoiceDate,
			@transactionSpeeed,
			@createBy,
			getdate() 

	select @id = SCOPE_IDENTITY()
end
else
	UPDATE [dbo].[transactions]
		SET 
		[scheduleID] = isnull(@scheduleID,[scheduleID])
      ,[fromAmountFiat] = isnull(@fromAmountFiat,[fromAmountFiat])
      ,[toAmountFiat] = isnull(@toAmountFiat,[toAmountFiat])
      ,[txID] = isnull(@txID,[txID])
      ,[confirmStatus] = isnull(@confirmStatus,[confirmStatus])
      ,[confirmDate] = isnull(@confirmDate,[confirmDate])
      ,[notes] = isnull(@notes,[notes])
	  ,externalPrivateInvoiceID = isnull(@externalPrivateInvoiceID,externalPrivateInvoiceID)
	  ,externalPublicInvoiceID = isnull(@externalPublicInvoiceID,externalPublicInvoiceID)
	  ,internalInvoiceID = isnull(@internalInvoiceID,internalInvoiceID)
	  ,po = isnull(@po,po)
	  ,invoice = isnull(@invoice,invoice)
	  ,invoiceDate = isnull(@invoiceDate,invoiceDate)
	  ,transactionSpeeed = isnull(@transactionSpeeed,transactionSpeeed)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	WHERE id = @id

select 'id' = @id