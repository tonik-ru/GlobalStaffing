if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='estimateCoinAmount')
	ALTER TABLE transactions ADD estimateCoinAmount decimal(38,18) null
GO
create or alter proc spGetTransactionForProcess
	@type int = null
as
	SET ARITHABORT On

	declare @ids table (id int,themeId int,fiatCode nvarchar(10), primary key (id))

	if @type is null
		insert into @ids 
		select t.id, c.themeID, c.fiatCode  
		FROM [dbo].[transactions] t WITH(NOLOCK) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9) 
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			and c.inactiveDate is null and c.deleteDate is null
			and (t.id in (81701,82227) or t.id>90000)
	else
		insert into @ids 
		select t.id, c.themeID, c.fiatCode 
		FROM [dbo].[transactions] t WITH(NOLOCK) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9) 
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			and c.inactiveDate is null and c.deleteDate is null
			and t.type = @type 



	SELECT 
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
	  ,'name' = ''
	  ,'description' = ''
	  ,'fromAccountName' = ''
	  ,'toAccountName' = ''
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = null
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
	  ,t.allowedFiatLoss
	  ,t.allowedRetries
	  ,t.maxAmountOverride
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = null 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,'publicInvoiceID' = iPublic.id
	  ,'publicInvoiceStatus' = case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'privateInvoiceID' = iPrivate.id
	  ,'privateInvoiceStatus' = iPrivate.status
	  ,'salesInvoiceID' = iSales.id
	  ,'salesInvoiceStatus' = case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'subTotal' = case when t.type in (1,8,9) then t.toAmountFiat else iPrivate.subTotal end
	  ,iPrivate.networkFee 
	  ,iPrivate.exchangeFee
	  ,iPrivate.groupNameExists
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,'withdrawBankName' = null
	  ,'publicQBcat' = null
	  ,'privateQBcat' = null
	  ,t.archiveDate 
	  ,'createByName' = u.fname
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  --,'additionalReserve' = reserves.amount 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,'activeTransactions' = 0
						/*	is needed for app.ClearGas which is temporary disabled
						case when @status not in (4,8) then 0
									else (select count(1) 
											from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
											where tt.id != t.id
											and tt.confirmStatus not in (2,3)
										)
							  end*/
	  ,'agreement' = aat.name
	  ,'detailID' = null
	  ,'detailError' = null
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = null 
	  ,'feeStatus' = null
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,ids.themeID
	  ,t.estimateCoinAmount
	FROM [dbo].[transactions] t WITH(NOLOCK)
		inner join @ids as ids on t.id = ids.id 
		inner join [destinationProfile] p on p.id = isnull(t.destinationProfileID, (select top 1 id from destinationProfile where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null order by id))--profile is missing for manual escrow replenishment, and should be counted as profileType=Wallet
		--inner join customerAddress aPr on aPr.id = p.addressID 
		--left join customerApp app on app.id = p.withdrawAppID 
		--left join customerAddress aPu on apu.id = p.publicAddressID 
		left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		left join (select i.id, 
					'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
					'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
					i.networkFee,
					i.exchangeFee,
					i.groupNameExists  
				   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
				   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists 
				  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		--left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
		left join users u on u.id = t.createBy 
		left join (select transactionID, min(agreementID) 'agreementID' from transactionAgreements group by transactionID)  ta on t.id = ta.transactionID 
		left join agreement ag on ag.id= ta.agreementID 
		left join agreementTrigger aat on aat.id = ag.triggerID 
	order by sortOrder desc

	select d.*, ids.fiatCode, ids.themeID 
	from transactionDetails d inner join @ids ids on ids.id = d.transactionID 
	order by d.id 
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
@walletAddress nvarchar(50) = null,
@coinCode nvarchar(30) = null,
@multiCoin bit = null,
@ids nvarchar(max) = null,
@recCount int = null,
@includeRefunds bit = null
as
	SET ARITHABORT ON

	declare @groups table (groupID int)
	if @walletAddress is not null and @customerID > 0
	begin
		if @multiCoin = 1
			insert into @groups select groupID from customerApp where customerid = @customerID and (bankID = @walletAddress or bbWallet = @walletAddress) and bankName = isnull(@coinCode,bankName)
		else
			insert into @groups select groupID from customerApp where customerid = @customerID and bankID = @walletAddress and bankName = isnull(@coinCode,bankName)
	end
	
	if @recCount is null
		select @recCount = 2000

	declare @apps table (id int primary key, groupID int, bankName nvarchar(50), name nvarchar(100), bankID nvarchar(100),lockedType int)
	if @customerID > 0
		insert @apps 
		select max(id), groupID, bankName, name,bankID,lockedType
		from customerApp
		where customerid = @customerID 
			and deleteDate is null
			and archiveDate is null
			and network != ''
		group by groupID, bankName,name,bankID,lockedType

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
					when t.type = 6 and t.toWallet = 'burn' then 'Burn'
					when t.type = 10 then 'Fee Escrow'
					when t.type != 9 then p.name 
					when w1.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups))  then 'To'
					when w2.id is not null then 'From'
					else 'unknown'
			    end
	  ,'description' = case when t.type = 2 then ''
							when t.type = 6 and t.toWallet = '' then ''
							when t.type = 10 then 'Replenishment'
							when t.type != 9 then left(p.description,20)
							when w2.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups)) then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
							when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
							else 'unknown'
					end
	  ,'fromAccountName' = ca1.name
	  ,'toAccountName' = case when t.type = 2 then ''
							when t.type = 10 then 'Replenishment'
							else isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
					end
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = app.exchangeID 
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
	  ,t.allowedFiatLoss
	  ,t.allowedRetries
	  ,t.maxAmountOverride
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = b.balance 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,'publicInvoiceID' = iPublic.id
	  ,'publicInvoiceStatus' = case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'privateInvoiceID' = iPrivate.id
	  ,'privateInvoiceStatus' = iPrivate.status
	  ,'salesInvoiceID' = iSales.id
	  ,'salesInvoiceStatus' = case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'subTotal' = case when t.type in (1,8,9) then t.toAmountFiat else iPrivate.subTotal end
	  ,iPrivate.networkFee 
	  ,iPrivate.exchangeFee
	  ,iPrivate.groupNameExists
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
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  --,'additionalReserve' = reserves.amount 
	  ,'reserveCount' = reserve.ct 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,'activeTransactions' = 0
						/*	is needed for app.ClearGas which is temporary disabled
						case when @status not in (4,8) then 0
									else (select count(1) 
											from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
											where tt.id != t.id
											and tt.confirmStatus not in (2,3)
										)
							  end*/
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
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,c.themeID
	  ,t.estimateCoinAmount
	FROM [dbo].[transactions] t WITH(NOLOCK)
		inner join dbo.customer c ON c.id = t.customerID
		inner join [destinationProfile] p on p.id = isnull(t.destinationProfileID, (select top 1 id from destinationProfile where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null order by id))--profile is missing for manual escrow replenishment, and should be counted as profileType=Wallet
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
			(t.type = 9 and ca2.id = b.accountID and w1.groupID not in (select groupID from @groups) )
			or 
			(t.type = 9 and ca1.id = b.accountID and w1.groupID in (select groupID from @groups) )
			)
		left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		left join (select i.id, 
					'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
					'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
					i.networkFee,
					i.exchangeFee,
					i.groupNameExists  
				   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
				   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists 
				  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		--left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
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
	where (@customerID = -1 or t.customerid = @customerID) 
		and (@type=-1 or t.[type] = @type)
		and (@type not in (8,10) or t.destinationProfileID >0 or @includeRefunds =1)
		and (@fromDt is null or t.createDate >= @fromDt or (@includeRefunds =1 and t.createDate is null))
		and (@toDt is null or t.createDate <= dateadd(day,1,@toDt))
		and (@profileID is null or t.destinationProfileID = @profileID)
		and (@status is null or (@status <> -1 and t.confirmStatus = @status) or (@status = -1 
																					and t.confirmStatus in(1,4,5,6,7,8,9) 
																					))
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
		and (@walletAddress is null or t.fromGroupID in (select groupID from @groups) or t.toGroupID in (select groupID from @groups))
		and (@ids is null or t.id in (select id from @idTable))
		and (@walletAddress is null or t.type != 1 or isnull(w2.lockedType,0) !=7 or isnull(t.fromWalletBB,'') != '' )
	order by sortOrder desc

	select d.*, c.fiatCode, c.themeID 
	from transactionDetails d inner join transactions t on t.id = d.transactionID 
		inner join customer c on c.id = t.customerID
	where (@customerID = -1 or t.customerid = @customerID)
		and (@status is null or (@status <> -1 and confirmStatus = @status or (@status = -1 
																					and t.confirmStatus in(1,4,5,6,7,8,9) 
																					) or @id is not null))
		and (@type =-1 or (@type =8 and t.type =8))
		and (@status is not null or t.id = @id)
		and @walletAddress is null
		and @fromDt is null
		and @toDt is null
		and @profileID is null
		and @scheduleID is null
		and @ids is null
		and @exchangeTicketID is null
	order by d.id 
GO
ALTER proc [dbo].[spSaveTransaction]
@id int,
@customerID int,
@scheduleID int = null,
@parentTransactionID int = null,
@destinationProfileID int = null,
@fromWallet nvarchar(100) = null,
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
@allowedSlippage decimal(3,1) = null,
@allowedFiatLoss money = NULL, 
@allowedRetries int = NULL, 
@maxAmountOverride bit = NULL,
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
@fromNetwork nvarchar(10) = null,
@network nvarchar(10) = null,
@exchangeProviderType int = null,
@exchangeProviderAppID int = null,
@reserveProfileID int = null,
@reserveAmount decimal(38,18) = null,
@lostTxID nvarchar(300) = null,
@dangerScore int = null,
@dangerScoreReason nvarchar(100) = null,
@sendTxDate datetime = null,
@fromWalletBB nvarchar(100) = null, 
@toWalletBB nvarchar(100) = null, 
@txIDBB nvarchar(300) = null, 
@confirmStatusBB int = null,

@approveRuleId int = null,
@approveById int = null,
@nftIncomeDistributionId int = null,
@nftIncomeDistributionIdForFee int = null,
@nftIncomeDistributionFeeTypeID int = null,
@logIndex int =null,
@estimateCoinAmount decimal(38,18) =null
as

--SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED

declare @runningBalanceDeposit money = null, @runningBalanceDepositCoin money = null, @depositWalletID int = null, @depositTypeID int = NULL, @depositAppId INT
declare @runningBalanceWithdraw money = null, @runningBalanceWithdrawCoin money = null, @withdrawWalletID int = null, @withdrawTypeID int = NULL, @withdrawAppId INT
DECLARE @availableBalanceDeposit DECIMAL(36,18), @availableBalanceWithdraw DECIMAL(36, 18), @availableBalanceFiatDeposit MONEY, @availableBalanceFiatWithdraw MONEY

declare @fromGroupID int = null, @toGroupID int = null
declare @mes nvarchar(500) 

if @confirmStatus not in(2,3) and (@fromAmountFiat<0 or ((@toAmount<=0 or @toAmountFiat<0) and isnull(@fromAmountFixed,0)=0)) 
begin
-- fromAmount can be negative in dust or percent transactions
	set @mes = 'Coin amounts must be non-negative';
	THROW 50000,@mes,1
end

--return existing pending-refund record if exists
if @id <= 0 and @type=8 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8)
begin
	select id,txID,fromAmount from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8
	return
