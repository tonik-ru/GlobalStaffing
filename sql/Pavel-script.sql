print N'Don''t forget to CLEAR Scaleout CACHE after running this script !!!'
if not exists(select top 1 1 from sys.columns where object_id=object_id('etherToken') and name='network')
	alter table etherToken ADD network nvarchar(20) NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerCoinCode') and name='network')
	alter table customerCoinCode ADD network nvarchar(20) NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerReserveWallet') and name='network')
	alter table customerReserveWallet ADD network nvarchar(20) NULL
GO
/* To prevent any potential data loss issues, you should review this script in detail before running it outside the context of the database designer.*/
BEGIN TRANSACTION
SET QUOTED_IDENTIFIER ON
SET ARITHABORT ON
SET NUMERIC_ROUNDABORT OFF
SET CONCAT_NULL_YIELDS_NULL ON
SET ANSI_NULLS ON
SET ANSI_PADDING ON
SET ANSI_WARNINGS ON
COMMIT
BEGIN TRANSACTION
GO
CREATE TABLE dbo.Tmp_etherToken
	(
	coinCode nvarchar(50) NOT NULL,
	network nvarchar(20) NOT NULL,
	contractAddress nvarchar(128) NULL,
	decimals tinyint NULL,
	bbContractAddress nvarchar(128) NULL,
	bbCoinCode nvarchar(50) NULL
	)  ON [PRIMARY]
