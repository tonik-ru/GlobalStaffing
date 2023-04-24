if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='deleteDate')
	ALTER TABLE customer ADD deleteDate datetime NULL
GO

ALTER PROC [dbo].[spGetCustomers]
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
		select convert(int, value) from string_split(@ids,',')

	insert @customerSubject
	select c.id, app.id, w.id, runBatch   
	from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
		left join (select distinct masterCustomerID from theme) th on c.id = th.masterCustomerID 
	where (@getAll>0 or (((DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0) or app.providerId = 1) and DATALENGTH (serviceWallet)>0))
	and (@masterOnly is null or th.masterCustomerID is not null)
	and ((@id is null and c.id > 1) or c.id = @id)
	and (@masterOnly is not null or @ids is null or c.id in (select id from @idTable))
	and c.deleteDate is null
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
ALTER proc [dbo].[spGetCustomerSearch]
@text nvarchar(100)
as
	select c.id, c.name, c.tag  from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
	where c.activeStatus = 1 and c.deleteDate is null
	and (c.name like @text + '%' or c.tag like @text + '%')
GO
ALTER   proc [dbo].[spGetCustomerByCompanySearch]
@phrase nvarchar(100),
@postalCode nvarchar(100) = null
as

select c.*
from customer c
where  dbo.[Levenshtein](c.company,@phrase,1000) <= 2
and (@postalCode is null or c.zip = @postalCode) 
and deleteDate is null
order by dbo.[Levenshtein](c.company,@phrase,1000) desc
GO
ALTER proc [dbo].[spGetCustomerByEmail]
@emailList nvarchar(max),
@customerIDs nvarchar(max) = null
as

select data.*, c.name, app.id 'nftID', t.masterCustomerID, t.url    
from
	(
		select list.value 'email', u.id 'userID', c.id 'customerID', u.username,u.password 
		from string_split(@emailList,',') as list 
			left join users u on list.value = u.emailAddress 
			left join userCustomer uc on u.id = uc.userID 
			left join customer c on c.id = uc.customerID and c.masterUserID = u.id
		where u.deleteDate is null 
		and (@customerIDs is null or c.id in (select value from string_split(@customerIDs,',')))
	) as data
	inner join customer c on data.customerID = c.id and c.deleteDate is null
	inner join theme t on t.id = c.themeID 
	left join customerapp app on c.id=app.customerID and lockedType = 4 and app.deleteDate is null --nft storage
GO
ALTER proc [dbo].[spSaveCustomer]
@id int,
@versionStamp bigint,
@name nvarchar(50) = null,
@activeStatus tinyint = null,
@entryWallet nvarchar(50) = null,
@privateKeyID nvarchar(500) = null,
@serviceWallet nvarchar(50)=null,
@feeServiceWallet nvarchar(50)=null,
@serviceFee decimal(18,2)=null,
@taxFee decimal(18,2)=null,
@exchangeFee decimal(18,2)=null,
@accountingCompanyPublic nvarchar(100)=null,
@accountingCompanyPrivate nvarchar(100)=null,
@accountingTokenPublic nvarchar(100) = null,
@accountingTokenPrivate nvarchar(100) = null,
@accountingInvoiceToAccountID int = null,
@signerName nvarchar(50) = null,
@signerEmail nvarchar(50) = null,
@tempWallet nvarchar(50)=null,
@tempWalletPrivateKeyID nvarchar(500) = null,
@tempWalletAgreementHook nvarchar(500) = null,
@tempWalletRightSignatureAPI nvarchar(100) = null,
@refundWallet nvarchar(50)=null,
@refundWalletPrivateKeyID nvarchar(500) = null,
@exchangeApiKey nvarchar(300) = NULL,
@exchangeSecretKeyID nvarchar(500) = NULL,
@exchangeProxyID int = NULL,
@outgoingAgreements bit = null,
@accountingProxyPrivateID int = null, 
@accountingProxyPublicID int = null,
@fiatCode nvarchar(50) = null,
@coinCode nvarchar(10) = null,
@startDate datetime = null,
@company nvarchar(50) = null,
@address1 nvarchar(50) = null,
@address2 nvarchar(50) = null,
@city nvarchar(50) = null,
@state nvarchar(50) = null,
@zip nvarchar(50) = null,
@country nvarchar(50) = null,
@phone nvarchar(50) = null,
@masterUserID int = null,
@feeExchange decimal(18,4) = null,
@feeExchangeMin decimal(18,4) = null,
@feeExchangeMax decimal(18,4) = null,
@feeExchangeType tinyint = null,
@feeWallet decimal(18,4) = null,
@feeWalletMax decimal(18,4) = null,
@feeWalletMin decimal(18,4) = null,
@feeWalletType tinyint = null,
@feeAnonymous decimal(18,4) = null,
@feeAnonymousMin decimal(18,4) = null,
@feeAnonymousMax decimal(18,4) = null,
@feeAnonymousType tinyint = null,
@feeWithdrawCB decimal(18,4) = null,
@feeWithdrawCBType tinyint = null,
@feeWithdrawCBMin decimal(18,4) = null,
@feeWithdrawCBMax decimal(18,4) = null,
@feeWithdrawSWusdc decimal(18,4) = null,
@feeWithdrawSWusdcType tinyint = null,
@feeWithdrawSWusdcMin decimal(18,4) = null,
@feeWithdrawSWusdcMax decimal(18,4) = null,
@feeWithdrawSWoth decimal(18,4) = null,
@feeWithdrawSWothType tinyint = null,
@feeWithdrawSWothMin decimal(18,4) = null,
@feeWithdrawSWothMax decimal(18,4) = null,
@feeCard decimal(18,4) = null,
@feeCardType tinyint = null,
@feeReplenishMin decimal(18, 4) = null,
@feeReplenishAmount decimal(18, 4) = null,
@feeExchangeSpread decimal(18,4) = null,
@historyDays int = null,
@tag nvarchar(100) = null,
@tierID int = null,
@confirmPaymentSMS bit = null,
@signinAlertSMS bit = null,
@backupWalletETH nvarchar(50) = NULL,
@backupWalletBTC nvarchar(50) = NULL,
@themeID int = null,
@maxEthGasPrice money = null,
@language nvarchar(5) = null,
@MerchantApiKey nvarchar(50) = null,
@merchantApiSecret nvarchar(50) = null,
@updateBy int = NULL,
@entryWalletProviderData NVARCHAR(512) = NULL,
@entryWalletProviderId INT = NULL,
@refundWalletProviderData NVARCHAR(512) = NULL,
@refundWalletProviderId INT = NULL,
@reserveId INT = 0,
@bbWallet NVARCHAR(50) = NULL,
@bbSecretKeyID NVARCHAR(512) = NULL,
@allowSystemExchange bit = null

