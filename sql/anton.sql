IF NOT EXISTS (SELECT * FROM sys.columns WHERE name='providerId' AND object_id = Object_ID(N'customerApp'))
	ALTER TABLE dbo.customerApp
	ADD providerId INT NULL
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE name='providerData' AND object_id = Object_ID(N'customerApp'))
	ALTER TABLE dbo.customerApp
	ADD providerData NVARCHAR(512)
GO


INSERT INTO dbo.etherToken
(
    coinCode,
    network,
    contractAddress,
    decimals,
    bbContractAddress,
    bbCoinCode,
    isCredit
)
SELECT e.coinCode,
       'WYRE',
       e.contractAddress,
       e.decimals,
       e.bbContractAddress,
       e.bbCoinCode,
       e.isCredit FROM dbo.etherToken e WHERE e.network IN ('ETH', 'BTC')
AND NOT EXISTS (SELECT * FROM dbo.etherToken e2 WHERE e2.coinCode=e.coinCode AND e2.network='WYRE')
GO


DECLARE @customerId INT = 33
INSERT INTO dbo.customerCoinCode
(
    customerID,
    coinCode,
    coinName,
    network
)
SELECT @customerId
	,cc.coinCode
	,cc.coinName
	,'WYRE'
FROM dbo.customerCoinCode cc
WHERE cc.customerID=@customerId AND cc.network IN ('ETH', 'BTC')
AND NOT EXISTS (SELECT * FROM dbo.customerCoinCode cc2 WHERE cc2.customerID=cc.customerID AND cc2.coinCode=cc.coinCode AND cc2.network='WYRE')
GO


INSERT INTO dbo.customerReserve
(
    name
)
SELECT 'WYRE' WHERE NOT EXISTS (SELECT * FROM dbo.customerReserve r WHERE r.name='WYRE')

GO



ALTER PROCEDURE [dbo].[spGetBBRestV2]
    @coinCode AS NVARCHAR(10) = NULL,
	@poolId AS INTEGER = 0
AS
BEGIN

DECLARE @addressList TABLE
(
	wallet NVARCHAR(128),
	customerId INT,
	coinCode NVARCHAR(10) INDEX IX_AddressList_Cover (wallet, customerId, coinCode)
)


INSERT INTO @addressList
(
    wallet,
	customerId,
	coinCode
)
SELECT a.bankID, a.customerID, a.bankName FROM dbo.customerApp a
WHERE a.bbWallet IS NOT NULL
/*
SELECT app.bankID,
       app.customerID,
       app.bankName
FROM
(
    SELECT tx.toWalletBB AS walletBB,
           tx.toCoinCode AS coinCode
    FROM dbo.transactions tx
    UNION
    SELECT tx.fromWalletBB,
           tx.fromCoinCode
    FROM dbo.transactions tx
) al
    INNER JOIN dbo.customerApp app
        ON app.bbWallet = al.walletBB
           AND app.bankName = al.coinCode
	INNER JOIN dbo.customer c ON c.id=app.customerID
WHERE al.walletBB IS NOT NULL
      AND al.walletBB <> ''
	  AND (c.reserveID = @poolId OR @poolId=0)
*/

SELECT ISNULL(inc.amountIn, 0) - ISNULL(outc.amountOut, 0) AS BalanceRest, inc.CoinCode, inc.reserveID FROM (
	SELECT SUM(t.toAmount) amountIn, SUM(t.toAmountFiat) amountInFiat, t.toCoinCode AS CoinCode, c.reserveID FROM dbo.transactions t
		INNER JOIN dbo.customer c ON c.id = t.customerID
	WHERE t.confirmStatus IN (2,3,8)
		AND EXISTS (SELECT * FROM @addressList al WHERE al.wallet=t.toWallet AND t.toCoinCode=al.coinCode AND t.customerID=al.customerId)
		AND (t.toCoinCode = @coinCode OR @coinCode IS NULL)
		AND (c.reserveID = @poolId OR @poolId = 0)
	GROUP BY t.toCoinCode, c.reserveID) AS inc
