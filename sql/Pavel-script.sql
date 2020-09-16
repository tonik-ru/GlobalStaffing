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
@walletAddress nvarchar(50) = null,
@ids nvarchar(max) = null,
@recCount int = null
as
	declare @groupID int 
	select @groupID = groupID from customerApp where customerid = @customerID and bankID = @walletAddress
	
	if @recCount is null
		select @recCount = 2000

	declare @apps table (id int primary key, groupID int, bankName nvarchar(50), name nvarchar(100), bankID nvarchar(100))
	insert @apps 
	select max(id), groupID, isnull(bankName,'USDC'), name,bankID
	from customerApp
	where customerid = @customerID 
		and deleteDate is null
		and archiveDate is null
	group by groupID, bankName,name,bankID

	declare @idTable table (id int)
	if @ids is not null
		insert @idTable 
		select convert(int, value) from string_split(@ids,',')


	SELECT top (@recCount) 
		'sortOrder' = case when confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
						  when confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
						  else t.createDate end
	  ,t.customerID 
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
	  ,'name' = case when t.type = 2 then 'Service Fee'
					when t.type = 3 then 'Tax Fee'
					when t.type = 10 then 'Fee Escrow'
					when t.type != 9 then p.name 
					when w1.id is not null and (@walletAddress is null or t.toGroupID != @groupID)  then 'To'
					when w2.id is not null then 'From'
					else 'unknown'
			    end
	  ,'description' = case when t.type = 2 then ''
							when t.type = 10 then 'Replinishment'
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
	  ,t.agreementID
	  ,'runningBalance' = b.balance 
	  ,timeToComplete
	  ,replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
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
	  ,t.sendTxDate
	  ,'activeTransactions' = case when @status not in (4,8) then 0
									else (select count(1) 
											from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
											where tt.id != t.id
											and tt.confirmStatus not in (2,3)
										)
							  end
	  ,'agreement' = aat.name 
	FROM [dbo].[transactions] t
		inner join [destinationProfile] p on p.id = t.destinationProfileID 
		inner join customerAddress aPr on aPr.id = p.addressID 
		left join customerApp app on app.id = p.withdrawAppID 
		left join customerAddress aPu on apu.id = p.publicAddressID 
		left join @apps w1 on t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName  --and t.fromWallet = @walletAddress 
		left join @apps w2 on t.toGroupID = w2.groupID and t.toCoinCode = w2.bankName  --and t.toWallet = @walletAddress 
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
		left join transactionAgreements ta on t.id = ta.transactionID 
		left join agreement ag on ag.id= ta.agreementID 
		left join agreementTrigger aat on aat.id = ag.triggerID 
	where t.customerID = @customerID 
		and (@type=-1 or t.[type] = @type)
		and (@type<>8 or destinationProfileID >0)
		and (@fromDt is null or t.createDate >= @fromDt)
		and (@toDt is null or t.createDate <= @toDt)
		and (@profileID is null or destinationProfileID = @profileID)
		and (@status is null or confirmStatus = @status or (@status = -1 and confirmStatus not in(2,3)))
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
		and (@ids is null or t.id in (select id from @idTable))
	order by sortOrder desc

	select d.*
	from transactionDetails d inner join transactions t on t.id = d.transactionID 
	where t.customerID = @customerID 
		and t.confirmStatus = @status
		and (@type =-1 or (@type =8 and t.type =8))
		and @status > 0
		and @walletAddress is null
		and @fromDt is null
		and @toDt is null
		and @profileID is null
		and @scheduleID is null
		and @ids is null
		and @exchangeTicketID is null
	order by d.id 
GO
if exists(select top 1 1 from sys.procedures where name='spSaveFakeRefund' )
	drop proc spSaveFakeRefund
GO
create proc spSaveFakeRefund
	@parentTransactionID int
AS
	if not exists(select * from transactions where parentTransactionID =@parentTransactionID and type=8 and txID ='N/A' and confirmStatus =2)
	begin
		insert transactions(
			customerID,
			createBy,
			confirmStatus,
			confirmDate,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			fromAmount,
			toAmount,
			txID,
			type,
			parentTransactionID, 
			fromAmountFiat,
			toAmountFiat)
		select customerID,
			null,
			2,
			getdate(),
			toWallet,
			fromWallet,
			fromCoinCode,
			fromCoinCode,
			fromAmount,
			fromAmount,
			'N/A',
			8,
			@parentTransactionID, 
			case when s.profileType=5 then fromAmount else fromAmountFiat end,
			case when s.profileType=5 then fromAmount else fromAmountFiat end 
		from ( select t.*, p.profileType
				from transactions t 
				inner join destinationProfile p on p.id = t.destinationProfileID
				where t.id = @parentTransactionID) s
	end
GO
ALTER proc [dbo].[spFindOutgoingTransaction]
	@customerID int,
    @txID nvarchar(300) = null,
    @from nvarchar(50) = null,
    @to nvarchar(50) = null,
    @coinCode nvarchar(20) = null,
    @amount decimal (38,18) = null,
    @fromDt datetime = null
AS
	if not exists(select top 1 1 from transactions t inner join destinationProfile p on t.destinationProfileID = p.id where 
		(@txID is not null and txID = @txID) or 
			(t.customerID= @customerID and 
			txID is null and 
			t.createDate >= @fromDt and 
			fromWallet = @from and
			(@amount is null or fromAmount = @amount) and
			(@coinCode is null or fromCoinCode = @coinCode) and 
			confirmStatus in (1,4,5,6)) or
				(t.customerID= @customerID and -- approve tx for bitpay
				p.profileType = 4 and 
				t.createDate >= @fromDt and 
				fromWallet = @from and
				confirmStatus in (6,7,8)))
	  and (@txID is null or not exists(select top 1 1 from intermediateTransaction where txID = @txID))
	  and (@txID is null or not exists(select top 1 1 from transactionDetails where txID = @txID))
	begin
		select 1 as alert
	end
	else
		select 0 as alert
GO