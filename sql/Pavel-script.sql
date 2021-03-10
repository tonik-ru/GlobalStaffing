if not exists (select 1 from customerReserveWallet where id=0)
begin
	SET IDENTITY_INSERT customerReserveWallet ON
	insert customerReserveWallet (id) select 0
	SET IDENTITY_INSERT customerReserveWallet OFF
end
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='lastBlockBB')
	ALTER TABLE customerApp ADD lastBlockBB bigint null
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('etherToken') and name='bbContractAddress')
	ALTER TABLE dbo.etherToken ADD bbContractAddress nvarchar(128) NULL, bbCoinCode nvarchar(50)
GO
ALTER proc [dbo].[spGetCustomerCoinCode]
as
	select cc.coinCode, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress  
	from dbo.customerCoinCode cc
	left outer join etherToken et on cc.coinCode = et.coinCode 
	group by cc.coinCode, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress
GO
ALTER PROC [dbo].[spGetCustomers]
	@getAll as integer=1,
	@masterOnly bit = null,
	@id int = null,
	@includeBalances bit = null
AS
SET NOCOUNT ON;

	declare @customerSubject table (customerID int, checkingAppID int, checkingAccID int, primary key (customerID,checkingAppID) )
	declare @apps table (customerID int, groupID int, appID int)

	insert @customerSubject
	select c.id, app.id, w.id  
	from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
	where (@getAll>0 or (DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0 and DATALENGTH (serviceWallet)>0))
	and (@masterOnly is null or c.id = (select masterCustomerID from config))
	and ((@id is null and c.id > 1) or c.id = @id)
	and c.activeStatus = 1
	and exists(select 1 from config where systemState = 1)

	insert into @apps
	select app.customerID, app.groupID, max(app.id) 
	from @customerSubject s inner join CustomerApp app on s.customerID = app.customerID 
	where app.deleteDate is null
	group by app.customerID, app.groupID 


	select c.*,
	b.tempWalletLastBlock,
	b.refundWalletLastBlock,
	b.refundWalletBTCLastBlock,
	b.archiveLastBlock,
	b.storageLastBlock,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	'serviceKeyID' = (select secretKeyID from customerApp where bankID = c.serviceWallet),
	'entryWallet' = app.bankID, 
	'privateKeyID' = app.secretKeyID,
	'signerKeyID' = app.signerKeyID,
	'lastBlock' = app.lastBlock,
	'lastBlockBB' = app.lastBlockBB,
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
	'masterCustomerID' = config.masterCustomerID,
	'newProfiles' = 0,
	'avgPayment' = 0,
	'giftCards' = 0, 
	'themeID' = th.id,
	'themeURL' = th.url   
	from customer c
	inner join @customerSubject s on c.id = s.customerID 
	inner join walletBlocks b on c.id = b.customerID 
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
	inner join etherToken et on cc.coinCode = et.coinCode 

	select 
		w.[id]
		,w.[customerID]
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
	from customerAccount w 
		inner join @customerSubject s on w.customerID = s.customerID 
		inner join @apps apps on apps.groupID = w.appGroupID 
		inner join customerApp app on apps.appID = app.id 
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
GO
ALTER proc [dbo].[spUpdateCustomerLastBlock]
@id int,
@lastBlock bigint = null,
@lastBlockBB bigint = null,
@tempWalletLastBlock bigint = null,
@refundWalletlastBlock bigint = null,
@archiveLastBlock bigint = null,
@storageLastBlock bigint = null
as
 
 if @tempWalletLastBlock is not null or @refundWalletlastBlock is not null or @archiveLastBlock is not null or @storageLastBlock is not null
	 UPDATE walletBlocks SET 
	   tempWalletLastBlock =isnull(@tempWalletLastBlock ,tempWalletLastBlock),
	   refundWalletlastBlock = isnull(@refundWalletlastBlock,refundWalletlastBlock),
	   archiveLastBlock = isnull(@archiveLastBlock,archiveLastBlock),
	   storageLastBlock = isnull(@storageLastBlock,storageLastBlock)
	 WHERE (@id = 0 or customerID = @id)

 if @lastBlock is not null or @lastBlockBB is not null
 begin
	declare @groupID int
	select @groupID=appgroupId from customerAccount where customerID = @id and typeID = 1

	update customerApp 
		SET lastBlock = ISNULL(@lastBlock,lastBlock),
			lastBlockBB = ISNULL(@lastBlockBB,lastBlockBB)
	where groupID = @groupID
 end