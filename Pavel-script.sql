ALTER proc [dbo].[spSaveAgreement]
	@id int = null,
	@documentID nvarchar(50) = null,
	@status tinyint = null,
	@filename nvarchar(max) = null,
	@exchangeTask int = null,
	@email nvarchar(300) = null,
	@number int = null,
	@entryWalletTxID nvarchar(300) = null,
	@lastError nvarchar(max)=null
as

if @email is not null and @number is not null
	select top 1 @id = id 
	from agreement 
	where customerID = (select id from customer where signerEmail = @email) 
		and counterID = @number 
	order by id desc 

if @id is null and @documentID is null
	RAISERROR ('Invalid Argument', 16, 1)
else if @id is null
	select @id = id from agreement 
	where documentID = @documentID

update agreement set
	documentID = isnull(@documentID,documentID)
	,status = isnull(@status,status)
	,filename = isnull(@filename,filename)
	,exchangeTask = isnull(@exchangeTask,exchangeTask)
	,entryWalletTxID = isnull(@entryWalletTxID,entryWalletTxID)
	,lastError = @lastError
where id = @id

select id, documentID, source from agreement 
where id = @id
go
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
@createBy int,
@notes nvarchar(max) = null,
@externalPrivateInvoiceID int = null,
@externalPublicInvoiceID int = null,
@internalInvoiceID int = null,
@po nvarchar(100) = null,
@invoice nvarchar(100) = null,
@invoiceDate datetime = null,
@transactionSpeeed tinyint = null,
@exchangeTicketID int = null,
@lastError nvarchar(max) = null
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
			,internalInvoiceID
			,po
			,invoice
			,invoiceDate
			,transactionSpeeed 
			,exchangeTicketID
			,updateBy
			,updateDate
			,lastError)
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
			@exchangeTicketID,
			@createBy,
			getdate(), 
			@lastError 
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
	  ,internalInvoiceID = isnull(@internalInvoiceID,internalInvoiceID)
	  ,po = isnull(@po,po)
	  ,invoice = isnull(@invoice,invoice)
	  ,invoiceDate = isnull(@invoiceDate,invoiceDate)
	  ,transactionSpeeed = isnull(@transactionSpeeed,transactionSpeeed)
	  ,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	  ,lastError = @lastError 
	WHERE id = @id

select 'id' = @id