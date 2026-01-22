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
@allowSystemExchange bit = null,
@allowGasReplenish bit = null,
@allowHotWallet bit = NULL,
@allowReserve bit = NULL,
@miningHostingWallet nvarchar(50) = null, --new mining facility
@miningHostingPrivateKeyID nvarchar(500) = null,
@incomingGasWallet nvarchar(100) = null,
@incomingGasPKID nvarchar(500) = null,
@gasWallet nvarchar(100) = null,
@gasWalletPKID nvarchar(500) = null,
@exchangeProviderAppID int = null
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
	insert into [dbo].[customer] ([name],[serviceFee],[taxFee],[exchangeFee]
				,[fiatCode],[coinCode],[startDate],[refundWallet],[refundWalletPrivateKeyID],masterUserID,reserveID,activeStatus,tag,tierID,confirmPaymentSMS,signinAlertSMS,themeID
				,feeReplenishMin,feeReplenishAmount,feeExchange,feeExchangeMin,feeExchangeMax,feeExchangeType,feeWallet,feeWalletMax,feeWalletMin,feeWalletType
				,feeAnonymous,feeAnonymousMin,feeAnonymousMax,feeAnonymousType,feeCard,feeCardType
				,feeWithdrawCB,feeWithdrawCBType,feeWithdrawCBMin,feeWithdrawCBMax,feeWithdrawSWusdc,feeWithdrawSWusdcType,feeWithdrawSWusdcMin,feeWithdrawSWusdcMax
				,feeWithdrawSWoth,feeWithdrawSWothType,feeWithdrawSWothMin,feeWithdrawSWothMax,feeExchangeSpread
				,maxEthGasPrice,[language],allowSystemExchange,allowGasReplenish,allowHotWallet,allowReserve 
				,company,address1,address2,city,state,zip,country,phone,merchantApiKey,merchantApiSecret
				,incomingGasWallet,incomingGasWalletPKID,gasWallet,gasWalletPrivateKeyID
)
	select @name,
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
		@allowSystemExchange,
		@allowGasReplenish,
		@allowHotWallet,
		@allowReserve 
		,@company,@address1,@address2,@city,@state,@zip,@country,@phone,@merchantApiKey,@merchantApiSecret
		,@incomingGasWallet,@incomingGasPKID,@gasWallet,@gasWalletPKID

	select @id = SCOPE_IDENTITY()

	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'USDC','Circle','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BTC','Bitcoin','BTC'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'WBTC','Wrapped Bitcoin','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'ETH','Etherium','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'USDT','Tether','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'USDT','Tether','TRX'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'ZIL','Zilla','ZIL'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'ETC','Etherium Classic','ETC'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'DOGE','DOGE','DOGE'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'LTC','LTC','LTC'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'XRP','XRP','XRP'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBUSDC','BB Circle','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBUSDT','BB Tether','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBETH','BB Etherium','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBBTC','BB Bitcoin','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBWBTC','BB Wrapped Bitcoin','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBZIL','BB Zilla','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBETC','BB Etherium Classic','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBDOGE','BB DOGE','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBLTC','BB LTC','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'KDA','KDA','KDA'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBKDA','BB KDA','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'FLOKI','Floki','ETH'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBFLOKI','BB Floki','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'ETHFI','EthFi','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBETHFI','BB EthFi','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PEPE','Pepe','ETH'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPEPE','BB Pepe','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'TRU','TruFi','ETH'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBTRU','BB TruFi','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'SYN','Synapse','ETH'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBSYN','BB Synapse','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'KAS','Kaspa','KAS'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBKAS','BB Kaspa','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PYUSD','PYUSD','ETH'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPYUSD','BB PYUSD','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BEL','BEL','BEL'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBBEL','BB BEL','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'JKC','JKC','JKC'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBJKC','BB JKC','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PEP','PEP','PEP'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPEP','BB PEP','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'LKY','LKY','LKY'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBLKY','BB LKY','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PAXG','PAXG','ETH'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPAXG','BB PAXG','BB'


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


	insert into userCustomer (userID,customerID,allowDepositSchedule,allowInternalInvoices,allowInvoices,allowProfiles,allowRecipient,allowTransfer,allowUsers, allowAccounts,allowTransferRules)
	select @updateBy, @id,1,1,1,1,1,1,1,1,1

	insert into walletBlocks(customerID,blockchain)	select @id,'ETH'
	--insert into walletBlocks(customerID,blockchain)	select @id,'BBETH'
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
	insert into customerApp (customerID,name,bankName,  bankID,SecretKeyID, locked, createDate, groupID,useIntermediate,cleargas,network,bbWallet,bbSecretKeyID, providerId, providerData,approveDate)
	select @id, 'Primary Wallet ' + right(@entryWallet,5),'USDC', @entryWallet, @privateKeyID, 1, getdate(), @groupID,2,2,'ETH', @bbWallet, @bbSecretKeyID, @entryWalletProviderId, @entryWalletProviderData,getdate()

	select @appID = SCOPE_IDENTITY()

	if isnull(@bbWallet,'') != ''
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode,network,walletData, providerId)
		select @reserveId, @bbWallet, @bbSecretKeyID, null, 'USDC', 'ETH', @entryWalletProviderData, @entryWalletProviderId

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


	if isnull(@miningHostingWallet,'') != ''
	begin
		declare @nftAddress int, @nftProfile int, @nftThemeID int
		
		insert into customerAddress(customerID, company, name,createDate,type) 
		select @id,'nft Distribution','nft Distribution',getdate(),1

		select @nftAddress = SCOPE_IDENTITY()

		insert into destinationProfile(customerID,addressID,profileType,name,toCoinCode,createDate,preferredNetwork)      
		select @id,@nftAddress,1,'nft Distribution','BTC',getdate(),'BTC'

		select @nftProfile = SCOPE_IDENTITY()

		select @nftThemeID = max(id) + 1 from theme

		INSERT INTO [dbo].[theme]
			([id],[name],[url],[profitShareCustomerID],[profitShareCustomerAmount],[profitShareFriendAmount],[smsAccount],[smsToken],[smsPhone],[emailServer],[emailAddress],[emailUsername],[emailPassword]
			,[masterWyreApiKey],[masterWyreApiSecret],[masterCustomerID],[ethReplenishAddress],[ethReplenishKeyId],[ethReplenishProfileId],[ethReplenishAddressReserve],[ethReplenishKeyIdReserve],[ethInterReplenishAddress]
			,[ethInterReplenishKeyId],[ethInterReplenishProfileId],[trxReplenishAddress],[trxReplenishKeyId],[trxReplenishProfileId],[ethRefundReplenishAddress],[ethRefundReplenishKeyId],[reserveReplenishProfileIDETH]
			,[reserveReplenishProfileIDUSDC],[reserveReplenishProfileIDUSDT],[reserveReplenishProfileIDBTC],[nftDistributionProfileID],[consolidationCustomerId],[consolidationProfileId],[cloudFlareEmail]
			,[cloudFlareAPI],[cloudFlareAccountID],[recaptchaServer],[recaptchaClient],[serviceAppGroupID],[feeServiceAppGroupID])
		select @nftThemeID,@name,@name+'.mintingdome.com',[profitShareCustomerID],[profitShareCustomerAmount],[profitShareFriendAmount],[smsAccount],[smsToken],[smsPhone],[emailServer],[emailAddress],[emailUsername],[emailPassword]
			,[masterWyreApiKey],[masterWyreApiSecret],@id,[ethReplenishAddress],[ethReplenishKeyId],[ethReplenishProfileId],[ethReplenishAddressReserve],[ethReplenishKeyIdReserve],[ethInterReplenishAddress]
			,[ethInterReplenishKeyId],[ethInterReplenishProfileId],[trxReplenishAddress],[trxReplenishKeyId],[trxReplenishProfileId],[ethRefundReplenishAddress],[ethRefundReplenishKeyId],[reserveReplenishProfileIDETH]
			,[reserveReplenishProfileIDUSDC],[reserveReplenishProfileIDUSDT],[reserveReplenishProfileIDBTC],@nftProfile,[consolidationCustomerId],[consolidationProfileId],[cloudFlareEmail]
			,[cloudFlareAPI],[cloudFlareAccountID],[recaptchaServer],[recaptchaClient],[serviceAppGroupID],[feeServiceAppGroupID]
		from theme
		where id = 6 --ezb

		update customer set themeID = @nftThemeID, notificationChatID = -4240273965 where id = @id 

		insert into customerAppGroup (customerID)
		select @id

		select @groupID = SCOPE_IDENTITY()

		insert into customerApp (customerID,name,bankName,  bankID,SecretKeyID, createDate, groupID,useIntermediate,cleargas,network,bbWallet,bbSecretKeyID, providerId,approveDate)
		select @id, 'Gross Services','USDC', @miningHostingWallet, @miningHostingPrivateKeyID, getdate(), @groupID,0,2,'ETH', @miningHostingWallet, @miningHostingPrivateKeyID, 0, getdate()

		select @appID = SCOPE_IDENTITY()

		insert into customerAccount (customerID, typeid, appGroupID, name, updateBy, updateDate,favorite,checkBalance )
		select @id,2, @groupID, 'Gross Services', @updateBy, getdate(),1,1

		insert into customerNftLocation (customerID,name,hostingSpaces,state,country,powerTypeID)
		select @id,@name,100,@state,@country,1
	end
