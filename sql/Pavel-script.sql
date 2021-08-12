ALTER proc [dbo].[spGetSchedules]
@customerID int,
@fromDt datetime = null,
@toDt datetime = null,
@profileID int = null,
@notActive bit = null
as

	SELECT s.[id]
      ,s.[customerID]
      ,s.[createDate]
      ,s.[createBy]
      ,s.[destinationProfileID]
      ,s.[startDate]
	  ,s.[endDate] 
      ,s.[interval]
      ,s.[coinCode]
	  ,s.network 
      ,'amount' = dataInvoice.amount --s.[amountFiat]
	  ,lastTransaction
	  ,'nextTransaction' =  dbo.[NextTransaction] (s.[startDate],interval, lastTransaction)
	  ,'type' = p.profileType 
	  ,transactionSpeeed
	  ,'transactionID' = 0
	  ,data.privateInvoiceID
	  ,data.publicInvoiceID,
	  'status' = 1 
	FROM [dbo].[transactionSchedule] s 
		inner join destinationProfile p on p.id = s.destinationProfileID 
		inner join (select t.scheduleID, 'lastTransaction' = max(t.createDate) , 'privateInvoiceID' = min(externalPrivateInvoiceID), 'publicInvoiceID' = min(externalPublicInvoiceID)
						from  transactions t 
						where customerID = @customerID 
						and t.confirmStatus != 3
						group by t.scheduleID) as data on s.id = data.scheduleID 
		inner join (select i.id, 'amount' = sum(ii.amountFiat) - i.discount + i.tax + i.shipping 
					from payoutInvoice i inner join payoutInvoiceItem ii on i.id = ii.invoiceID 
					where customerID = @customerID 
					group by i.id, i.discount, i.tax, i.shipping) as dataInvoice on data.privateInvoiceID =   dataInvoice.id 
	where s.deleteDate is null and s.customerID = @customerID 
	and isnull(s.endDate,getdate()) >= cast(getdate() as date)
	and (@fromDt is null or s.createDate >= @fromDt)
	and (@toDt is null or s.createDate <= @toDt)
	and (@profileID is null or s.destinationProfileID = @profileID)  

	UNION  -- delayed one time

	SELECT 'id'= 0
      ,t.[customerID]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[destinationProfileID]
      ,'startDate' = t.[createDate]
	  ,'endDate' = null
      ,'interval' = 0
      ,'coinCode' = t.toCoinCode 
	  ,t.network 
      ,'amount' = t.fromAmountFiat 
	  ,null
	  ,'nextTransaction' =  null
	  ,'type' = p.profileType 
	  ,transactionSpeeed 
	  ,'transactionID' = t.id 
	  ,'privateInvoiceID' = externalPrivateInvoiceID
	  ,'publicInvoiceID' = externalPublicInvoiceID
	  ,'status' = 1  
	from transactions t
		inner join destinationProfile p on p.id = t.destinationProfileID
	where t.customerID = @customerID 
	and t.createDate > getdate()
	and t.scheduleID is null
	and t.confirmStatus not in (2,3)

	UNION  -- cancelled

	SELECT s.[id]
      ,s.[customerID]
      ,s.[createDate]
      ,s.[createBy]
      ,s.[destinationProfileID]
      ,s.[startDate]
	  ,s.[endDate] 
      ,s.[interval]
      ,s.[coinCode]
	  ,s.network 
      ,'amount' = dataInvoice.amount --s.[amountFiat]
	  ,lastTransaction
	  ,'nextTransaction' =  isnull(s.deleteDate,s.endDate)
	  ,'type' = p.profileType 
	  ,transactionSpeeed
	  ,'transactionID' = 0
	  ,data.privateInvoiceID
	  ,data.publicInvoiceID,
	  'status' = 2 
	FROM [dbo].[transactionSchedule] s 
		inner join destinationProfile p on p.id = s.destinationProfileID 
		inner join (select t.scheduleID, 'lastTransaction' = max(t.createDate) , 'privateInvoiceID' = min(externalPrivateInvoiceID), 'publicInvoiceID' = min(externalPublicInvoiceID)
						from  transactions t 
						where customerID = @customerID group by t.scheduleID) as data on s.id = data.scheduleID 
		inner join (select i.id, 'amount' = sum(ii.amountFiat) - i.discount + i.tax + i.shipping 
					from payoutInvoice i inner join payoutInvoiceItem ii on i.id = ii.invoiceID 
					where customerID = @customerID 
					group by i.id, i.discount, i.tax, i.shipping) as dataInvoice on data.privateInvoiceID =   dataInvoice.id 
	where @notActive = 1
	and s.customerID = @customerID 
	and (
			(s.deleteDate is not null and DATEADD(month,1,s.deleteDate) > GETDATE()) 
			or 
			(s.endDate is not null and DATEADD(month,1,s.endDate) > GETDATE())
		)
	and (@fromDt is null or s.createDate >= @fromDt)
	and (@toDt is null or s.createDate <= @toDt)
	and (@profileID is null or s.destinationProfileID = @profileID)  
GO
	ALTER PROC [dbo].[spGetCustomers]
	@getAll as integer=1,
	@masterOnly bit = null,
	@id int = null,
	@includeBalances bit = null
AS
SET NOCOUNT ON;

	declare @customerSubject table (customerID int, checkingAppID int, checkingAccID int, runBatch bit, primary key (customerID,checkingAppID) )
	declare @apps table (customerID int, groupID int, appID int)

	insert @customerSubject
	select c.id, app.id, w.id, runBatch   
	from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
	where (@getAll>0 or (DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0 and DATALENGTH (serviceWallet)>0))
	and (@masterOnly is null or c.id = (select masterCustomerID from config))
	and ((@id is null and c.id > 1) or c.id = @id)
	and c.activeStatus = 1
	and exists(select 1 from config where systemState = 1)

	if @id is null or not exists(select 1 from @customerSubject where runBatch = 1)
		insert into @apps
		select app.customerID, app.groupID, max(app.id) 
		from @customerSubject s inner join CustomerApp app on s.customerID = app.customerID 
		where app.deleteDate is null
		group by app.customerID, app.groupID 
	else
		insert into @apps
		select s.customerID, app.groupID, max(app.id) 
		from CustomerApp app inner join  (select distinct appGroupID from customerAccount where typeID = 1 and deleteDate is null) as a on a.appGroupID = app.groupID 
		cross apply @customerSubject s
		where app.deleteDate is null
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

	select cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress  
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
	from customerAccount w 
		inner join @customerSubject s on ((s.runBatch = 1 and w.typeID = 1) or w.customerID = s.customerID )
		inner join @apps apps on apps.groupID = w.appGroupID 
		inner join customerApp app on apps.appID = app.id 
		left join etherToken t on app.bankName = t.coinCode and app.network=t.network and bbWallet is not null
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