end
--return existing pending-service fee replenishment record if exists
if @id <= 0 and @type=10 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10)))
begin
	select id,txID,fromAmount from transactions where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10))
	return
end
--return existing pending-reserve replenish record if exists
if @id <= 0 and exists(select 1 from transactions t
								inner join customer c on c.id = t.customerID 
								inner join theme th on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end)
begin
	select top 1 t.id,txID,fromAmount from transactions t
								inner join customer c on c.id = t.customerID 
								inner join theme th on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end
	return
end

if @id > 0 and (@fromWallet is null or @toWallet is null)
	select @fromWallet = isnull(@fromWallet,fromwallet),
		@toWallet = isnull(@towallet,toWallet),
		@fromCoinCode = isnull(@fromCoinCode,fromCoinCode),
		@toCoinCode = isnull(@toCoinCode,toCoinCode)  
	from transactions
	where id = @id
	
if @fromWallet not like 'accID:%'
	select @fromGroupID = groupID from customerApp where customerID = @customerID and bankID = @fromWallet and bankName = @fromCoinCode
else
	select @fromGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@fromWallet,'accID:','') as int)
if @toWallet not like 'accID:%'
	select @toGroupID = groupID from customerApp where customerID = @customerID and bankID = @toWallet and bankName = @toCoinCode