INNER JOIN  (
	SELECT SUM(t.fromAmount) amountOut, SUM(t.fromAmountFiat) amountOutFiat, t.fromCoinCode AS CoinCode, c.reserveID FROM dbo.transactions t 
		INNER JOIN dbo.customer c ON c.id = t.customerID
	WHERE
		EXISTS(SELECT * FROM @addressList al WHERE t.fromWallet=al.wallet AND t.fromCoinCode=al.coinCode AND t.customerID=al.customerId)
		AND (t.fromCoinCode = @coinCode OR @coinCode IS NULL)
		AND (c.reserveID = @poolId OR @poolId = 0)
	GROUP BY t.fromCoinCode, c.reserveID) outc
ON outc.CoinCode = inc.CoinCode AND outc.reserveID = inc.reserveID;

END

GO


ALTER VIEW [dbo].[vCustomerApp]
WITH SCHEMABINDING 
AS
SELECT        a.id, a.customerID, a.name, a.exchangeID, a.apiKey, a.secretKeyID, a.signerKeyID, a.bankID, a.bankName, a.plaidID, a.cardExternalID, a.wyreUserID, a.autoReplinish, a.createDate, a.deleteDate, a.updateDate, a.updateBy, 
                         a.locked, a.lockedType, a.investTypeID, a.investAccountID, a.investAccessKey, a.investSecretKeyID, a.investUsername, a.investPassword, a.proxyID, a.groupID, a.archiveDate, a.archiveScanDate, a.archiveLastTransferDate, 
                         a.recreateInterval, a.recreateCheckDate, b.storageLastBlock AS lastBlock, a.autoReplinishMinTrigger, a.autoReplinishAmount, a.multisig, a.useIntermediate, a.clearGas, a.tag, a.network, a.secretKeyExposedDate, 
                         a.secretKeyExposedBy, a.forwardToGroupID, bb.storageLastBlock AS lastBlockBB, a.bbWallet, a.bbSecretKeyID, t.bbCoinCode, t2.isCredit, a.providerId, a.providerData
FROM            dbo.customerApp AS a WITH (FORCESEEK) INNER JOIN
                             (SELECT        MAX(id) AS id
                               FROM            dbo.customerApp AS aa WITH (FORCESEEK)
                               WHERE        (deleteDate IS NULL)
                               GROUP BY groupID) AS data ON data.id = a.id LEFT OUTER JOIN
                         dbo.etherToken AS t ON a.bankName = t.coinCode AND a.network = t.network AND ISNULL(a.bbWallet, N'') <> '' LEFT OUTER JOIN
                         dbo.etherToken AS t2 ON a.bankName = t2.coinCode AND a.network = t2.network LEFT OUTER JOIN
                         dbo.walletBlocks AS b ON a.customerID = b.customerID AND b.blockchain = 'ETH' LEFT OUTER JOIN
                         dbo.walletBlocks AS bb ON a.customerID = bb.customerID AND bb.blockchain = 'BBETH'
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
			,[exchangeID]
			,[apiKey]
			,a.[secretKeyID]
			,[signerKeyID]
			,[bankID]
			,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
			,a.network
			,a.[plaidID]
			,cardExternalID 
			,wyreUserID 
			,[proxyID]
			,[createDate]
			,a.[deleteDate]
			,a.[updateDate]
			,a.[updateBy]
			,[locked]
			,[lockedType]
			,autoReplinish 
			,autoReplinishMinTrigger
			,autoReplinishAmount
			,archiveDate 
		
			,investTypeID
			,investAccountID
			,investAccessKey
			,investSecretKeyID
			,investUsername
			,investPassword

			,multisig
			,useIntermediate
			,clearGas
			,a.tag
			,a.bbWallet
			,a.bbSecretKeyID
			,a.secretKeyExposedDate
			,a.secretKeyExposedBy
			,t.bbCoinCode
			,a.forwardToGroupID
			,isnull(t2.isCredit,0) isCredit
			,a.providerId
			,a.providerData
		from customerApp  a
			left join (select distinct appGroupID from customerAccount where typeID = 1 and deleteDate is null) as acc on a.groupID = acc.appGroupID 
			left join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
			left join etherToken t2 on a.bankName = t2.coinCode and a.network=t2.network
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
			,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
			,[createDate]
			,archiveDate 
			,archiveScanDate
			,archiveLastTransferDate  
		from customerApp a
		where a.deleteDate is null
		and a.customerID = @customerID
		and a.archiveDate is not null
	end

