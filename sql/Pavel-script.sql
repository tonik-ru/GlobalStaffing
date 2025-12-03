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
@coldStorageID nvarchar(50) = null,
@coldStorageData nvarchar(max) = null,
@coldStorageApproveBy int = null,

@createLinkCustomerID int = NULL,
@createLinkNftID int = null,
@providerData NVARCHAR(512) = NULL,
@providerId INT = NULL,
@approveRuleId int = null,
@gasReplenishAppGroupID int = null,
@intermediateWallet nvarchar(100) = null,
@intermediatePKID nvarchar(500) = null
as

DECLARE @reserveId INT
declare @approveID int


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

	select @reserveId = reserveID from customer where id = @customerID 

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
		coldStorageID,
		coldStorageData,
		coldStorageApproveBy,
		providerId,
		providerData,
		approveDate,
		gasReplenishAppGroupID,
		intermediateWallet,
		intermediatePKID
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
		@coldStorageID,
		@coldStorageData,
		@coldStorageApproveBy,
		@providerId,
		@providerData,
		case when @approveRuleId is null then getdate() else null end,
		@gasReplenishAppGroupID,
		@intermediateWallet,
		@intermediatePKID

	select @id = SCOPE_IDENTITY()

	if @approveRuleId is not null
	begin
		insert into transactionsApproval (customerID,appID,ruleID,approveBy1aID,approveBy1bID,approveBy1cID,approveBy2aID,approveBy2bID,approveBy2cID,approveBy3ID,approveBy4ID,approveBy5ID)
		select @customerID,@id,@approveRuleId, approveBy1a,approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5  
		from customerApprovalRule with (nolock)
		where id = @approveRuleId 

		select @approveID = SCOPE_IDENTITY()
	end

	if @adjustedBalanceCoin > 0
	BEGIN
		--SELECT @reseveId = c.reserveID FROM dbo.customer c
		insert into transactions (customerID , fromWallet,toWallet,fromCoinCode,toCoinCode,fromAmount,toAmount,fromAmountFiat,toAmountFiat,type,confirmStatus,confirmDate,txID,createDate,notes,destinationProfileID)
		select  @customerID,'n/a',@bankID,@bankName,@bankName,@adjustedBalanceCoin,@adjustedBalanceCoin,@adjustedBalanceFiat,@adjustedBalanceFiat,1,2,getdate(),'n/a','1/1/2019','auto ledger adjustment',
				(select top 1 id from destinationProfile where customerID=@customerID and profileType =1 and incomingTransfer =1)   
	end

	if @bankNAme != '' and @bbWallet != '' and ((ISNULL(@bbSecretKeyID,'') != '' and isnull(@secretKeyID,'') != '') ) and isnull(@lockedType,0) in (0,3) --  and not exists(select 1 from customerapp where id != @id and customerID = @customerID and bankID = @bankID and bankName = @bankName and deleteDate is null)
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode,network,walletData, providerId)
		select @reserveId, @bankID, @secretKeyID, @signerKeyID, @bankName, @network, @providerData, @providerId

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
		
		select @distName = left('Distribution (' + cast(nft.id as varchar(20)) + ') ' + nft.name ,200) ,
			   @distWallet = bankid, @distCoin = bankName 
		from customerApp app 
			inner join customerNftDepositApps dApps on app.id = dApps.depositAppID and app.bankName = @bankName 
			inner join customernft nft on nft.id = dApps.nftID 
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
		providerId = isnull(@providerId,providerId),
		providerData = isnull(@providerData,providerData),  
		coldStorageApproveBy = isnull(@coldStorageApproveBy,coldStorageApproveBy),
		gasReplenishAppGroupID = isnull(@gasReplenishAppGroupID,gasReplenishAppGroupID),
		intermediateWallet = isnull(@intermediateWallet,intermediateWallet),
		intermediatePKID = isnull(@intermediatePKID,intermediatePKID),
		updateDate = getdate(),
		updateBy = @updateBy
	where id = @id
end

select 'id' = @id, 'groupId' = @groupID, 'approveID' = @approveID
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
@allowSystemExchange bit = null,
@allowGasReplenish bit = null,
@allowHotWallet bit = NULL,
@allowReserve bit = NULL,
@miningHostingWallet nvarchar(50) = null, --new mining facility
@miningHostingPrivateKeyID nvarchar(500) = null,
@incomingGasWallet nvarchar(100) = null,
@incomingGasPKID nvarchar(500) = null,
@gasWallet nvarchar(100) = null,
@gasWalletPKID nvarchar(500) = null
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
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBUSDC','BB Circle','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBUSDT','BB Tether','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBETH','BB Etherium','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBBTC','BB Bitcoin','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBWBTC','BB Wrapped Bitcoin','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBZIL','BB Zilla','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBETC','BB Etherium Classic','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBDOGE','BB DOGE','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id, 'BBLTC','BB LTC','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'KDA','KDA','KDA'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBKDA','BB KDA','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'FLOKI','Floki','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBFLOKI','BB Floki','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'ETHFI','EthFi','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBETHFI','BB EthFi','BB'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PEPE','Pepe','ETH'
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPEPE','BB Pepe','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'TRU','TruFi','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBTRU','BB TruFi','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'SYN','Synapse','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBSYN','BB Synapse','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'KAS','Kaspa','KAS'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBKAS','BB Kaspa','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PYUSD','PYUSD','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPYUSD','BB PYUSD','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BEL','BEL','BEL'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBBEL','BB BEL','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'JKC','JKC','JKC'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBJKC','BB JKC','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PEP','PEP','PEP'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPEP','BB PEP','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'LKY','LKY','LKY'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBLKY','BB LKY','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PAXG','PAXG','ETH'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBPAXG','BB PAXG','BB'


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