else
	select @toGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@toWallet,'accID:','') as int)

	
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
	select @toCoinCode = toCoinCode from transactions with (nolock) where id = @id
if @fromCoinCode is null and @id > 0
	select @fromCoinCode = fromCoinCode from transactions with (nolock) where id = @id

select top 1 @depositWalletID = id, @depositTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @toWallet and isnull(bankName,'USDC') = @toCoinCode and deleteDate is null) and deleteDate is null
select top 1 @withdrawWalletID = id, @withdrawTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @fromWallet and isnull(bankName,'USDC') = @fromCoinCode and deleteDate is null) and deleteDate is null

select @depositAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @toWallet and isnull(a.bankName,'USDC') = @toCoinCode AND a.bbWallet IS NOT NULL AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)
select @withdrawAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @fromWallet and isnull(a.bankName,'USDC') = @fromCoinCode AND a.bbWallet IS NOT NULL AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)

IF @depositWalletID = @withdrawWalletID
	set @withdrawWalletID = null --in case of refund depost and withdrawal wallets are the same, only one record needed 

if @id <= 0
begin
	if @destinationProfileID is null and @type in  (1,8)
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
	else if  @destinationProfileID is null and @type in (2,3)
	begin
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @destinationProfileID is null
			select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
		else if @fromAmountFiat > 500 and exists(select 1 from destinationProfile with (nolock) where id = @destinationProfileID and dateadd(day,1,createDate) > getdate())
		begin
			rollback transaction
			set @mes = 'UVE:Payee was recently added.  Payments may be processed in 24 hours after change took place';
			THROW 50000,@mes,1
		end
	end

	--if @fromAmount = -100 and exists(select 1 from transactions where fromGroupID = @fromGroupID and confirmStatus not in (2,3) )
	--begin
	--	rollback transaction
	--	set @mes = 'UVE:DUST is not allowed while another transaction from selected wallet in progress';
	--	THROW 50000,@mes,1
	--end

	if isnull(@toWallet,'') = '' and not exists(select 1 from destinationProfile where id = @destinationProfileID and withdrawAppID > 0)
	begin
		rollback transaction
		set @mes = 'UVE:WITHDRAW APP was not defined';
		THROW 50000,@mes,1
	end
	/*
	if @depositWalletID is not null
		select @runningBalanceDeposit = amountFiat, @runningBalanceDepositCoin = amountCoin from ftAvailableBalanace(@customerID,@toWallet,0,@toCoinCode)
	if @withdrawWalletID is not null
		select @runningBalanceWithdraw = amountFiat, @runningBalanceWithdrawCoin = amountCoin from ftAvailableBalanace(@customerID,@fromWallet,0,@fromCoinCode)
	*/

	--replace From Wallet in case refund came from tokenService or refund wallet
	if @type = 8 and isnull(@parentTransactionID,0) > 0
		select @fromWallet = left(toWallet,50) from transactions where id = @parentTransactionID 

	-- replace toAmount in case it is -100 in refund transaction
	if @type = 8 and @toAmount < 0 and isnull(@parentTransactionID,0) > 0
		select @toAmount = case when fromAmount>=0 then fromAmount else 1 end from transactions where id = @parentTransactionID 

	--add service and tax fees to the batch
	declare @batchID int = null