as

declare @errMes varchar(200)


if isnull(@name,'') != '' and exists(select 1 from customer where name = @name and id != @id)
begin
	declare @mes nvarchar(500) 
	set @mes = 'UVE:Name [' + @name + '] is not available';
	THROW 50000,@mes,1
end

if @historyDays > 0
	THROW 50000,'UVE:History wipe is not available at this time',1
if @reserveId<0
	update customer set deleteDate=GETDATE() where id=@id
else if @entryWallet = 'DELETE'
begin
	delete from destinationProfile where customerid = @id
	delete from customerCoinCode where customerid = @id
	delete from customerAddressCategory where customerid = @id
	delete from customerAddress where customerID = @id
	delete from customerApp where customerid = @id
	delete from customerAccountBankBalance where accountid in (select id from customerAccount where customerID = @id)
	delete from customerAccount where customerID = @id
	delete from customerAppGroup where customerID = @id
	delete from userCustomer where customerID = @id
	delete from customerProxyZone where customerID = @id
	delete from walletBlocks where customerID = @id
	delete from customer where id = @id
end
else if @id < 0
begin
	insert into [dbo].[customer] ([name],[serviceWallet],[feeServiceWallet],[serviceFee],[taxFee],[exchangeFee]
				,[fiatCode],[coinCode],[startDate],[refundWallet],[refundWalletPrivateKeyID],masterUserID,reserveID,activeStatus,tag,tierID,confirmPaymentSMS,signinAlertSMS,themeID
				,feeReplenishMin,feeReplenishAmount,feeExchange,feeExchangeMin,feeExchangeMax,feeExchangeType,feeWallet,feeWalletMax,feeWalletMin,feeWalletType
				,feeAnonymous,feeAnonymousMin,feeAnonymousMax,feeAnonymousType,feeCard,feeCardType
				,feeWithdrawCB,feeWithdrawCBType,feeWithdrawCBMin,feeWithdrawCBMax,feeWithdrawSWusdc,feeWithdrawSWusdcType,feeWithdrawSWusdcMin,feeWithdrawSWusdcMax
				,feeWithdrawSWoth,feeWithdrawSWothType,feeWithdrawSWothMin,feeWithdrawSWothMax,feeExchangeSpread
				,maxEthGasPrice,[language],allowSystemExchange)
	select @name,
		@serviceWallet,
		@feeServiceWallet, 
		@serviceFee,
		@taxFee,
		@exchangeFee,
		@fiatCode,
		@coinCode, 
		@startDate,
		@refundWallet,
		@refundWalletPrivateKeyID,
		@updateBy,
		@reserveId,
		1,
		@tag,
		@tierID, 
		@confirmPaymentSMS,
		@signinAlertSMS,
		@themeID,
		@feeReplenishMin,
		@feeReplenishAmount,
		@feeExchange,
		@feeExchangeMin,
		@feeExchangeMax,
		@feeExchangeType,
		@feeWallet,
		@feeWalletMax,
		@feeWalletMin,
		@feeWalletType,
		@feeAnonymous,
		@feeAnonymousMin,
		@feeAnonymousMax,
		@feeAnonymousType,
		@feeCard,
		@feeCardType,
		@feeWithdrawCB,
		@feeWithdrawCBType,
		@feeWithdrawCBMin,
		@feeWithdrawCBMax,
		@feeWithdrawSWusdc,
		@feeWithdrawSWusdcType,
		@feeWithdrawSWusdcMin,
		@feeWithdrawSWusdcMax,
		@feeWithdrawSWoth,
		@feeWithdrawSWothType,
		@feeWithdrawSWothMin,
		@feeWithdrawSWothMax,
		@feeExchangeSpread,
		@maxEthGasPrice,
		@language,
		@allowSystemExchange

	select @id = SCOPE_IDENTITY()

	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'USDC','Circle','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BTC','Bitcoin','BTC'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'WBTC','Wrapped Bitcoin','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'ETH','Etherium','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'USDT','Tether','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'USDT','Tether','TRX'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBUSDC','BB Circle','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBUSDT','BB Tether','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBETH','BB Etherium','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBBTC','BB Bitcoin','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBWBTC','BB Wrapped Bitcoin','BB'

	INSERT INTO dbo.customerCoinCode
	(
		customerID,
		coinCode,
		coinName,
		network
	)
	SELECT @id
		,cc.coinCode
		,cc.coinName
		,'WYRE'
	FROM dbo.customerCoinCode cc
	WHERE cc.customerID=@id AND cc.network IN ('ETH', 'BTC')
	AND NOT EXISTS (SELECT * FROM dbo.customerCoinCode cc2 WHERE cc2.customerID=cc.customerID AND cc2.coinCode=cc.coinCode AND cc2.network='WYRE')
	AND @entryWalletProviderId = 1


	insert into customerProxyZone  (customerID,proxyZoneID)
	select @id,id from proxyZone where name = 'Default'


	insert into userCustomer (userID,customerID,allowDepositSchedule,allowInternalInvoices,allowInvoices,allowProfiles,allowRecipient,allowTransfer,allowUsers)
	select @updateBy, @id,1,1,1,1,1,1,1    datet

	insert into walletBlocks(customerID,blockchain)	select @id,'ETH'
	insert into walletBlocks(customerID,blockchain)	select @id,'BBETH'
	insert into walletBlocks(customerID,blockchain)	select @id,'BTC'

	if isnull(@exchangeApiKey,'') != ''
	begin
		insert customerApp (customerID,name,exchangeID,apiKey,secretKeyID,proxyID,locked,lockedtype,createDate)
		select @id,'Binance',1,@exchangeApiKey,@exchangeSecretKeyID,@exchangeProxyID,1,1,getdate()
	end

	declare @groupID int
	insert into customerAppGroup (customerID)
	select @id

	select @groupID = SCOPE_IDENTITY()

	declare @appID int
	insert into customerApp (customerID,name,bankName,  bankID,SecretKeyID, locked, createDate, groupID,useIntermediate,cleargas,network,bbWallet,bbSecretKeyID, providerId, providerData)
	select @id, 'Primary Wallet ' + right(@entryWallet,5),'USDC', @entryWallet, @privateKeyID, 1, getdate(), @groupID,2,2,'ETH', @bbWallet, @bbSecretKeyID, @entryWalletProviderId, @entryWalletProviderData

	IF @refundWalletProviderId = 1
		INSERT INTO dbo.customerReserveWallet
		(
			reserveID,
			address,
			privateKeyID,
			signerKeyID,
			coinCode,
			balance,
			balanceLastCheck,
			network,
			preferred,
			walletData,
			providerId
		)
		VALUES
		(   @reserveId,
			@refundWallet, -- address - nvarchar(50)
			NULL, -- privateKeyID - nvarchar(500)
			NULL, -- signerKeyID - nvarchar(500)
			'USDC', -- coinCode - nvarchar(10)
			0, -- balance - decimal(38, 18)
			NULL, -- balanceLastCheck - datetime
			'ETH', -- network - nvarchar(20)
			NULL, -- preferred - tinyint
			@refundWalletProviderData,  -- walletData - nvarchar(512)
			@refundWalletProviderId
		)

	select @appID = SCOPE_IDENTITY()

	insert into customerAccount (customerID, typeid, appGroupID, name, updateBy, updateDate)
	select @id,1, @groupID, 'Primary', @updateBy, getdate()  

	insert into customerAddressCategory (customerID,typeID,name)   
	select @id,1,cat.value  from string_split('Advertising,Customer Service,Commission,Contractor',',') as cat



	declare @bbaMasterUserID int = 33,@bbaAddressID int 
	
	insert into customerAddress(customerID, company, name,createDate,type) 
	select @bbaMasterUserID,'client Primary - ' + @name,'client Primary - ' + @name,getdate(),1
	
	select @bbaAddressID = SCOPE_IDENTITY()

	insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
	select @bbaMasterUserID,@bbaAddressID,1,'client Primary - ' + @name,@entryWallet,'USDC',getdate(),@entryWallet