end
else
begin
	UPDATE [dbo].[customer]
	   SET [name] = isnull(@name,name)
		  ,[tag] = isnull(@tag, tag)
		  ,[tierID] = isnull(@tierID,tierID)
		  ,[confirmPaymentSMS] = isnull(@confirmPaymentSMS,confirmPaymentSMS)
		  ,[signinAlertSMS] = isnull(@signinAlertSMS,signinAlertSMS)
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
		  ,city = isnull(@city,city)
		  ,state = isnull(@state,state)
		  ,zip = isnull(@zip,zip)
		  ,country = isnull(@country,country)
		  ,phone = isnull(@phone,phone)
		  ,masterUserID = isnull(@masterUserID,masterUserID)
		  ,outgoingAgreements = isnull(@outgoingAgreements,outgoingAgreements)
		  ,accountingProxyPrivateID = case when @accountingProxyPrivateID=-1 then null else isnull(@accountingProxyPrivateID,accountingProxyPrivateID) end
		  ,accountingProxyPublicID= case when @accountingProxyPublicID=-1 then null else isnull(@accountingProxyPublicID,accountingProxyPublicID) end
		  ,activeStatus = isnull(@activeStatus,activeStatus)
		  ,inactiveDate = case when @activeStatus = 1 then null else inactiveDate end
		  ,historyDays = isnull(@historyDays,historyDays)
		  ,backupWalletETH = isnull(@backupWalletETH,backupWalletETH)
		  ,backupWalletBTC = isnull(@backupWalletBTC,backupWalletBTC)
		  ,maxEthGasPrice = isnull(@maxEthGasPrice,maxEthGasPrice)
		  ,[language] = isnull(@language,[language])
		  ,allowSystemExchange = isnull(@allowSystemExchange,allowSystemExchange)
		  ,allowGasReplenish = isnull(@allowGasReplenish,allowGasReplenish)
		  ,allowHotWallet = isnull(@allowHotWallet,allowHotWallet)
		  ,allowReserve = isnull(@allowReserve,allowReserve)
		  ,merchantApiKey =isnull(@MerchantApiKey,MerchantApiKey)
		  ,merchantApiSecret = isnull(@merchantApiSecret,merchantApiSecret)
		  ,incomingGasWallet = isnull(@incomingGasWallet,incomingGasWallet)
		  ,incomingGasWalletPKID = isnull(@incomingGasPKID,incomingGasWalletPKID)
		  ,gasWallet = isnull(@gasWallet,gasWallet)
		  ,gasWalletPrivateKeyID = isnull(@gasWalletPKID,gasWalletPrivateKeyID)
		  ,exchangeProviderAppID = isnull(@exchangeProviderAppID,exchangeProviderAppID)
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