/*
	if @type = 2 or @type = 3
	begin
		select @batchID = id from transactionBatch with (nolock) where customerID = @customerID and cast(createDate as date) = cast(getdate() as date) and execDate is null and towallet = @toWallet
		
		if @batchID is null
		begin
			insert into transactionBatch (customerID,createDate,toWallet) select @customerID, getdate(),@toWallet 
			select @batchID = SCOPE_IDENTITY()
		end
	end
*/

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
			,allowedSlippage
			,allowedFiatLoss
			,allowedRetries
			,maxAmountOverride
			,exchangeTicketID
			,exchangeState
			,updateBy
			,updateDate
			,lastError
			,lastErrorDate 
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
			,fromNetwork
			,network
			,exchangeProviderType
			,exchangeProviderAppID
			,reserveProfileID
			,reserveAmount
			,lostTxID
			,sendTxDate
			,fromWalletBB
			,toWalletBB
			,txIDBB
			,confirmStatusBB
			,batchID
			,exchangeStateDate
			,logIndex
			,estimateCoinAmount)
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
			@allowedSlippage,
			@allowedFiatLoss,
			@allowedRetries, 
			@maxAmountOverride,
			@exchangeTicketID,
			@exchangeState, 
			@createBy,
			getdate(), 
			@lastError,
			case when isnull(@lastError,'') = '' then null else getdate() end,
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
			@fromNetwork,
			@network,
			@exchangeProviderType,
			@exchangeProviderAppID,
			@reserveProfileID,
			@reserveAmount,
			@lostTxID,
			@sendTxDate,
			@fromWalletBB, 
			@toWalletBB, 
			@txIDBB, 
			@confirmStatusBB,
			@batchID,
			GETDATE(),
			@logIndex,
			@estimateCoinAmount
	select @id = SCOPE_IDENTITY()

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,transactionID,profileID,details,dangerScore,dangerScoreReason)
	select getdate(), case when @type = 1 then 2 else 1 end, @createBy, @customerID,@id, @destinationProfileID,'',@dangerScore,@dangerScoreReason  

	if @approveRuleId is not null
		insert into transactionsApproval (customerID,transactionID,ruleID,approveBy1aID,approveBy1bID,approveBy1cID,approveBy2aID,approveBy2bID,approveBy2cID,approveBy3ID,approveBy4ID,approveBy5ID)
		select @customerID,@id,@approveRuleId, isnull(@approveById, approveBy1a),approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5  
		from customerApprovalRule 
		where id = @approveRuleId 
	else if @approveById is not null
		insert into transactionsApproval (customerID,transactionID,approveBy1aID)
		select @customerID,@id, @approveById

	if @nftIncomeDistributionId is not null
        UPDATE dbo.nftIncomeDistribution
        SET status = 20
           ,transactionId = @id
        WHERE id = @nftIncomeDistributionId	

	if @nftIncomeDistributionIdForFee is not null
		insert into nftIncomeDistributionFees (nftID,incomeID,distributionID,createDate,feeTypeID,feeTransactionID)
		select i.tokenId,i.id,d.id,GETDATE(),@nftIncomeDistributionFeeTypeID, @id 
		from nftIncomeDistribution d inner join nftIncome i on i.id = d.nftIncomeId 
		where d.id = @nftIncomeDistributionIdForFee

	--IF @depositAppId IS NOT NULL
	--	SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode) b
	--IF @withdrawAppId IS NOT NULL
	--	SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @toCoinCode) b

	--if @depositWalletID is not null
	--begin
	--	if @depositTypeID in (1,2)
	--		insert into customerAccountBalance (accountID,transactionID,balance)
	--		select @depositWalletID,@id, @availableBalanceFiatDeposit 
	--end
	--if @withdrawWalletID is not null
	--begin
	--	if @withdrawTypeID in (1,2)
	--		insert into customerAccountBalance (accountID,transactionID,balance)
	--		select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
	--END
    
	--IF @depositAppId IS NOT NULL
	--	EXEC spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

	--IF @withdrawAppId IS NOT NULL
	--	EXEC spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw
    
