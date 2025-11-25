if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='intermediateWallet')
	ALTER TABLE customerApp ADD intermediateWallet nvarchar(100) null, intermediatePKID nvarchar(500) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name = 'incomingGasWallet')
	ALTER TABLE customer ADD incomingGasWallet nvarchar(100) null, incomingGasWalletPKID nvarchar(500) null
GO

ALTER PROC [dbo].[spGetCustomers]
	@getAll as integer=1,
	@masterOnly bit = null,
	@id int = null,
	@includeBalances bit = null,
	@ids nvarchar(max) = null,
	@pendingTransactionsOnly bit = null
AS
SET NOCOUNT ON;

	declare @customerSubject table (customerID int, checkingAppID int, checkingAccID int, runBatch bit, primary key (customerID,checkingAppID) )
	declare @apps table (customerID int, groupID int, appID int)

	--CREATE TABLE #customerSubject (customerID int, checkingAppID int, checkingAccID int, runBatch bit, primary key (customerID,checkingAppID) )
	--CREATE TABLE #apps (customerID int, groupID int, appID int)
	
	declare @idTable table (id int)
	if @ids is not null
		insert @idTable 
		select convert(int, value) from string_split(@ids,',')


	insert @customerSubject
	select c.id, app.id, w.id, runBatch   
	from customer c inner join customerAccount w WITH(NOLOCK) on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
		left join (select distinct masterCustomerID from theme) th on c.id = th.masterCustomerID 
	where (@getAll>0 or (((DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0) or app.providerId = 1) ))
	and (@masterOnly is null or th.masterCustomerID is not null)
	and ((@id is null and c.id > 1) or c.id = @id)
	and (@masterOnly is not null or @ids is null or c.id in (select id from @idTable))
	and c.deleteDate is null
	and inactiveDate is null
	and (@pendingTransactionsOnly is null or c.id in (	select distinct customerID 
														from transactions t inner join customer c on c.id = t.customerID 
														where t.confirmStatus in (1,4,5,6,7,8,9)
														and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
														and c.inactiveDate is null and c.deleteDate is null) )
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
		from CustomerApp app inner join  (select distinct appGroupID from customerAccount WITH(NOLOCK) where typeID = 1 and deleteDate is null) as a on a.appGroupID = app.groupID 
		cross apply @customerSubject s
		where app.deleteDate is null
		and (exchangeId is not null or (exchangeId is null and bankName !=''))
		group by s.customerID, app.groupID 



	select c.*,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	'serviceWallet' = appService.bankID,
	'serviceKeyID' = appService.secretKeyID,
	'feeServiceWallet' = appFee.bankID, 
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
	'masterCustomerID' = th.masterCustomerID,
	'newProfiles' = 0,
	'avgPayment' = 0,
	'giftCards' = 0, 
	'themeID' = th.id,
	'themeURL' = th.url   
	from customer c
	inner join @customerSubject s on c.id = s.customerID 
	inner join customerApp app on s.checkingAppID = app.id   
	inner join theme th on th.id = c.themeID 
	inner join vCustomerApp appService on appService.groupID = th.serviceAppGroupID 
	inner join vCustomerApp appFee on appFee.groupID = th.feeServiceAppGroupID 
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

	select cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.coldStorage, et.preserveWallet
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
		,app.coldStorageID
		,app.coldStorageData
		,app.coldStorageApproveBy
		,app.approveDate 
		,app.gasReplenishAppGroupID
		,app.intermediateWallet
		,app.intermediatePKID
		,'gasReplenishAppID' = gas.id 
		,'coinAmount1day' = 0 
		,'fiatAmount1day' = 0
		,'startAmountFiat1day' = 0 
		,'startAmountCoin1day' = 0
		,'endAmountFiat1day' = 0
		,'endAmountCoin1day' = 0
		,'coinAmount1month' = 0
		,'fiatAmount1month' = 0
		,'startAmountFiat1month' = 0
		,'startAmountCoin1month' = 0
		,'endAmountFiat1month' = 0
		,'endAmountCoin1month' = 0
		,'lastTransDt' = null

	from customerAccount w WITH(NOLOCK) 
		inner join @customerSubject s on ((s.runBatch = 1 and w.typeID = 1) or w.customerID = s.customerID )
		inner join @apps apps on apps.groupID = w.appGroupID 
		inner join vCustomerApp app on apps.appID = app.id 
		left join vCustomerApp gas on app.gasReplenishAppGroupID = gas.groupID  
		left join etherToken t on app.bankName = t.coinCode and app.network=t.network and isnull(app.bbWallet,'') != ''
	where w.deleteDate is null
	and app.deleteDate is null

/*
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
*/
	select 1 'dummy' where 1=0

	select * from walletBlocks w
	inner join @customerSubject s on w.customerID = s.customerID
