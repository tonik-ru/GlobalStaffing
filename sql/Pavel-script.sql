if exists (select top 1 1 from sys.procedures where name='spGetSubTransactions')
	drop proc spGetSubTransactions
go
create proc spGetSubTransactions
	@id int
AS
	select * from reserveTransactions where parentTransactionID =@id
	select * from intermediateTransaction where parentTransactionID =@id
	select * from intermediateProfile where id in (select intermediateProfileID from intermediateTransaction where parentTransactionID =@id)
	select * from investTransaction where parentTransactionID =@id
	select * from bbCoinBook where parentTransactionID =@id
	select d.*, c.fiatCode from transactionDetails d inner join transactions t on d.transactionID = t.id inner join customer c on t.customerID = c.id where transactionID =@id
go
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
@recCount int = null,
@includeRefunds bit = null
as
	declare @groupID int 
	select @groupID = groupID from customerApp where customerid = @customerID and bankID = @walletAddress
	
	if @recCount is null
		select @recCount = 2000

	declare @apps table (id int primary key, groupID int, bankName nvarchar(50), name nvarchar(100), bankID nvarchar(100))
	insert @apps 
	select max(id), groupID, bankName, name,bankID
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
		'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
						  when t.confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
						  else t.createDate end
	  ,t.customerID 
	  ,t.[id]
      ,t.[scheduleID]
      ,t.[parentTransactionID]
      ,'destinationProfileID' = p.id 
      ,t.[fromWallet]
      ,t.[toWallet]
      ,t.[fromCoinCode]
      ,t.[toCoinCode]
      ,t.[fromAmount]
      ,t.[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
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
	  ,'name' = case when t.type = 2 then 'Service Fee'
					when t.type = 3 then 'Tax Fee'
					when t.type = 10 then 'Fee Escrow'
					when t.type != 9 then p.name 
					when w1.id is not null and (@walletAddress is null or t.toGroupID != @groupID)  then 'To'
					when w2.id is not null then 'From'
					else 'unknown'
			    end
	  ,'description' = case when t.type = 2 then ''
							when t.type = 10 then 'Replenishment'
							when t.type != 9 then left(p.description,20)
							when w2.id is not null and (@walletAddress is null or t.toGroupID != @groupID) then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
							when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
							else 'unknown'
					end
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = app.exchangeID 
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = b.balance 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,'publicInvoiceID' = iPublic.id
	  ,'publicInvoiceStatus' = case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'privateInvoiceID' = iPrivate.id
	  ,'privateInvoiceStatus' = iPrivate.status
	  ,'salesInvoiceID' = iSales.id
	  ,'salesInvoiceStatus' = case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'subTotal' = case when t.type in (8,9) then t.toAmountFiat else iPrivate.subTotal end
	  ,iPrivate.networkFee 
	  ,iPrivate.exchangeFee
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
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
	  ,t.network
	  ,'additionalReserve' = reserves.amount 
	  ,'reserveCount' = reserve.ct 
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
	  ,'detailID' = d.id
	  ,'detailError' = d.lastError
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
	  ,'feeStatus' = isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	FROM [dbo].[transactions] t WITH(NOLOCK)
		inner join [destinationProfile] p on p.id = isnull(t.destinationProfileID, (select id from destinationProfile where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null))--profile is missing for manual escrow replenishment, and should be counted as profileType=Wallet
		inner join customerAddress aPr on aPr.id = p.addressID 
		left join customerApp app on app.id = p.withdrawAppID 
		left join customerAddress aPu on apu.id = p.publicAddressID 
		left join @apps w1 on t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName  --and t.fromWallet = @walletAddress 
		left join @apps w2 on t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName)  --and t.toWallet = @walletAddress 
		left join customerAccount ca1 on w1.groupID = ca1.appGroupID and ca1.deleteDate is null
		left join customerAccount ca2 on w2.groupID = ca2.appGroupID and ca2.deleteDate is null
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
		left join (select coinCode, 'ct' = count(*), 'tID' = parentTransactionID from reserveTransactions where confirmStatus != 3 group by parentTransactionID, coinCode) as reserve on t.id = reserve.tID  and t.fromCoinCode = reserve.coinCode 
		left join users u on u.id = t.createBy 
		left join (select transactionID, min(agreementID) 'agreementID' from transactionAgreements group by transactionID)  ta on t.id = ta.transactionID 
		left join agreement ag on ag.id= ta.agreementID 
		left join agreementTrigger aat on aat.id = ag.triggerID 
		left join (select d.transactionID, 'id' = max(d.id)
					from transactionDetails d
					where transactionID > 0
					and (@fromDt is null or d.dt >= @fromDt)
					group by d.transactionID) as detailIDs on t.id = detailIDs.transactionID 
		left join (select d.transactionID, 'id' = max(d.id)
					from transactionDetails d
					where transactionID > 0
					and isGas = 1
					and (@fromDt is null or d.dt >= @fromDt)
					group by d.transactionID) as detailIDs2 on t.id = detailIDs2.transactionID 
		left join transactionDetails d on d.id = detailIDs.id 
		left join transactionDetails dGas on dGas.id = detailIDs2.id 
		left join (select parentTransactionID, id = max(id)
					from transactions
					where parentTransactionID > 0
					and type = 10
					and (@fromDt is null or createDate >= @fromDt)
					group by parentTransactionID) as tFeeIDs on tFeeIDs.parentTransactionID = t.id 
		left join transactions tFee on tFee.id = tFeeIDs.id 
	where t.customerID = @customerID 
		and (@type=-1 or t.[type] = @type)
		and (@type not in (8,10) or t.destinationProfileID >0 or @includeRefunds =1)
		and (@fromDt is null or t.createDate >= @fromDt or (@includeRefunds =1 and t.createDate is null))
		and (@toDt is null or t.createDate <= @toDt)
		and (@profileID is null or t.destinationProfileID = @profileID)
		and (@status is null or t.confirmStatus = @status or (@status = -1 and t.confirmStatus not in(2,3)))
		and (@scheduleID is null or t.scheduleID = @scheduleID) 
		and (@parentTransactionID is null or t.parentTransactionID = @parentTransactionID)
		and (@exchangeTicketID is null or t.exchangeTicketID = @exchangeTicketID)
		and (@toWallet is null or t.toWallet like @toWallet + '%')
		and (@archived is null or (@archived = 0 and t.archiveDate is null) or (@archived = 1 and t.archiveDate is not null))
		and (@invoice is null 
				or (@invoice=1 and t.[externalPublicInvoiceID] is not null and t.[externalPrivateInvoiceID] is not null and t.[internalInvoiceID] is not null)
				or (@invoice=2 and t.[internalInvoiceID] is not null)
				or (@invoice=3 and t.[externalPublicInvoiceID] is not null )
				or (@invoice=4 and t.[externalPrivateInvoiceID] is not null )
				or (@invoice=5 and t.[internalInvoiceID] is null)
				or (@invoice=6 and t.[externalPublicInvoiceID] is null )
				or (@invoice=7 and t.[externalPrivateInvoiceID] is null )
			)
		and (@id is null or t.id = @id)
		and (@walletAddress is null or t.fromGroupID = @groupID or t.toGroupID = @groupID)
		and (@ids is null or t.id in (select id from @idTable))
	order by sortOrder desc

	select d.*, c.fiatCode 
	from transactionDetails d inner join transactions t on t.id = d.transactionID 
		inner join customer c on c.id = t.customerID
	where t.customerID = @customerID 
		and (confirmStatus = @status or (@status = -1 and confirmStatus not in(2,3)))
		and (@type =-1 or (@type =8 and t.type =8))
		and @status is not null
		and @walletAddress is null
		and @fromDt is null
		and @toDt is null
		and @profileID is null
		and @scheduleID is null
		and @ids is null
		and @exchangeTicketID is null
	order by d.id 
