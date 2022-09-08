ALTER   PROC [dbo].[spGetCustomers]
	@getAll as integer=1,
	@masterOnly bit = null,
	@id int = null,
	@includeBalances bit = null,
	@ids nvarchar(max) = null
AS
SET NOCOUNT ON;

	declare @customerSubject table (customerID int, checkingAppID int, checkingAccID int, runBatch bit, primary key (customerID,checkingAppID) )
	declare @apps table (customerID int, groupID int, appID int)

	--CREATE TABLE #customerSubject (customerID int, checkingAppID int, checkingAccID int, runBatch bit, primary key (customerID,checkingAppID) )
	--CREATE TABLE #apps (customerID int, groupID int, appID int)
	
	declare @idTable table (id int)
	if @ids is not null
		insert @idTable 
		select convert(int, value) from string_split(@ids,',',0)

	insert @customerSubject
	select c.id, app.id, w.id, runBatch   
	from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
	where (@getAll>0 or (((DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0) or app.providerId = 1) and DATALENGTH (serviceWallet)>0))
	and (@masterOnly is null or c.id = (select masterCustomerID from config))
	and ((@id is null and c.id > 1) or c.id = @id)
	and (@masterOnly is not null or @ids is null or c.id in (select id from @idTable))
	--and c.activeStatus = 1
	and exists(select 1 from config where systemState = 1)

	if @id is null or not exists(select 1 from @customerSubject where runBatch = 1)
		insert into @apps
		select app.customerID, app.groupID, max(app.id) 
		from @customerSubject s inner join CustomerApp app on s.customerID = app.customerID 
		where app.deleteDate is null
		and (exchangeId is not null or (exchangeId is null and bankName !=''))
		group by app.customerID, app.groupID 
	else
		insert into @apps
		select s.customerID, app.groupID, max(app.id) 
		from CustomerApp app inner join  (select distinct appGroupID from customerAccount where typeID = 1 and deleteDate is null) as a on a.appGroupID = app.groupID 
		cross apply @customerSubject s
		where app.deleteDate is null
		and (exchangeId is not null or (exchangeId is null and bankName !=''))
		group by s.customerID, app.groupID 



	select c.*,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	'serviceKeyID' = (select secretKeyID from customerApp where bankID = c.serviceWallet),
	'entryWallet' = app.bankID, 
	'privateKeyID' = app.secretKeyID,
	'signerKeyID' = app.signerKeyID,
	'exchangeApiKey' = binanceApps.apiKey,
	'exchangeSecretKeyID' = binanceApps.secretKeyID,
	'exchangeProxy' = binanceApps.proxy,
	'exchangeApiKeyA' = binanceAppsA.apiKey,
	'exchangeSecretKeyIDA' = binanceAppsA.secretKeyID,
	'exchangeProxyA' = binanceAppsA.proxy,
	'secretKeyID' = coinbaseApps.secretKeyID,
	'apiKey' = coinbaseApps.apiKey,
	'proxy' = coinbaseApps.proxy,
	'kycApprove' = '1/1/2000',
	'kycID' = 0,
	'kycMasterUserBlock' = 0,
	'masterUserBlock' = 0,
	'masterCustomerID' = config.masterCustomerID,
	'newProfiles' = 0,
	'avgPayment' = 0,
	'giftCards' = 0, 
	'themeID' = th.id,
	'themeURL' = th.url   
	from customer c
	inner join @customerSubject s on c.id = s.customerID 
	inner join customerApp app on s.checkingAppID = app.id   
	inner join theme th on th.id = c.themeID 
	left join (select customerID,apiKey,secretKeyID,zi.proxy
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 1 and locked = 1 and lockedType = 1 and deleteDate is null group by customerID)) as binanceApps on c.id = binanceApps.customerID 
	left join (select customerID,apiKey,secretKeyID,zi.proxy 
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 1 and locked = 1 and lockedType = 2 and deleteDate is null group by customerID)) as binanceAppsA on c.id = binanceAppsA.customerID 
	left join (select customerID,apiKey,secretKeyID,zi.proxy 
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 2 and deleteDate is null group by customerID)) as coinbaseApps on c.id = coinbaseApps.customerID 
	left join config on c.id = config.masterCustomerID 

	select cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID  
	from dbo.customerCoinCode cc
	inner join @customerSubject s on cc.customerID = s.customerID
	inner join etherToken et on cc.coinCode = et.coinCode and cc.network = et.network  

	select 
		w.[id]
		,'customerID' = case when s.runBatch = 1 then s.customerID else w.[customerID] end
		,w.[typeID]
		,w.[name]
		,w.[investAPR]
		,w.[autoInvest]
		,w.[autoInvestStartDate]
		,app.[lastBlock]
		,w.[deleteDate]
		,w.[updateBy]
		,w.[updateDate]
		,w.[favorite]
		,w.appGroupID
		,'appID' = app.id
		,'plaidID' = app.[plaidID]
		,app.cardExternalID 
		,w.[checkBalance]
		,w.[balanceLastCheckDt]
		,w.[balanceLastError]
		,'address' = app.bankID
		,'privateKeyID' = app.secretKeyID
		,'signerKeyID' = app.signerKeyID  
		,'coinCode' = isnull(app.bankName,'USDC')
		,app.apiKey 
		,app.exchangeID 
		,w.displayOrder
		,app.autoReplinish
		,app.autoReplinishMinTrigger
		,app.autoReplinishAmount
		,app.recreateInterval 
		,app.multisig 
		,app.useIntermediate
		,app.clearGas
		,app.tag
		,app.bbWallet
		,app.bbSecretKeyID
		,app.secretKeyExposedDate
		,app.investTypeID
		,isnull(app.network, 'ETH') network
		,t.bbCoinCode
		,app.lockedType 
		,app.iscredit
		,app.providerId
		,app.providerData
	from customerAccount w 
		inner join @customerSubject s on ((s.runBatch = 1 and w.typeID = 1) or w.customerID = s.customerID )
		inner join @apps apps on apps.groupID = w.appGroupID 
		inner join vCustomerApp app on apps.appID = app.id 
		left join etherToken t on app.bankName = t.coinCode and app.network=t.network and isnull(bbWallet,'') != ''
	where w.deleteDate is null
	and app.deleteDate is null


	select bb.accountID, bb.amountCoin 
	from customerAccountBankBalance bb with (nolock) inner join
		(select max(b.id) balanceid
		from customerAccountBankBalance b with (nolock)
			inner join customerAccount w on w.id = b.accountID  
			inner join @customerSubject s on w.customerID = s.customerID 
			inner join customerApp app on app.groupID = w.appGroupID 
		where @includeBalances = 1
			and w.deleteDate is null
			and app.deleteDate is null
			and amountCoin > 0
		group by w.id) as ids on bb.id = ids.balanceid

	select * from walletBlocks w
	inner join @customerSubject s on w.customerID = s.customerID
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
@multiCoin bit = null,
@ids nvarchar(max) = null,
@recCount int = null,
@includeRefunds bit = null
as
	declare @groups table (groupID int)
	if @walletAddress is not null and @customerID > 0
	begin
		if @multiCoin = 1
			insert into @groups select groupID from customerApp where customerid = @customerID and (bankID = @walletAddress or bbWallet = @walletAddress)
		else
			insert into @groups select groupID from customerApp where customerid = @customerID and bankID = @walletAddress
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
	where (@customerID = -1 or t.customerid = @customerID) 
		and (@type=-1 or t.[type] = @type)
		and (@type not in (8,10) or t.destinationProfileID >0 or @includeRefunds =1)
		and (@fromDt is null or t.createDate >= @fromDt or (@includeRefunds =1 and t.createDate is null))
		and (@toDt is null or t.createDate <= dateadd(day,1,@toDt))
		and (@profileID is null or t.destinationProfileID = @profileID)
		and (@status is null or (@status <> -1 and t.confirmStatus = @status) or (@status = -1 and t.confirmStatus in(1,4,5,6,7,8,9)))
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

	select d.*, c.fiatCode 
	from transactionDetails d inner join transactions t on t.id = d.transactionID 
		inner join customer c on c.id = t.customerID
	where (@customerID = -1 or t.customerid = @customerID)
		and (@status is null or (@status <> -1 and confirmStatus = @status or (@status = -1 and confirmStatus in(1,4,5,6,7,8,9)) or @id is not null))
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