GO
ALTER proc [dbo].[spGetCustomerApps] 
@customerID int,
@bbLookup bit = NULL,
@wyreLookup BIT = NULL
as
	if @bbLookup = 1 
	begin
		select a.id
			,a.customerID 
			,a.bankID
			,isnull(a.bankName,'USDC') 'bankName'
			,a.secretKeyID 
			,a.bbWallet
			,a.bbSecretKeyID
			,t.bbCoinCode
		from customerApp  a
			inner join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
		where a.deleteDate is null and (secretKeyID is not null or bbSecretKeyID is not null) and exchangeID is null and apiKey is null
	END
    ELSE IF @wyreLookup = 1
	BEGIN
		SELECT a.id
			,a.customerID 
			,a.bankID AS Address
			,a.bankName AS CoinCode
			,a.secretKeyID
			,a.providerId
			,a.providerData
			,a.network
		FROM customerApp  a
		WHERE a.deleteDate IS NULL AND a.providerId = 1
    END
	else
	begin
		declare @runBatch bit
		select @runBatch = isnull(runbatch,0) from customer where id = @customerID 

		select acc.*,
			a.[id]
			,a.[customerID]
			,a.groupID 
			,a.recreateInterval
			,a.recreateCheckDate 
			,a.[name]
			,a.[exchangeID]
			,a.[apiKey]
			,a.[secretKeyID]
			,a.[signerKeyID]
			,a.[bankID]
			,'bankName' = case when a.bankName is null and a.exchangeID is null then 'USDC' else a.[bankName] end
			,a.network
			,a.[plaidID]
			,a.cardExternalID 
			,a.wyreUserID 
			,a.[proxyID]
			,a.[createDate]
			,a.[deleteDate]
			,a.[updateDate]
			,a.[updateBy]
			,a.[locked]
			,a.[lockedType]
			,a.autoReplinish 
			,a.autoReplinishMinTrigger
			,a.autoReplinishAmount
			,a.archiveDate 
		
			,a.investTypeID
			,a.investAccountID
			,a.investAccessKey
			,a.investSecretKeyID
			,a.investUsername
			,a.investPassword

			,a.multisig
			,a.useIntermediate
			,a.clearGas
			,a.tag
			,a.bbWallet
			,a.bbSecretKeyID
			,a.secretKeyExposedDate
			,a.secretKeyExposedBy
			,t.bbCoinCode
			,a.coldStorageID
			,isnull(t2.isCredit,0) isCredit
			,a.providerId
			,a.providerData
			,a.coldStorageData
			,a.coldStorageApproveBy
			,a.approveDate 
			,a.gasReplenishAppGroupID 
			,'gasReplenishAppID' = gas.id
			,a.intermediateWallet
			,a.intermediatePKID
		from customerApp  a
			left join (select distinct appGroupID from customerAccount where typeID = 1 and deleteDate is null) as acc on a.groupID = acc.appGroupID 
			left join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
			left join etherToken t2 on a.bankName = t2.coinCode and a.network=t2.network
			left join vCustomerApp gas on a.gasReplenishAppGroupID = gas.groupID  
		where a.deleteDate is null
		and ((@runBatch = 1 and acc.appGroupID is not null) or (@runBatch = 0 and a.customerID = @customerID))
		and a.archiveDate is null
		order by network desc --for multi-coin wallet network will be empty and not the first one in the list

		--dependancies
		select a.id, p.name, 1 'type'
		from customerApp  a inner join destinationProfile p on p.withdrawAppID =a.id
		where a.deleteDate is null and p.deleteDate is null
		and ((@runBatch = 1 and 0=1) or (@runBatch = 0 and a.customerID = @customerID))
		and a.archiveDate is null
		union
		select a.id, acc.name, 2 'type'
		from customerApp  a inner join customerAccount acc on acc.appGroupID = a.groupID   
		where a.deleteDate is null and acc.deleteDate is null
		and ((@runBatch = 1 and acc.typeID=1) or (@runBatch = 0 and a.customerID = @customerID))
		--and a.customerID = @customerID
		and a.archiveDate is null
		union
		select a.id, cast(d.frequency as nvarchar(50)), 3 'type'
		from customerApp  a inner join depositSchedule d on d.fromGroupAppID = a.groupID or d.toGroupAppID = a.groupID    
		where a.deleteDate is null and d.deleteDate is null
		and ((@runBatch = 1 and 0=1) or (@runBatch = 0 and a.customerID = @customerID))
		and a.archiveDate is null

		--floating wallet archived apps
		select a.id
			,a.groupID
			,a.name
			,[bankID]
			,a.secretKeyID
			,a.signerKeyID 
			,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
			,a.network
			,[createDate]
			,archiveDate 
			,archiveScanDate
			,archiveLastTransferDate
			,bbWallet
			,bbSecretKeyID 
			,t.bbCoinCode
			,providerId 
			,providerData 
		from customerApp a
			left join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
		where a.deleteDate is null
		and a.customerID = @customerID
		and a.archiveDate is not null
	end
GO