end
else
begin
	declare @extfromAmountFiat money, @extToAmountFiat money, @extfromAmountCoin money, @extToAmountCoin money, @extConfirmStatus int, @extFromWallet nvarchar(200)
	select  @extfromAmountFiat = isnull(fromAmountFiat,0), 
			@extfromAmountCoin = isnull(fromAmount,0),
			@extToAmountFiat = isnull(toAmountFiat,isnull(fromAmountFiat,0)),
			@extToAmountCoin = isnull(toAmount,isnull(toAmount,0)),
			@extConfirmStatus = confirmStatus,
			@type = isnull(type,@type),
			@parentTransactionID = isnull(parentTransactionID,@parentTransactionID)
	from [transactions] where id = @id

	if @extConfirmStatus = 2 and @confirmStatus != 2
	begin
		rollback transaction;
		THROW 50000,'UVE:Completed Transaction cannot be changed',1 
	end
	if @extConfirmStatus != 3 and @confirmStatus = 3 and @type = 6
	begin
		rollback transaction;
		THROW 50000,'UVE:Vendor Forced Transactions cannot be cancelled',1 
	end
	if @confirmStatus > 1 and @fromWallet != @extFromWallet
	begin
		rollback transaction;
		THROW 50000,'UVE:Source Wallet cannot be changed once transaction started processing',1 
	end

	--if @extConfirmStatus <>2 and @confirmStatus =2
	--begin
	--	if @depositWalletID is not null
	--	begin
	--		if @depositTypeID != 1
	--			insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
	--			select @depositWalletID, 
	--					getdate(), 
	--					amountFiat +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), 
	--					amountCoin + isnull(@toAmount,isnull(@fromAmount,isnull(@extToAmountCoin,0))),
	--					@toCoinCode, 0 			
	--			from ftAvailableBalanace(@customerID, @toWallet,@id, @toCoinCode) 
	--	end
	--	if @withdrawWalletID is not null
	--	begin
	--		if @withdrawTypeID != 1
	--			insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
	--			select @withdrawWalletID, 
	--					getdate(), 
	--					amountFiat + isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0)),
	--					amountCoin + isnull( @fromAmount,isnull(@extfromAmountCoin,0)), 
	--					@fromCoinCode,0 
	--			from ftAvailableBalanace(@customerID,@fromWallet,@id, @fromCoinCode)
	--	end
	--end

	if @confirmStatus=2 and @txID is not null --find possible incoming transactions that insterted before status updated
	begin
		declare @extraID int 
		select @extraID = id 
		from transactions
		where txID = @txID 
		and type = 1

		if @extraID is not null
		begin
			declare @dependID int 
			select @dependID = id from transactions where parentTransactionID = @extraID and type = 11 
			if @dependID is not null
			begin
				update transactions set parentTransactionID = @id where id = @dependID 
				update transactions set parentTransactionID = null where id = @extraID
			end

			declare @invoiceIDs table (id int)

			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where id = @extraID and externalPrivateInvoiceID is not null
			insert into @invoiceIDs 
			select internalInvoiceID from transactions where id = @extraID and internalInvoiceID is not null
			insert into @invoiceIDs 
			select externalSalesInvoiceID from transactions where id = @extraID and externalSalesInvoiceID is not null
			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID and externalPrivateInvoiceID is not null

			update transactionDetails set transactionID = @id where transactionid = @extraID

			delete from customerAccountBalance where transactionid in (select id from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID )
			delete from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID 

			delete from customerAccountBalance where transactionID = @extraID 
			delete from transactions where id = @extraID 

			delete from payoutInvoiceItem where invoiceID in (select id from @invoiceIDs)
			delete from payoutInvoice where id in (select id from @invoiceIDs)
		end
	end
	

	UPDATE [dbo].[transactions]
		SET 
		[scheduleID] = isnull(@scheduleID,[scheduleID])
	  ,[toWallet] = isnull(@toWallet,[toWallet])  -- will change in case of refund
      ,[fromAmountFiat] = isnull(@fromAmountFiat,[fromAmountFiat])
      ,[toAmountFiat] = isnull(@toAmountFiat,[toAmountFiat])
      ,[fromAmount] = case when fromAmount <0 and @confirmStatus =3 then 1 else isnull(@fromAmount,[fromAmount]) end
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
	  ,allowedSlippage = isnull(@allowedSlippage,allowedSlippage)
	  ,allowedFiatLoss = isnull(@allowedFiatLoss,allowedFiatLoss)
	  ,allowedRetries = isnull(@allowedRetries,allowedRetries)
	  ,maxAmountOverride = isnull(@maxAmountOverride,maxAmountOverride)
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
	  ,lastError = case when @lastError = '' then null 
						when @confirmStatus = 2 or @extConfirmStatus = 2 then @lastError 
						when @confirmStatus != 3 and @extConfirmStatus != 3 and @confirmStatus > @extConfirmStatus then @lastError 
						else isnull(@lastError,lastError) end
      ,lastErrorDate = case when isnull(@lastError,'') = '' then null else getdate() end
	  ,lostTxID = case when @txID is null then isnull(@lostTxID,lostTxID) else null end
	  ,sendTxDate = isnull(@sendTxDate,sendTxDate)
	  ,fromWalletBB = isnull(@fromWalletBB,fromWalletBB)
	  ,toWalletBB = isnull(@toWalletBB,toWalletBB)
	  ,txIDBB = isnull(@txIDBB,txIDBB)
	  ,confirmStatusBB = isnull(@confirmStatusBB,confirmStatusBB)
	  ,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
	  ,logIndex = isnull(@logIndex,logIndex)
	  ,estimateCoinAmount = case when @estimateCoinAmount = -1 then null else isnull(@estimateCoinAmount,estimateCoinAmount) end
	WHERE id = @id

	--IF @depositAppId IS NOT NULL
	--	SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode) b
	--IF @withdrawAppId IS NOT NULL
	--	SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @toCoinCode) b


	----record running balance
	--if (@extConfirmStatus != 2 and @confirmStatus = 2) or (@extConfirmStatus !=3 and @confirmStatus = 3)
	--begin
	--	if @depositWalletID is not null
	--	begin
	--		if @depositTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @depositWalletID and transactionid = @id)
	--			insert into customerAccountBalance (accountID,transactionID,balance)
	--			select @depositWalletID,@id, @availableBalanceFiatDeposit 
	--	end
	--	if @withdrawWalletID is not null
	--	begin
	--		if @withdrawTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @withdrawWalletID and transactionid = @id)
	--			insert into customerAccountBalance (accountID,transactionID,balance)
	--			select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
	--	end
	--end

	--IF @depositAppId IS NOT NULL AND @extConfirmStatus <> @confirmStatus
	--	EXEC spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

	--IF @withdrawAppId IS NOT NULL AND @extConfirmStatus <> @confirmStatus
	--	EXEC spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw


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

	--zero out child service fee transaction that might be lost
	if @extConfirmStatus != 3 and @confirmStatus = 3
	begin
		update transactions set fromAmount = 0,toAmount=0, fromAmountFiat=0,toAmountFiat=0,confirmStatus=3, confirmDate=getdate() 
		where type=10 and parentTransactionID = @id and confirmStatus < 2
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

	
	--create invoice for service fee replenishment (gas station)
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type=10
	begin
		declare @invoiceAddressID int
		select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @invoiceAddressID is null
			select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1

		insert into payoutInvoice (customerID,exchangeFee,networkFee,discount,shipping,tax,createDate,addressID ) 
		select @customerID,0,0,0,0,0,getdate(),@invoiceAddressID 

		select @externalPrivateInvoiceID = SCOPE_IDENTITY()

		insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
		select @externalPrivateInvoiceID,'service fee replenishment',1,'',(select fromAmountFiat from transactions where id = @id) 

		update transactions set externalPrivateInvoiceID = @externalPrivateInvoiceID where id = @id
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

	--trigger transferRules for outgoing and transfers (new income is triggered in spInsertIncomingTransaction
	if @extConfirmStatus != 2 and @confirmStatus = 2
	begin
		update customerTransferRule set 
			lastCheckDate=DATEADD(day,-1,getdate()) 
		where appGroupID = (select toGroupID from transactions where id = @id and type=9) 
		and deleteDate is null and typeID != 4

		update customerTransferRule set 
			lastCheckDate=DATEADD(day,-1,getdate()) 
		where appGroupID = (select fromGroupID from transactions where id = @id and type in (5,6)) 
		and deleteDate is null and typeID = 4
	end

	--record system spending when replenishing system gas wallet
	if @extConfirmStatus != 2 and @confirmStatus = 2 and exists(select 1 from transactions where id = @id and notes like 'gas replenish:%')
	begin
		declare @fees money
		select @fees = isnull(
							(select sum(abs(amount)) from transactionFees where transactionid= @id),
							(select sum(isnull(gasFiat,0)) from transactionDetails where transactionID = @id)
							)
		insert into gasReplenishSpending (dt,coinCode,network,parentTransactionID,amountFiat)
		select getdate(), 
			toCoinCode,
			isnull(network,'eth'),
			id,
			(fromamountfiat - toamountfiat + isnull(@fees,0)) / toAmount
		from transactions where id = @id
	end
end

commit transaction

select t.customerID 
	  ,t.[id]
      ,t.[scheduleID]
      ,t.[parentTransactionID]
      ,'destinationProfileID' = isnull(t.destinationProfileID, (select top 1 id from destinationProfile where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null order by id))
      ,t.[fromWallet]
      ,t.[toWallet]
      ,t.[fromCoinCode]
      ,t.[toCoinCode]
      ,t.[fromAmount]
      ,t.[fromAmountFiat]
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
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
  	  ,t.allowedFiatLoss
	  ,t.allowedRetries
	  ,t.maxAmountOverride
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,t.archiveDate 
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
	  ,'feeStatus' = isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,c.themeID
	  ,t.estimateCoinAmount
from transactions t
left join (select d.transactionID, 'id' = max(d.id)
			from transactionDetails d
			where transactionID > 0
			and isGas = 1
			group by d.transactionID) as detailIDs2 on t.id = detailIDs2.transactionID 
left join transactionDetails dGas on dGas.id = detailIDs2.id 
left join (select parentTransactionID, id = max(id)
			from transactions
			where parentTransactionID > 0
			and type = 10
			group by parentTransactionID) as tFeeIDs on tFeeIDs.parentTransactionID = t.id 
left join transactions tFee on tFee.id = tFeeIDs.id 
LEFT JOIN dbo.customer c ON c.id = t.customerID
where t.id = @id

select d.* 
from transactionDetails d inner join transactions t on t.id = d.transactionID 
where t.id = @id
order by d.id 
go
