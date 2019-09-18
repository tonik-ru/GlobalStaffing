if not exists(select top 1 1 from sys.columns where name= 'refundTxID' and object_id = object_id ('transactions'))
	ALTER TABLE transactions ADD refundTxID nvarchar(300) null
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
@exchangeState tinyint = null,
@lastError nvarchar(max) = null,
@agreementID int = null,
@timeToComplete bigint = null,
@replenishAmountFiat money = null,
@withdrawAmount money = null,
@withdrawCurrency nvarchar(5) = null,
@withdrawInvoiceID nvarchar(50) = null,
@exchangePauseReason int = null,
@refundTxID nvarchar(300) = null
as

declare @runningBalance money = null

begin transaction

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

	if @type = 1
		select @runningBalance = dbo.fAvailableBalanace(@customerID) + isnull(@fromAmountFiat,0)
	else
		select @runningBalance = dbo.fAvailableBalanace(@customerID) - isnull(@fromAmountFiat,0)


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
			,runningBalance
			,timeToComplete
			,replenishAmountFiat
			,withdrawAmount
			,withdrawCurrency
			,withdrawInvoiceID
			,exchangePauseReason
			,refundTxID)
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
			@runningBalance,
			@timeToComplete,
			@replenishAmountFiat,
			@withdrawAmount,
			@withdrawCurrency,
			@withdrawInvoiceID,
			@exchangePauseReason,
			@refundTxID 
	select @id = SCOPE_IDENTITY()
end
else
	declare @extfromAmountFiat money, @extRunningBalance money
	select @extfromAmountFiat = isnull(fromAmountFiat,0), @extRunningBalance = isnull(runningBalance,0) from [transactions] where id = @id

	if @fromAmountFiat > 0 and @extfromAmountFiat != @fromAmountFiat 
		select @runningBalance = @extRunningBalance + isnull(@extfromAmountFiat,0) - @fromAmountFiat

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
	  ,exchangeState = isnull(@exchangeState,exchangeState)
	  ,agreementID = isnull(@agreementID,agreementID)
	  ,runningBalance = isnull(@runningBalance,runningBalance) 
	  ,replenishAmountFiat = isnull(@replenishAmountFiat,replenishAmountFiat)
	  ,withdrawAmount = isnull(@withdrawAmount,withdrawAmount)
	  ,withdrawCurrency = isnull(@withdrawCurrency,withdrawCurrency)
	  ,withdrawInvoiceID = isnull(@withdrawInvoiceID,withdrawInvoiceID)
	  ,exchangePauseReason = isnull(@exchangePauseReason,exchangePauseReason)
	  ,refundTxID = isnull(@refundTxID,refundTxID)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	  ,lastError = @lastError 
	WHERE id = @id

commit transaction

select 'id' = @id