end
else
begin
	UPDATE [dbo].[customer]
	   SET [name] = isnull(@name,name)
		  ,[tag] = isnull(@tag, tag)
		  ,[tierID] = isnull(@tierID,tierID)
		  ,[confirmPaymentSMS] = isnull(@confirmPaymentSMS,confirmPaymentSMS)
		  ,[signinAlertSMS] = isnull(@signinAlertSMS,signinAlertSMS)
	 	  ,[serviceWallet] = isnull(@serviceWallet,[serviceWallet])
		  ,[feeServiceWallet] = isnull(@feeServiceWallet,feeServiceWallet)
		  ,[serviceFee] = isnull(@serviceFee,[serviceFee])
		  ,[taxFee] = isnull(@taxFee,[taxFee])
		  ,[exchangeFee] = isnull(@exchangeFee,[exchangeFee])
		  ,[feeExchange] = isnull(@feeExchange,[feeExchange])
		  ,[feeExchangeMin] = isnull(@feeExchangeMin,feeExchangeMin)
		  ,[feeExchangeMax] = isnull(@feeExchangeMax,feeExchangeMax)
		  ,[feeExchangeType] = isnull(@feeExchangeType,feeExchangeType)
		  ,[feeWallet] = isnull(@feeWallet,feeWallet)
		  ,[feeWalletMax] = isnull(@feeWalletMax,feeWalletMax)
		  ,[feeWalletMin] = isnull(@feeWalletMin,feeWalletMin)
		  ,[feeWalletType] = isnull(@feeWalletType,feeWalletType)
		  ,[feeAnonymous] = isnull(@feeAnonymous,feeAnonymous)
		  ,[feeAnonymousMin] = isnull(@feeAnonymousMin,feeAnonymousMin)
		  ,[feeAnonymousMax] = isnull(@feeAnonymousMax,feeAnonymousMax)
		  ,[feeAnonymousType] = isnull(@feeAnonymousType,feeAnonymousType)
		  ,[feeCard] = isnull(@feeCard,feeCard)
		  ,[feeCardType] = isnull(@feeCardType,feeCardType)
  		  ,feeWithdrawCB = isnull(@feeWithdrawCB,feeWithdrawCB)
		  ,feeWithdrawCBType = isnull(@feeWithdrawCBType,feeWithdrawCBType)
		  ,feeWithdrawCBMin = isnull(@feeWithdrawCBMin,feeWithdrawCBMin)
		  ,feeWithdrawCBMax = isnull(@feeWithdrawCBMax,feeWithdrawCBMax)
		  ,feeWithdrawSWusdc = isnull(@feeWithdrawSWusdc,feeWithdrawSWusdc)
		  ,feeWithdrawSWusdcType = isnull(@feeWithdrawSWusdcType,feeWithdrawSWusdcType)
		  ,feeWithdrawSWusdcMin = isnull(@feeWithdrawSWusdcMin,feeWithdrawSWusdcMin)
		  ,feeWithdrawSWusdcMax = isnull(@feeWithdrawSWusdcMax,feeWithdrawSWusdcMax)
		  ,feeWithdrawSWoth = isnull(@feeWithdrawSWoth,feeWithdrawSWoth)
		  ,feeWithdrawSWothType = isnull(@feeWithdrawSWothType,feeWithdrawSWothType)
		  ,feeWithdrawSWothMin = isnull(@feeWithdrawSWothMin,feeWithdrawSWothMin)
		  ,feeWithdrawSWothMax = isnull(@feeWithdrawSWothMax,feeWithdrawSWothMax)
		  ,feeReplenishMin = isnull(@feeReplenishMin,feeReplenishMin)
		  ,feeReplenishAmount = isnull(@feeReplenishAmount,feeReplenishAmount)
		  ,feeExchangeSpread = isnull(@feeExchangeSpread,feeExchangeSpread)
		  ,accountingCompanyPublic = isnull(@accountingCompanyPublic ,accountingCompanyPublic)
		  ,accountingCompanyPrivate = isnull(@accountingCompanyPrivate ,accountingCompanyPrivate)
		  ,accountingTokenPublic = isnull(@accountingTokenPublic,accountingTokenPublic)
		  ,accountingTokenPrivate = isnull(@accountingTokenPrivate,accountingTokenPrivate)
		  ,[accountingTokenExpireDatePublic] = case 
													when @accountingTokenPublic is not null then  dateadd(day,14,getdate()) 
													else [accountingTokenExpireDatePublic] end
		  ,[accountingTokenExpireDatePrivate] = case 
													when @accountingTokenPrivate is not null then  dateadd(day,14,getdate()) 
													else [accountingTokenExpireDatePrivate] end
		  ,accountingInvoiceToAccountID = isnull(@accountingInvoiceToAccountID,accountingInvoiceToAccountID)
		  ,tempWallet = isnull(@tempWallet,tempWallet)
		  ,tempWalletPrivateKeyID = isnull(@tempWalletPrivateKeyID,tempWalletPrivateKeyID)
		  ,tempWalletAgreementHook = isnull(@tempWalletAgreementHook,tempWalletAgreementHook)
		  ,tempWalletRightSignatureAPI = isnull(@tempWalletRightSignatureAPI,tempWalletRightSignatureAPI)
		  ,refundWallet = isnull(@refundWallet,refundWallet)
		  ,refundWalletPrivateKeyID = isnull(@refundWalletPrivateKeyID,refundWalletPrivateKeyID)
		  ,signerName = isnull(@signerName,signerName)
		  ,signerEmail = isnull(@signerEmail,signerEmail)
		  ,company = isnull(@company,company)
		  ,address1 = isnull(@address1,address1)
		  ,address2 = isnull(@address2,@address2)
		  ,city = isnull(city,city)
		  ,state = isnull(@state,state)
		  ,zip = isnull(@zip,zip)
		  ,country = isnull(@country,country)
		  ,phone = isnull(@phone,phone)
		  ,masterUserID = isnull(@masterUserID,masterUserID)
		  ,outgoingAgreements = isnull(@outgoingAgreements,outgoingAgreements)
		  ,accountingProxyPrivateID = case when @accountingProxyPrivateID=-1 then null else isnull(@accountingProxyPrivateID,accountingProxyPrivateID) end
		  ,accountingProxyPublicID= case when @accountingProxyPublicID=-1 then null else isnull(@accountingProxyPublicID,accountingProxyPublicID) end
		  ,activeStatus = isnull(@activeStatus,activeStatus)
		  ,historyDays = isnull(@historyDays,historyDays)
		  ,backupWalletETH = isnull(@backupWalletETH,backupWalletETH)
		  ,backupWalletBTC = isnull(@backupWalletBTC,backupWalletBTC)
		  ,maxEthGasPrice = isnull(@maxEthGasPrice,maxEthGasPrice)
		  ,[language] = isnull(@language,[language])
		  ,allowSystemExchange = isnull(@allowSystemExchange,allowSystemExchange)
		  ,merchantApiKey =isnull(@MerchantApiKey,MerchantApiKey)
		  ,merchantApiSecret = isnull(@merchantApiSecret,merchantApiSecret)
	 WHERE id = @id
	 and (@versionStamp is null or versionStamp = @versionStamp)

	if @@ROWCOUNT = 0
	begin
		set @errMes = N'Customer information is outdated. ID:' + convert(varchar(20),@id)
		RAISERROR (@errMes, 16, 1)
		return -1
	end

	update customerApp set
		 bankID = isnull(@entryWallet,bankID)
		 ,secretKeyID  = isnull(@privateKeyID,secretKeyID)
	where id = (select aa.id from customerAccount ac inner join vCustomerApp aa on ac.appGroupID = aa.groupID  where ac.customerID = @id and ac.typeid = 1)