GO


ALTER   PROC [dbo].[spGetCustomers]
	@getAll as integer=1,
	@masterOnly bit = null,
	@id int = null,
	@includeBalances bit = null
AS
SET NOCOUNT ON;

	declare @customerSubject table (customerID int, checkingAppID int, checkingAccID int, runBatch bit, primary key (customerID,checkingAppID) )
	declare @apps table (customerID int, groupID int, appID int)

	--CREATE TABLE #customerSubject (customerID int, checkingAppID int, checkingAccID int, runBatch bit, primary key (customerID,checkingAppID) )
	--CREATE TABLE #apps (customerID int, groupID int, appID int)

	insert @customerSubject
	select c.id, app.id, w.id, runBatch   
	from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
	where (@getAll>0 or (DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0 and DATALENGTH (serviceWallet)>0))
	and (@masterOnly is null or c.id = (select masterCustomerID from config))
	and ((@id is null and c.id > 1) or c.id = @id)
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

	select cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit   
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
@providerData NVARCHAR(512) = NULL,
@reserveWalletNetwork NVARCHAR(20) = NULL,
@providerId INT = NULL
as

if @customerID <= 0
begin
	if exists(select 1 from destinationProfile where deleteDate is null and  withdrawAppID = @id)
		THROW 50000,'Profile exists from selected app',1
	else if exists(select 1 from customerAccount ac inner join customerApp ap on ap.groupID = ac.appGroupID where ac.deleteDate is null and groupID = @groupID)
		THROW 50000,'Account exists from selected app',1 
	else if exists(select 1 from depositSchedule where deleteDate is null and  (fromGroupAppID = @groupID or toGroupAppID = @groupID))
		THROW 50000,'Recurring Deposit exists from selected app',1
	else if  exists(select 1 from transactions where fromGroupID = @groupID or toGroupID = @groupID and confirmStatus not in (2,3))
		THROW 50000,'Cannot remove app while assiciated transaction in progress',1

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
		RAISERROR ('Account already exists', 16, 1)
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
		insert into transactions (customerID , fromWallet,toWallet,fromCoinCode,toCoinCode,fromAmount,toAmount,fromAmountFiat,toAmountFiat,type,confirmStatus,confirmDate,txID,createDate,notes,destinationProfileID)
		select  @customerID,'n/a',@bankID,@bankName,@bankName,@adjustedBalanceCoin,@adjustedBalanceCoin,@adjustedBalanceFiat,@adjustedBalanceFiat,1,2,getdate(),'n/a','1/1/2019','auto ledger adjustment',
				(select top 1 id from destinationProfile where customerID=@customerID and profileType =1 and incomingTransfer =1)   

	if @bbWallet != '' and ((ISNULL(@bbSecretKeyID,'') != '' and isnull(@secretKeyID,'') != '') OR ISNULL(@providerData, '') <> '')
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode,network,walletData)
		select 1, @bankID, @secretKeyID, @signerKeyID, @bankName, ISNULL(@reserveWalletNetwork, @network), @providerData 

	if @createLinkCustomerID > 0
	begin
		declare @cName nvarchar(100), @vendorAddressID int
		select @cName = name from customer where id = @customerID 
		insert into customerAddress(customerID, company, name,createDate,type) 
		select @createLinkCustomerID,'client Service - ' + @cName,'client Service - ' + @cName,getdate(),1

		select @vendorAddressID = SCOPE_IDENTITY()

		insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
		select @createLinkCustomerID,@vendorAddressID,1,'client ' + @cName + ' - ' + @name,@bbWallet,@bankName,getdate(),@bbWallet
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


