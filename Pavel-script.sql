if exists(select top 1 1 from sys.procedures where name='spGetPendingDepositTransactions')
	drop proc spGetPendingDepositTransactions
GO
create proc spGetPendingDepositTransactions
	@customerID int
as
	select * from depositTransactions dt
	inner join depositSchedule ds on dt.scheduleID = ds.id
	where ds.customerID = @customerID and isnull(dt.confirmStatus,0) >0 and dt.confirmStatus <> 2 and dt.confirmStatus <> 3
GO

if exists(select top 1 1 from sys.procedures where name='spSaveDepositTransaction')
	drop proc spSaveDepositTransaction
GO
create proc spSaveDepositTransaction
	@id int,
	@scheduleID int=null,
    @createDate datetime=null,
    @startingBalance money=null,
    @transferAmount money=null,
    @confirmDate datetime=null,
    @confirmStatus tinyint=null,
    @exchangeTicketID int=null,
    @exchangeState tinyint=null,
    @fromTransactionID nvarchar(300)=null,
    @toTransactionID nvarchar(300)=null
as
	if @id<=0
	begin
		insert depositTransactions (
			scheduleID,
			createDate,
			startingBalance,
			transferAmount,
			confirmDate,
			confirmStatus,
			exchangeTicketID,
			exchangeState,
			fromTransactionID,
			toTransactionID)
		select
			@scheduleID,
			@createDate,
			@startingBalance,
			@transferAmount,
			@confirmDate,
			@confirmStatus,
			@exchangeTicketID,
			@exchangeState,
			@fromTransactionID,
			@toTransactionID
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update depositTransactions 
		set scheduleID = ISNULL(@scheduleID,scheduleID),
			createDate = ISNULL(@createDate,createDate),
			startingBalance = ISNULL(@startingBalance,startingBalance),
			transferAmount = ISNULL(@transferAmount,transferAmount),
			confirmDate = ISNULL(@confirmDate,confirmDate),
			confirmStatus = ISNULL(@confirmStatus,confirmStatus),
			exchangeTicketID = ISNULL(@exchangeTicketID,exchangeTicketID),
			exchangeState = ISNULL(@exchangeState,exchangeState),
			fromTransactionID = ISNULL(@fromTransactionID,fromTransactionID),
			toTransactionID = ISNULL(@toTransactionID,toTransactionID)
		where id = @id
		select id from depositTransactions where id=@id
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
@refundTxID nvarchar(300) = null,
@outTxID nvarchar(300) = null,
@exchangeData nvarchar(max) = null
as

declare @runningBalance money = null

begin transaction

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

	if @type in  (1,8)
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
			,refundTxID
			,outTxID
			,exchangeData)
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
			@refundTxID,
			@outTxID,
			@exchangeData
	select @id = SCOPE_IDENTITY()
end
else
	declare @extfromAmountFiat money, @extRunningBalance money, @extType int
	select @extfromAmountFiat = isnull(fromAmountFiat,0), @extRunningBalance = isnull(runningBalance,0), @extType = type from [transactions] where id = @id

	if @fromAmountFiat > 0 and @extfromAmountFiat != @fromAmountFiat 
		if @extType = 8
			select @runningBalance = @extRunningBalance + isnull(@extfromAmountFiat,0) + @fromAmountFiat
		else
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
	  ,outTxID = isnull(@outTxID,outTxID) 
	  ,exchangeData = isnull(@exchangeData,exchangeData)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	  ,lastError = @lastError 
	WHERE id = @id

commit transaction

select 'id' = @id