go
if not exists (select top 1 1 from sys.columns where object_id=object_id('transactions') and name='reasonID')
	ALTER TABLE transactions ADD reasonID int null
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('intermediateTransaction') and name='reasonID')
	ALTER TABLE intermediateTransaction ADD reasonID int null
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('reserveTransactions') and name='reasonID')
	ALTER TABLE reserveTransactions ADD reasonID int null
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('investTransaction') and name='reasonID')
	ALTER TABLE investTransaction ADD reasonID int null
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('transactionFees') and name='coinAmount')
	ALTER TABLE transactionFees ADD coinAmount decimal(38,18) null
GO
if exists(select top 1 1 from sys.procedures where name='spGetBBCoinBookV2')
	drop proc spGetBBCoinBookV2
GO
create proc spGetBBCoinBookV2
	@customerID int,
	@parentTransactionID int,
	@txID nvarchar(300)
AS
	select * from bbCoinBook 
	where customerID =@customerID and parentTransactionID = @parentTransactionID and txID = @txID 
GO


if exists(select top 1 1 from sys.procedures where name='spGetBBCoinBook')
	drop proc spGetBBCoinBook
GO

CREATE PROC spGetBBCoinBook
	@id bigint=null,
	@parentTransactionID int=null,
	@txID nvarchar(300)=null,
	@opCode tinyint=null
AS
	select * from bbCoinBook 
	where (@id is not null and id=@id) or
		((@parentTransactionID is null or @parentTransactionID = parentTransactionID )
		and (@opCode is null or @opCode = opCode)
		and (@txID is null or @txID =txID))

GO