end


select 'id' = id, convert(bigint,versionStamp) 'timeStamp'
from [customer] where id = @id 
GO
USE [tstGS_DevBackup]
GO
/****** Object:  StoredProcedure [dbo].[spSaveCustomerClosing]    Script Date: 20.04.2023 18:08:36 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER   PROCEDURE [dbo].[spSaveCustomerClosing]
	@id INT,
	@createdByUserId INT=NULL,
	@customerId INT=NULL,
	@dt DATETIME=NULL,
	@gasStationBalanceFiat MONEY =NULL,
	@gasStationTransactionId INT =NULL,
	@closingFinishDt DATETIME =NULL,
	@estimatedWithdrawalFeeFiat MONEY =NULL,
	@gasReplenishmentTransactionId INT =NULL,
	@confirmStatus INT =NULL
AS
BEGIN
	SET NOCOUNT ON;
	IF @id <= 0
	BEGIN
		INSERT INTO dbo.customerClosing
		(
			createdByUserId,
			customerId,
			dt,
			gasStationBalanceFiat,
			gasStationTransactionId,
			closingFinishDt,
			estimatedWithdrawalFeeFiat,
			gasReplenishmentTransactionId,
			confirmStatus
		)
		VALUES
		(
			@createdByUserId,
			@customerId,
			@dt,
			@gasStationBalanceFiat,
			@gasStationTransactionId,
			@closingFinishDt,
			@estimatedWithdrawalFeeFiat,
			@gasReplenishmentTransactionId,
			@confirmStatus
		 )

		 SELECT @id = SCOPE_IDENTITY()
	END
	ELSE
    BEGIN
		UPDATE dbo.customerClosing
		SET
			gasStationBalanceFiat = ISNULL(@gasStationBalanceFiat,gasStationBalanceFiat),
			gasStationTransactionId = ISNULL(@gasStationTransactionId,gasStationTransactionId),
			closingFinishDt = ISNULL(@closingFinishDt,closingFinishDt),
			estimatedWithdrawalFeeFiat = ISNULL(@estimatedWithdrawalFeeFiat,estimatedWithdrawalFeeFiat),
			gasReplenishmentTransactionId = ISNULL(@gasReplenishmentTransactionId,gasReplenishmentTransactionId),
			confirmStatus = ISNULL(@confirmStatus,confirmStatus)
		WHERE id = @id
	END

	SELECT @id AS id
    
END
GO
if not exists (select * from transactionType where id=13)
	insert transactionType(id,name) select 13,'Account Closing'
go
create or alter PROCEDURE [dbo].[spGetCustomerClosings]
	@id INT = null,
	@confirmStatus INT = null
AS
BEGIN
	SET NOCOUNT ON;

	declare @idTable table (id int)

	INSERT INTO @idTable (id)
	SELECT cc.id
    FROM dbo.customerClosing cc
    WHERE (@id IS NULL OR cc.id = @id)
          AND (@confirmStatus IS NULL OR cc.confirmStatus = @confirmStatus OR (@confirmStatus = -1 AND cc.confirmStatus between 1 and 9 ));

	SELECT * FROM dbo.customerClosing cc
	WHERE cc.id IN (SELECT ids.id FROM @idTable ids);

	SELECT * FROM dbo.customerClosingDetails cd
	WHERE cd.customerClosingId IN (SELECT ids.id FROM @idTable ids);
END
GO
ALTER proc [dbo].[spSaveCustomerAccount]
@id int,
@customerID int,
@typeID int = null,
@name nvarchar(100) = null,
@appID int = null,
@plaidID int = null,
@investAPR decimal(12,4) = null,
@autoInvest bit = null,
@favorite bit = null,
@checkBalance bit = null,
@displayOrder int = null,
@updateBy int = null
as

declare @groupID int
if @appID is null
	select @groupID = appGroupID from customerAccount where id = @id
else
	select @groupID = groupid from customerapp where id = @appID 

if @typeID=0
begin
	if exists(select 1 from transactions where (fromGroupID = @groupID or toGroupID = @groupID) and confirmStatus not in (2,3))
		THROW 50000,'UVE:Cannot remove account while associated transaction in progress',1

	update customerAccount set deleteDate = getdate() where id = @id 
end
else if @id < 0
begin
	if exists(select 1 from customerAccount 
						where customerID= @customerID 
						and deleteDate is null 
						and isnull(typeID,0) = isnull(@typeID,0) 
						and isnull(appGroupID,0) = isnull(@groupID,0) 
						and isnull(plaidID,0) = isnull(@plaidID,0))
	begin
		RAISERROR ('UVE:Account already exists', 16, 1)
		return -1
	end		

	if @groupID is null and @typeID != 4 
	begin
		RAISERROR ('UVE:Account Group ID is missing or corrupted', 16, 1)
		return -1
	end

	insert into customerAccount (
		customerID,
		typeID,
		name,
		appGroupID, 
		plaidID, 
		investAPR,
		autoInvest,
		autoInvestStartDate,
		favorite,
		checkBalance, 
		displayOrder,  
		updateBy,
		updateDate)
	select @customerID,
		@typeID,
		@name,
		@groupID, 
		@plaidID, 
		@investAPR,
		@autoInvest,
		case when @autoInvest = 1 then getdate() else null end,
		@favorite,
		@checkBalance,
		@displayOrder,   
		@updateBy,
		getdate() 
		 
	select @id = SCOPE_IDENTITY()
end
else
begin
	update customerAccount set
		name = isnull(@name,name),
		appGroupID = isnull(@groupID,appGroupID),
		plaidID = isnull(@plaidID,plaidID),
		autoInvest = isnull(@autoInvest,autoInvest),
		autoInvestStartDate = case when autoInvestStartDate is null and @autoInvest = 1 then getdate() else autoInvestStartDate end,
		favorite = isnull(@favorite,favorite),
		checkBalance = isnull(@checkBalance,checkBalance),
		displayOrder = isnull(@displayOrder,displayOrder),
		updateBy = @updateBy,
		updateDate = getdate() 
	where id = @id

	--check if multi-coin group exists
	if exists(select 1 from customerapp aSelf 
						inner join customerapp aOth on aSelf.customerID = aOth.customerID and aSelf.bbWallet = aOth.bbWallet and aSelf.bankName != aOth.bankName and aSelf.id != aOth.id
						inner join customerAccount a on aSelf.groupID = a.appGroupID 
				where a.id = @id and aOth.deleteDate is null)
		update customerAccount set
			name = isnull(@name,name),
			favorite = isnull(@favorite,favorite),
			checkBalance = isnull(@checkBalance,checkBalance),
			displayOrder = isnull(@displayOrder,displayOrder),
			updateBy = @updateBy,
			updateDate = getdate() 
		where appGroupID in (select aOth.groupID from customerapp aSelf 
									inner join customerapp aOth on aSelf.customerID = aOth.customerID and aSelf.bbWallet = aOth.bbWallet and aSelf.bankName != aOth.bankName and aSelf.id != aOth.id 
									inner join customerAccount a on aSelf.groupID = a.appGroupID 
								where a.id = @id and aOth.deleteDate is null)
		and deleteDate is null
end

select 'id' = @id
GO
ALTER PROC [dbo].[spSaveCustomerApp]
@id int,
@customerID int,
@groupID int,
@recreateInterval tinyint = null,
@recreateCheckDate datetime = null,
@name nvarchar(100) = null,
@exchangeID int = null,
@apiKey nvarchar(600) = null,
@secretKeyID nvarchar(500) = null,
@signerKeyID nvarchar(500)= null,
@bankID nvarchar(100) = null,
@bankName nvarchar(50) = null,
@network nvarchar(20) = null,
@plaidID int = null,
@cardExternalID nvarchar(50) = null,
@wyreUserID nvarchar(50) = null,
@autoreplenish bit = null,
@autoReplinishMinTrigger money = NULL,
@autoReplinishAmount money = NULL,
@proxyID int = null,
@locked bit = null,
@lockedType tinyint = null,
@updateBy int = NULL,
@investTypeID INT = NULL,
@investAccountID NVARCHAR(100) = NULL,
@investAccessKey NVARCHAR(200) = NULL,
@investSecretKeyID NVARCHAR(500) = NULL,
@investUsername NVARCHAR(50) = NULL,
@investPassword NVARCHAR(50) = NULL,
@archiveDate datetime = null,
@archiveScanDate datetime = null,
@archiveLastTransferDate datetime = null,
@useIntermediate tinyint = null,
@clearGas tinyint = null,
@tag nvarchar(255) = null,
@adjustedBalanceCoin decimal(38, 18) = null, --used to adjust balance for newly added wallet
@adjustedBalanceFiat decimal(38, 18) = null, --used to adjust balance for newly added wallet
@bbWallet nvarchar(100) = null,
@bbSecretKeyID nvarchar(500) = null,
@secretKeyExposedDate datetime = null,
@secretKeyExposedBy int = null,
@forwardToGroupID int = null,

@createLinkCustomerID int = NULL,
@createLinkNftID int = null,
@providerData NVARCHAR(512) = NULL,
@providerId INT = NULL
as

DECLARE @reseveId INT = 1

if @customerID <= 0
begin
	if exists(select 1 from destinationProfile where deleteDate is null and  withdrawAppID = @id)
		THROW 50000,'UVE:Profile exists from selected app',1
	else if exists(select 1 from customerAccount ac inner join customerApp ap on ap.groupID = ac.appGroupID where ac.deleteDate is null and groupID = @groupID)
		THROW 50000,'UVE:Account exists from selected app',1 
	else if exists(select 1 from depositSchedule where deleteDate is null and  (fromGroupAppID = @groupID or toGroupAppID = @groupID))
		THROW 50000,'UVE:Recurring Deposit exists from selected app',1
	else if  exists(select 1 from transactions where (fromGroupID = @groupID or toGroupID = @groupID) and confirmStatus not in (2,3))
		THROW 50000,'UVE:Cannot remove app while associated transaction in progress',1

	update customerApp set 
		deleteDate = getdate(), updateBy = @updateBy
	where groupID = @groupID 
	and deleteDate is null
end
else if @id <= 0
begin
	if exists(select * from customerApp 
						where customerID= @customerID 
						and deleteDate is null 
						and isnull(apiKey,'') = isnull(@apiKey,'') 
						and isnull(bankID,'') = isnull(@bankID,'') 
						and isnull(bankName,'') = isnull(@bankName,'') 
						and isnull(plaidID,0) = isnull(@plaidID,0)
						and isnull(wyreUserID,0) = isnull(@wyreUserID,0))
	begin
		RAISERROR ('UVE:Account already exists', 16, 1)
		return -1
	end		

	if isnull(@groupID,0) = 0
	begin
		insert into customerAppGroup (customerID)
		select @customerID

		select @groupID = SCOPE_IDENTITY()
	end

	insert into customerApp (
		customerID,
		name,
		exchangeID,
		apiKey,
		secretKeyID,
		signerKeyID,
		bankID,
		bankName,
		network,
		plaidID,
		cardExternalID, 
		wyreUserID,
		autoReplinish, 
		autoReplinishMinTrigger,
		autoReplinishAmount,
		proxyID,
		locked,
		lockedType,
		createDate,
		updateDate,
		archiveDate,
		updateBy,
		investTypeID,
		investAccountID,
		investAccessKey,
		investSecretKeyID,
		investUsername,
		investPassword,
		groupID,
		recreateInterval,
		useIntermediate,
		clearGas,
		tag,
		bbWallet,
		bbSecretKeyID,
		secretKeyExposedDate,
		secretKeyExposedBy,
		forwardToGroupID,
		providerId,
		providerData
)
	select
		@customerID,
		@name,
		@exchangeID,
		@apiKey,
		@secretKeyID,
		@signerKeyID,
		@bankID,
		@bankName,
		@network,
		@plaidID, 
		@cardExternalID,
		@wyreUserID, 
		@autoreplenish, 
		@autoReplinishMinTrigger,
		@autoReplinishAmount,
		case when @proxyID > 0 then @proxyID else null end,
		@locked,
		@lockedType,
		getdate(),
		GETDATE(),
		@archiveDate,
		@updateBy,
		@investTypeID,
		@investAccountID,
		@investAccessKey,
		@investSecretKeyID,
		@investUsername,
		@investPassword,
		@groupID,
		@recreateInterval,
		@useIntermediate,
		@clearGas,
		@tag,
		@bbWallet,
		@bbSecretKeyID,
		@secretKeyExposedDate, 
		@secretKeyExposedBy,
		@forwardToGroupID,
		@providerId,
		@providerData

	select @id = SCOPE_IDENTITY()

	if @adjustedBalanceCoin > 0
	BEGIN
		SELECT @reseveId = c.reserveID FROM dbo.customer c
		insert into transactions (customerID , fromWallet,toWallet,fromCoinCode,toCoinCode,fromAmount,toAmount,fromAmountFiat,toAmountFiat,type,confirmStatus,confirmDate,txID,createDate,notes,destinationProfileID)
		select  @customerID,'n/a',@bankID,@bankName,@bankName,@adjustedBalanceCoin,@adjustedBalanceCoin,@adjustedBalanceFiat,@adjustedBalanceFiat,1,2,getdate(),'n/a','1/1/2019','auto ledger adjustment',
				(select top 1 id from destinationProfile where customerID=@customerID and profileType =1 and incomingTransfer =1)   
	end

	if @bbWallet != '' and ((ISNULL(@bbSecretKeyID,'') != '' and isnull(@secretKeyID,'') != '') )
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode,network,walletData, providerId)
		select @reseveId, @bankID, @secretKeyID, @signerKeyID, @bankName, @network, @providerData, @providerId

	if @createLinkCustomerID > 0
	begin
		declare @cName nvarchar(100), @vendorAddressID int
		select @cName = name from customer where id = @customerID 
		insert into customerAddress(customerID, company, name,createDate,type,linkedCustomerID) 
		select @createLinkCustomerID,'client Service - ' + @cName,'client Service - ' + @cName,getdate(),1,@customerID

		select @vendorAddressID = SCOPE_IDENTITY()

		insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
		select @createLinkCustomerID,@vendorAddressID,1,'client ' + @cName + ' - ' + @name,@bbWallet,@bankName,getdate(),@bbWallet
	end

	if @createLinkNftID > 0
	begin
		declare @distName nvarchar(100), @distAddressId int, @distWallet nvarchar(200), @distCoin nvarchar(20)

		select @distName = case when nft.type = 1 then 'Coin Mining' else 'income ' + c.name end, @distWallet = bankid, @distCoin = bankName 
		from customerApp app inner join customernft nft on nft.depositAppID = app.id
		inner join customer c on c.id = app.customerID 
		where nft.id = @createLinkNftID

		insert into customerAddress(customerID, company, name,createDate,type) 
		select @customerID,@distName,@distName,getdate(),1

		select @distAddressId = SCOPE_IDENTITY()

		insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
		select @customerID,@distAddressId,1,@distName,@distWallet,@distCoin,getdate(),@distWallet
	end
end
else
begin
	update customerApp set
		name = isnull(@name,name),
		exchangeID = isnull(@exchangeID,exchangeID),
		apiKey = isnull(@apiKey,apiKey),
		secretKeyID = isnull(@secretKeyID,secretKeyID),
		signerKeyID = isnull(@signerKeyID,signerKeyID),
		bankID = isnull(@bankID,bankID),
		bankName = isnull(@bankName,bankName),
		network = isnull(@network,network),
		plaidID = isnull(@plaidID,plaidID), 
		cardExternalID = isnull(@cardExternalID,cardExternalID),
		wyreUserID = isnull(@wyreUserID,wyreUserID),
		autoReplinish = isnull(@autoreplenish,autoReplinish),
		autoReplinishMinTrigger = isnull(@autoReplinishMinTrigger,autoReplinishMinTrigger),
		autoReplinishAmount = isnull(@autoReplinishAmount,autoReplinishAmount),
		proxyID = isnull(@proxyID,case when @proxyID = 0 then null else proxyID end),
		investTypeID = ISNULL(@investTypeID,investTypeID),
		investAccountID = ISNULL(@investAccountID,investAccountID),
		investAccessKey = ISNULL(@investAccessKey,investAccessKey),
		investSecretKeyID = ISNULL(@investSecretKeyID,investSecretKeyID),
		investUsername = ISNULL(@investUsername,investUsername),
		investPassword = ISNULL(@investPassword,investPassword),
		recreateInterval = isnull(@recreateInterval,recreateInterval),	
		recreateCheckDate = isnull(@recreateCheckDate,recreateCheckDate),
		useIntermediate = isnull(@useIntermediate,useIntermediate),
		clearGas = isnull(@clearGas,clearGas), 
		tag = isnull(@tag,tag),
		archiveDate = ISNULL (@archiveDate,archiveDate),
		archiveScanDate = isnull(@archiveScanDate, archiveScanDate), 
		archiveLastTransferDate = isnull(@archiveLastTransferDate, archiveLastTransferDate), 
		bbWallet = isnull(@bbwallet,bbWallet),
		bbSecretKeyID = isnull(@bbsecretkeyid,bbSecretKeyID),
		secretKeyExposedDate = isnull(@secretKeyExposedDate,secretKeyExposedDate), 
		secretKeyExposedBy = isnull(@secretKeyExposedBy,secretKeyExposedBy),
		forwardToGroupID = isnull(@forwardToGroupID,forwardToGroupID),
		updateDate = getdate(),
		updateBy = @updateBy
	where id = @id
end

select 'id' = @id, 'groupId' = @groupID
GO