GO
ALTER TABLE dbo.Tmp_etherToken SET (LOCK_ESCALATION = TABLE)
GO
IF EXISTS(SELECT * FROM dbo.etherToken)
begin
	update etherToken set network='BB' where coinCode in ('BBETH','BBBTC','BBUSDC','BBUSDT') and network is null
	update etherToken set network='BTC' where coinCode ='BTC' and network is null
	update etherToken set network='XMR' where coinCode ='XMR' and network is null
	update etherToken set network='TRX' where coinCode ='TRX' and network is null
	update etherToken set network='XLM' where coinCode ='XLM' and network is null
	update etherToken set network='BNB' where coinCode ='BNB' and network is null
	update etherToken set network='ETH' where network is null 
	update customerCoinCode set network='BB' where coinCode in ('BBETH','BBBTC','BBUSDC','BBUSDT') and network is null
	update customerCoinCode set network='BTC' where coinCode ='BTC' and network is null
	update customerCoinCode set network='XMR' where coinCode ='XMR' and network is null
	update customerCoinCode set network='TRX' where coinCode ='TRX' and network is null
	update customerCoinCode set network='XLM' where coinCode ='XLM' and network is null
	update customerCoinCode set network='BNB' where coinCode ='BNB' and network is null
	update customerCoinCode set network='ETH' where network is null
	update customerReserveWallet set network='BB' where coinCode in ('BBETH','BBBTC','BBUSDC','BBUSDT') and network is null
	update customerReserveWallet set network='BTC' where coinCode ='BTC' and network is null
	update customerReserveWallet set network='XMR' where coinCode ='XMR' and network is null
	update customerReserveWallet set network='TRX' where coinCode ='TRX' and network is null
	update customerReserveWallet set network='XLM' where coinCode ='XLM' and network is null
	update customerReserveWallet set network='BNB' where coinCode ='BNB' and network is null
	update customerReserveWallet set network='ETH' where network is null

	 EXEC('INSERT INTO dbo.Tmp_etherToken (coinCode, contractAddress, decimals, bbContractAddress, bbCoinCode, network)
		SELECT coinCode, contractAddress, decimals, bbContractAddress, bbCoinCode, network FROM dbo.etherToken WITH (HOLDLOCK TABLOCKX)')
end
GO
ALTER TABLE dbo.customerCoinCode
	DROP CONSTRAINT FK_customerCoinCode_etherToken
GO
DROP TABLE dbo.etherToken
GO
EXECUTE sp_rename N'dbo.Tmp_etherToken', N'etherToken', 'OBJECT' 
GO
ALTER TABLE dbo.etherToken ADD CONSTRAINT
	PK_etherToken PRIMARY KEY CLUSTERED 
	(
	coinCode,
	network
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

GO
ALTER TABLE dbo.customerCoinCode ADD CONSTRAINT
	FK_customerCoinCode_etherToken FOREIGN KEY
	(
	coinCode,
	network
	) REFERENCES dbo.etherToken
	(
	coinCode,
	network
	)
GO
ALTER TABLE dbo.customerCoinCode SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
GO
if not exists (select top 1 1 from etherToken where coinCode = 'USDT' and network ='TRON')
begin
	insert etherToken (coinCode,contractAddress,decimals,bbContractAddress,bbCoinCode,network )
	select 'USDT', 'TR7NHqjeKQxGTCi8q8ZY4pL8otSzgjLj6t',6,'0x5B1871cF72b58495425316EaD58Dce5eb769b15F','BBUSDT','TRON'
end
if not exists (select top 1 1 from etherToken where coinCode = 'USDC' and network ='STELLAR')
begin
	insert etherToken (coinCode,contractAddress,decimals,bbContractAddress,bbCoinCode,network )
	select 'USDC', '',6,'0x80550395B8bD32D1B34dc1Bdf3429D28Fe8c645d','BBUSDC','STELLAR'
end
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
	inner join etherToken et on cc.coinCode = et.coinCode 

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
ALTER PROC [dbo].[spGetInvestTransaction]
	@customerID INT,
	@type INT,
	@fromDt DATETIME = NULL,
	@toDt DATETIME = NULL,
	@status INT = NULL,
	@parentTransactionID INT = NULL,
	@id INT = NULL
AS
	SELECT i.*,  t.transactionSpeeed, t.network 
	FROM dbo.investTransaction i
		inner join transactions t on t.id = i.parentTransactionID 
	WHERE (@id IS NOT NULL AND i.id=@id) OR (
		(i.customerID=0 OR i.customerID=@customerID)
		AND (@type=-1 OR i.typeID=@type)
		AND (@fromDt IS NULL OR i.createDate>=@fromDt)
		AND (@toDt IS NULL OR i.createDate<=@toDt)
		AND (@status IS NULL OR i.confirmStatus=@status)
		AND (@parentTransactionID IS NULL OR i.parentTransactionID=@parentTransactionID)
		)
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactionSchedule') and name='network')
	alter table transactionSchedule ADD network nvarchar(10) NULL
GO
update transactionSchedule set network='BTC' where coinCode ='BTC' and network is null
update transactionSchedule set network='ETH' where network is null
update customerApp set network='BTC' where bankname='BTC' and network is null
update customerApp set network='ETH' where bankname='ETH' and network is null
update customerApp set network='ETH' where bankname='USDC' and network is null
update customerApp set network='ETH' where bankname='USDT' and network is null
GO
ALTER proc [dbo].[spGetCustomerApps]
@customerID int,
@bbLookup bit = null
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
			inner join etherToken t on a.bankName = t.coinCode and a.network=t.network and bbWallet is not null
		where a.deleteDate is null and secretKeyID is not null and exchangeID is null and apiKey is null
	end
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
		from customerApp  a
			left join (select distinct appGroupID from customerAccount where typeID = 1 and deleteDate is null) as acc on a.groupID = acc.appGroupID 
			left join etherToken t on a.bankName = t.coinCode and a.network=t.network and bbWallet is not null
		where a.deleteDate is null
		and ((@runBatch = 1 and acc.appGroupID is not null) or (@runBatch = 0 and a.customerID = @customerID))
		and a.archiveDate is null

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
ALTER proc [dbo].[spGetCustomerCoinCode]
as
	select cc.coinCode, cc.network , et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress  
	from dbo.customerCoinCode cc
	left outer join etherToken et on cc.coinCode = et.coinCode and cc.network = et.network 
	group by cc.coinCode, cc.network, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress
GO
ALTER VIEW [dbo].[vCustomerApp]
AS 
SELECT a.id, a.customerID, a.name, a.exchangeID, a.apiKey, a.secretKeyID, a.signerKeyID, a.bankID, a.bankName, a.plaidID, a.cardExternalID, a.autoReplinish, a.createDate, a.deleteDate, a.updateDate, a.updateBy, a.locked, a.lockedType, a.investTypeID, a.investAccountID, a.investAccessKey, a.investSecretKeyID, a.investUsername, a.investPassword, a.proxyID, a.groupID, a.archiveDate, 
         a.archiveScanDate, a.archiveLastTransferDate, a.recreateInterval, a.recreateCheckDate, b.storageLastBlock lastBlock, a.autoReplinishMinTrigger, a.autoReplinishAmount, a.multisig, a.useIntermediate, a.clearGas, a.tag, a.network, a.secretKeyExposedDate, a.secretKeyExposedBy,
		 bb.storageLastBlock lastBlockBB,
		 a.bbWallet,
		 a.bbSecretKeyID,
		 t.bbCoinCode   
FROM  dbo.customerApp AS a
INNER JOIN (SELECT MAX(id) id
            FROM  dbo.customerApp AS aa
            WHERE (deleteDate IS NULL)
            GROUP BY groupID) AS data ON data.id = a.id
left join etherToken t on a.bankName = t.coinCode and a.network = t.network and bbWallet is not null
LEFT OUTER JOIN dbo.walletBlocks b ON a.customerID = b.customerID and b.blockchain='ETH'
LEFT OUTER JOIN dbo.walletBlocks bb ON a.customerID = bb.customerID and bb.blockchain='BBETH'
GO
ALTER   proc [dbo].[spLoginUser]

	@username nvarchar(100)=null,
	@password nvarchar(100)=null,
	@ipAddress nvarchar(100) = null,
	@inviteID int = null,
	@themeID int = null,

	@clearPass  nvarchar(100) = null,
	@country  nvarchar(50) = null,
	@region  nvarchar(50) = null,
	@postalCode  nvarchar(50) = null,
	@lat float = null,
	@lon float = null,
	@fpPlugin nvarchar(max) = null,
	@fpFonts nvarchar(max) = null,
	@fpOs nvarchar(50) = null,
	@fpOsVersion nvarchar(50) = null,
	@fpBrowser nvarchar(50) = null,
	@fpBrowserVersion nvarchar(50) = null,
	@fpMobile bit = null,
	@fpCookies bit = null,
	@fpResolutionX int = null,
	@fpResolutionY int = null,
	@fpCanvas nvarchar(max) = null,
	@fpCanvasHash nvarchar(max) = null,
	@fpAccept nvarchar(50) = null,
	@fpEncoding nvarchar(50) = null,
	@fpLanguage nvarchar(50) = null,

	@ipFraudScore int = null,
	@ipConnectionType nvarchar(1) = null,
	@ipProxy bit = null,
	@ipVpn bit = null,
	@ipActiveVpn bit = null,
	@ipTor bit = null,
	@ipActiveTor bit = null,
	@ipRecentAbuse bit = null,
	@ipBot bit = null,
	@ipAbuseVelocity tinyint = null,

	@authorizedDevice bit = null,
	@lastLoginDt datetime = null,
	@lastUserId int = null
as

declare @id int, @status int =0, @attempts int = 0, @recentAttempts int = 0, @deviceStatus int=0, @deviceInvalidateDate datetime, 
	@alertMobile nvarchar(100), @alertEmail nvarchar(100), @emailCode nvarchar(100),
	@blockLevel tinyint = 0, @newBlockLevel tinyint = 0, @lastVerification datetime,
	@distanceStatus int = 0, @locationStatus int = 0, @locationDistance int = 0, @timeStatus int = 0, @vpnStatus int = 0, @torStatus int = 0,
	@verificationAttempts int = 0, @securityChanges int = 0, @notificationsChanges int = 0


select @id = id, 
	@blockLevel = isnull(blockLevel,0), 
	@lastVerification = isnull(lastContactVerificationDate,'1/1/2000'),
	@emailCode = emailSecurityCode  
from users u where username = @username

if @id is null
	set @status = 1  --invalid username
else if @blockLevel > 0
	set @status = 2  --invalid credentials
else if (select count(1) from users where username = @username and password = @password and deleteDate is null) = 0
	set @status = 2  --invalid credentials
else if (select count(1) from ipControl where userid= @id) > 0 and (select count(1) from ipControl where userid= @id and ipAddress = @ipAddress and whiteList = 1)  = 0
	set @status = 3 --bad IP


--------------------------
--breach preparation start

if @status = 1
	select @attempts = isnull(
			(select count(*) 
			from userLoginLog 
			where invalidLogin = @status and ipAddress = @ipAddress and dateadd(hour,4,loginDate) > getdate())
			,0)
else if @status in (2,3)
	select @attempts = isnull(
			(select count(*) 
			from userLoginLog 
			where invalidLogin = @status and username = @username and dateadd(hour,4,loginDate) > getdate() and loginDate > @lastVerification)
			,0)
else
	select @recentAttempts = isnull(
			(select count(*) 
			from userLoginLog 
			where invalidLogin > 0 and ipAddress = @ipAddress and dateadd(hour,4,loginDate) > getdate())
			,0)

if @status in (2,3) and @attempts >=5 and isnull(@blockLevel,0) < 2 
begin
	if @authorizedDevice = 1 or @lastUserId = @id  --someone trying to hack into account from owner's device
	begin		
		select @newBlockLevel = case when @attempts < 7 then 1 else 2 end

		update users set 
			blockLevel = @newBlockLevel,
			blockReason = 'excessive logins',
			blockDate = getdate()
		where id = @id

		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details)
		select getdate(), 5, @id, null,@id, 'blocked'
	end
	else
		select @newBlockLevel = isnull(@blockLevel,0)
end

if @status in (2,3) and @attempts >=5
begin
	update userDevice set invalidateDate = getdate() where userid = @id
end

if @status > 0
	select @alertMobile = case when phoneMobileVerified = 1 then phoneMobileCountryCode + phoneMobile else '' end,
		@alertEmail = case when emailAddressVerified = 1 then emailAddress else '' end
	from users where username = @username and deleteDate is null


--breach preparation end
------------------------

if @status = 0 and @inviteID > 0
begin
	declare @customerID int
	select @customerID = i.customerID 
		from users u inner join userInvite i on  u.emailAddress = i.emailAddress 
	where i.id = @inviteID 
	and u.id = @id

	if @customerID > 0 and not exists(select 1 from userCustomer where userid=@id and customerID = @customerID) 
	begin
		insert into userCustomer 
				(userID
				,customerID 	 
			   ,[allowTransfer]
			   ,[allowProfiles]
			   ,[allowRecipient]
			   ,[allowInvoices]
			   ,[allowUsers]
			   ,[allowDepositSchedule]
			   ,[allowInternalInvoices]
				)
		select 
			@id,
			customerID,
			allowTransfer,
			allowProfiles,
			allowRecipient,
			allowInvoices,
			allowUsers,
			allowDepositSchedule,
			allowInternalInvoices	
		from userInvite 
		where id = @inviteID 
	end		
end


declare @deviceID int, @similarDevice int, @locationID int

if @status = 0
begin
	select @deviceID = id, @deviceInvalidateDate = invalidateDate 
	from userDevice 
	where invalidateDate is null
	and userID= @id
	and fpMobile = @fpMobile
	and fpCookies = @fpCookies
	and fpOs = @fpOs 
	and fpOsVersion = @fpOsVersion 
	and fpBrowser = @fpBrowser 
	and fpAccept = @fpAccept 
	and fpLanguage = @fpLanguage 
	and fpEncoding = @fpEncoding 
	and fpCanvasHash = @fpCanvasHash --nvarchar(max)
	and fpPlugin = @fpPlugin --nvarchar(max)
	and fpFonts = @fpFonts --nvarchar(max)
	and fpResolutionX = @fpResolutionX 
	and fpResolutionY = @fpResolutionY 
	and fpBrowserVersion = @fpBrowserVersion 

	if @deviceID is null
	begin
		select top 1 @similarDevice = id from userDevice where invalidateDate is null and userID= @id
			and fpMobile = @fpMobile
			and fpCookies = @fpCookies
			and fpOs = @fpOs 
			and fpOsVersion = @fpOsVersion 
			and fpBrowser = @fpBrowser 
			and fpAccept = @fpAccept 
			and fpLanguage = @fpLanguage 
			and fpEncoding = @fpEncoding 
			and fpCanvasHash = @fpCanvasHash --nvarchar(max)
			and fpPlugin = @fpPlugin --nvarchar(max)
			and fpFonts = @fpFonts

		if @similarDevice is not null
		begin
			select @deviceStatus = 1 --concider as similar device as before as resolution and browser version might of changed
		end
		else
		begin
			select @deviceStatus = 2 --new device
		end

		INSERT INTO [dbo].[userDevice]
				   ([userID]
				   ,[createDate]
				   ,[fpPlugin]
				   ,[fpFonts]
				   ,[fpOs]
				   ,[fpOsVersion]
				   ,[fpBrowser]
				   ,[fpBrowserVersion]
				   ,[fpMobile]
				   ,[fpCookies]
				   ,[fpCanvas]
				   ,[fpCanvasHash]
				   ,[fpAccept]
				   ,[fpEncoding]
				   ,[fpLanguage]
				   ,[fpResolutionX]
				   ,[fpResolutionY])
		Select @id, GETDATE(),
			@fpPlugin, @fpFonts,@fpOs,@fpOsVersion,@fpBrowser,@fpBrowserVersion,@fpMobile,@fpCookies,@fpCanvas,@fpCanvasHash,@fpAccept,@fpEncoding,@fpLanguage,@fpResolutionX,@fpResolutionY

		select @deviceID = SCOPE_IDENTITY()
	end


	if @deviceStatus = 0 --existing device
	begin
		select @locationID = max(id)
		from userDeviceLocation
		where deviceID = @deviceID 
		and ipAddress = @ipAddress 
		and postalCode = @postalCode 
	end
	else if @deviceStatus = 1 --similar to existing device
	begin
		select @locationID = max(id)
		from userDeviceLocation
		where deviceID = @similarDevice  
		and ipAddress = @ipAddress 
		and postalCode = @postalCode 

		set @locationStatus = 1
	end
		
	if @locationID is null
	begin
		declare @originLat float = 40.9002, @originLon float = -73.7815 -- staten island, ny 10306
		select @locationDistance = dbo.CalculateDistance(@originLon,@originLat,@lon,@lat) 
		insert into userDeviceLocation 
			(userID,deviceID,createDate,postalCode,ipAddress,country,region, lat, lon, distance )
		select @id,@deviceID,GETDATE(),@postalCode,@ipAddress,@country,@region, @lat, @lon, @locationDistance  

		select @locationID = SCOPE_IDENTITY()

		set @locationStatus = 2
	end

	insert into userLoginLog (userID, loginDate, invalidLogin,username,password, deviceID, locationID, themeID,
			ipFraudScore, ipConnectionType, ipProxy, ipVpn, ipActiveVpn, ipTor, ipActiveTor, ipRecentAbuse, ipBot, ipAbuseVelocity)
	select @id, getdate(),0,'','',@deviceID,@locationID,@themeID,
		@ipFraudScore, @ipConnectionType, @ipProxy, @ipVpn, @ipActiveVpn, @ipTor, @ipActiveTor, @ipRecentAbuse, @ipBot, @ipAbuseVelocity 
end
else
begin
	insert into userLoginLog (userID, loginDate, ipAddress,invalidLogin,username,password, themeID,
		country, region, postalCode, fpPlugin, fpFonts, fpOs, fpOsVersion, fpBrowser, fpBrowserVersion, fpMobile, fpCookies,fpResolutionX, fpResolutionY, fpCanvas, fpCanvasHash, fpAccept, fpEncoding, fpLanguage,
		ipFraudScore, ipConnectionType, ipProxy, ipVpn, ipActiveVpn, ipTor, ipActiveTor, ipRecentAbuse, ipBot, ipAbuseVelocity)
	select isnull(@id,0),getdate(),@ipAddress, @status, @username, case when @status != 2 then '' else @clearPass + '~' + @password end, @themeID,
		@country, @region, @postalCode, @fpPlugin, @fpFonts, @fpOs, @fpOsVersion, @fpBrowser, @fpBrowserVersion, @fpMobile, @fpCookies, @fpResolutionX, @fpResolutionY, @fpCanvas, @fpCanvasHash, @fpAccept, @fpEncoding,@fpLanguage,
		@ipFraudScore, @ipConnectionType, @ipProxy, @ipVpn, @ipActiveVpn, @ipTor, @ipActiveTor, @ipRecentAbuse, @ipBot, @ipAbuseVelocity
end

-- fraud score start
if @status = 0
begin
	if @locationStatus = 2
	begin
		declare @avgDistance float
		select @avgDistance = avg(d.distance) 
		from userDeviceLocation d
		where id in (
				select top (10) percent d.id
				from userDeviceLocation d inner join userLoginLog l on l.deviceID = d.id 
				where l.userid = @id
					and d.userID = @id
					and l.invalidLogin = 0
					and l.loginDate > dateadd(month,-1,getdate())
				group by d.id
				having count(*) > 5
				order by count(*) desc
			)

		if @avgDistance is null 
			set @distanceStatus = 1
		else if @locationDistance + 10 > @avgDistance or @locationDistance -10 < @avgDistance 
			set @distanceStatus = 2
		else if @locationDistance + 25 > @avgDistance or @locationDistance -25 < @avgDistance 
			set @distanceStatus = 3
	end

	if not exists(select 1
					from (
							select top (80) percent datepart(hour,logindate) 'hr'
							from userLoginLog
							where userid = @id
							and invalidLogin = 0
							and loginDate > dateadd(day,-15,getdate())
							group by datepart(hour,logindate)
							having count(*) >= 2
						 ) as agData
					where hr = datepart(hour,getdate())
			)
	begin
		if exists(select 1
					from (
							select top (90) percent datepart(hour,logindate) 'hr'
							from userLoginLog
							where userid = @id
							and invalidLogin = 0
							and loginDate > dateadd(day,-15,getdate())
							group by datepart(hour,logindate)
							having count(*) >= 2
						 ) as agData
					where hr = datepart(hour,getdate())
				)
			select @timeStatus = 1
		else
		begin
			if exists(select 1 'id'
						from userLoginLog
						where userid = @id
						and invalidLogin = 0
						and loginDate > dateadd(day,-15,getdate())
						group by datepart(hour,logindate)
						having count(*) >= 2
						 ) 
				select @timeStatus = 2
		end
	end

	if @ipvpn = 1 and not exists(select 1  
				from userLoginLog 
				where userid = @id
				and invalidLogin = 0
				and loginDate > dateadd(month,-1,getdate())
				and ipVpn = 1
				group by deviceID, ipAddress  
				having count(*) > 5)
		select @vpnStatus = 1

	if @ipTor = 1 and not exists(select 1  
				from userLoginLog 
				where userid = @id
				and invalidLogin = 0
				and loginDate > dateadd(month,-1,getdate())
				and ipTor = 1
				group by deviceID, ipAddress  
				having count(*) > 5)
		select @ipTor = 1

	select @verificationAttempts = count(1) 
	from globalStaffingAudit.dbo.eventLog 
	where createdBy = @id
	and typeID = 12
	and isnull(flag,0) > 0
	and dt > dateadd(day,-1,getdate())

	select @securityChanges = count(1)
	from globalStaffingAudit.dbo.eventLog 
	where createdBy = @id
	and typeID = 12
	and isnull(flag,0) = 0
	and details in ('ResetPassword','ResetPin','Reset2fa')
	and dt > dateadd(day,-1,getdate())

	select @notificationsChanges = count(*)
	from globalStaffingAudit.dbo.eventLog 
	where createdBy = @id
	and typeID = 12
	and isnull(flag,0) = 0
	and details = 'SaveNotifications'
	and dt > dateadd(day,-1,getdate())
end
-- fraud score end

select @status 'status', @blockLevel 'blockLevel', @newBlockLevel 'newBlockLevel', @attempts 'attempts', @recentAttempts 'recentAttempts', 
		@deviceStatus 'deviceStatus', @deviceInvalidateDate 'invalidateDate',
		@locationStatus 'locationStatus', @timeStatus 'timeStatus', @distanceStatus 'distanceStatus', @vpnStatus 'vpnStatus', @torStatus 'torStatus',
		isnull(@alertMobile,'') 'alertMobile', isnull(@alertEmail,'') 'alertEmail', isnull(@emailCode,'') 'emailSecurityCode', 
		@verificationAttempts 'verificationAttempts', @securityChanges 'securityChanges', @notificationsChanges 'notificationsChanges'

select c.*,
	--b.tempWalletLastBlock,
	--b.refundWalletLastBlock,
	preferedCustomer,
	allowTransfer,
	allowProfiles,
	allowRecipient,
	allowInvoices,
	allowInternalInvoices,
	allowUsers,
	allowDepositSchedule,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	'exchangeApiKey' = binanceApps.apiKey,
	'exchangeSecretKeyID' = binanceApps.secretKeyID,
	'exchangeProxy' = binanceApps.proxy,
	'exchangeApiKeyA' = binanceAppsA.apiKey,
	'exchangeSecretKeyIDA' = binanceAppsA.secretKeyID,
	'exchangeProxyA' = binanceAppsA.proxy,
	'secretKeyID' = coinbaseApps.secretKeyID,
	'apiKey' = coinbaseApps.apiKey,
	'proxy' = coinbaseApps.proxy,
	'kycApprove' = kyc.approveDate,
	'kycID' = kyc.id,
	'kycMasterUserBlock' = masterU.kycBlockLevel,
	'masterUserBlock' = masterU.blockLevel,
	'masterCustomerID' = config.masterCustomerID,
	'newProfiles' = profiles.ct,
	'avgPayment' = avgPayment.amount,
	'giftCards' = giftCards.ct 
from customer c inner join userCustomer uc on c.id = uc.customerID 
	--inner join walletBlocks b on c.id = b.customerID and blockchain ='ETH'
	inner join users masterU on masterU.id =  c.masterUserID 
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
	left join (select customerID, count(*) 'ct'
					from destinationProfile 
					where createBy = @id 
					and createDate > dateadd(day,-1,getdate())
					group by customerID) as profiles on c.id = profiles.customerID 
	left join (select customerID, avg(fromAmountFiat) 'amount'
					from transactions 
					where createBy = @id
					and createDate > dateadd(month,-1,getdate())
					and type in (5,6)
					group by customerID) as avgPayment on c.id = avgPayment.customerID 
	left join (select t.customerID, count(*) 'ct'
					from destinationProfile p inner join transactions t on p.id = t.destinationProfileID 
					where t.createBy = @id
					and t.createDate > dateadd(day,-1,getdate())
					and p.name like 'Gift Card %'
					group by t.customerID) as giftCards on c.id = giftCards.customerID  
	left join kycField kyc on c.id = kyc.customerID
	left join config on c.id = config.masterCustomerID 
where @status=0 and uc.userID = @id
order by c.name 

select distinct cc.*, et.decimals ,et.contractAddress,  uc.customerID, et.bbCoinCode, et.bbContractAddress 
from customerCoinCode cc 
	inner join userCustomer uc on cc.customerID = uc.customerID and uc.userID = @id
	left outer join etherToken et on cc.coinCode = et.coinCode 
where @status=0 and userID = @id


select 
	w.[id]
	,w.[customerID]
	,w.[typeID]
	,w.[name]
	,w.[investAPR]
	,w.[autoInvest]
	,w.[autoInvestStartDate]
	,b.storageLastBlock lastBlock
	,w.[deleteDate]
	,w.[updateBy]
	,w.[updateDate]
	,w.[favorite]
	,w.appGroupID
	,'appID' = app.id
	,'plaidID' = app.[plaidID]
	,app.exchangeID 
	,w.[checkBalance]
	,w.[balanceLastCheckDt]
	,'balanceLastError' = case when w.[balanceLastError] is not null and zi.status = 3 then 'Invalid Proxy' else w.[balanceLastError] end
	,'address' = app.bankID
	,'privateKeyID' = app.secretKeyID
	,'signerKeyID' = app.signerKeyID 
	,'coinCode' = isnull(app.bankName,'USDC')
	,'network' = isnull(app.network,'ETH')
	,app.apiKey 
	,w.displayOrder
	,app.bbWallet
	,app.bbSecretKeyID
	,app.bbCoinCode
	,app.secretKeyExposedDate
	,app.investTypeID  
	
from customerAccount w 
	inner join walletBlocks b on w.customerID = b.customerID and blockchain ='ETH'
	inner join userCustomer uc on w.customerID = uc.customerID and uc.userID = @id
	inner join vCustomerApp app on app.groupID = w.appGroupID 
	left join proxyZoneitem zi on app.proxyID = zi.id 
where @status = 0 and userID = @id
and w.deletedate is null

select u.* 
	,'kycApprove' = kyc.approveDate 
	,'kycID' = kyc.id 
	,'lastCustomerID' = (select top 1 case when details in ('session expired') then customerID else null end
						from globalStaffingAudit.dbo.eventLog 
						where createdBy = @id
						and typeID = 9
						order by dt desc)
from users u left join kycField kyc on u.id = kyc.userID and kyc.customerID is null
where @status=0 and u.id = @id

select n.*
from userCustomerNotification n 
where @status=0 and userid = @id

select * 
from userDestinationProfile 
where @status=0 and userid = @id
GO