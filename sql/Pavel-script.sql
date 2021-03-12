if not exists (select 1 from customerReserveWallet where id=0)
begin
	SET IDENTITY_INSERT customerReserveWallet ON
	insert customerReserveWallet (id) select 0
	SET IDENTITY_INSERT customerReserveWallet OFF
end
GO
--if not exists (select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='lastBlockBB')
--	ALTER TABLE customerApp ADD lastBlockBB bigint null
--GO
if not exists (select top 1 1 from sys.all_columns where object_id=object_id('walletBlocks') and name = 'blockchain')
	ALTER TABLE walletBlocks ADD blockchain nvarchar(10) NULL
GO
if not exists(select top 1 1 from walletBlocks where blockchain is not null)
	update walletBlocks set blockchain='ETH', storageLastBlock = 9029510;
	insert walletBlocks (customerID,blockchain,refundWalletLastBlock)
	select customerID,'BTC',refundWalletBTCLastBlock from walletBlocks where refundWalletBTCLastBlock is not null
GO
if exists(select top 1 1 from sys.all_columns where object_id=object_id('walletBlocks') and name = 'refundWalletBTCLastBlock')
	ALTER TABLE walletBlocks DROP COLUMN IF EXISTS refundWalletBTCLastBlock;
GO
if not exists (select top 1 1 from sys.columns where object_id=object_id('etherToken') and name='bbContractAddress')
	ALTER TABLE dbo.etherToken ADD bbContractAddress nvarchar(128) NULL, bbCoinCode nvarchar(10)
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
ALTER TABLE dbo.walletBlocks
	DROP CONSTRAINT FK_walletBlocks_customer
GO
ALTER TABLE dbo.customer SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
BEGIN TRANSACTION
GO
CREATE TABLE dbo.Tmp_walletBlocks
	(
	customerID int NOT NULL,
	blockchain nvarchar(10) NOT NULL,
	tempWalletLastBlock bigint NULL,
	refundWalletLastBlock bigint NULL,
	archiveLastBlock bigint NULL,
	storageLastBlock bigint NULL
	)  ON [PRIMARY]
GO
ALTER TABLE dbo.Tmp_walletBlocks SET (LOCK_ESCALATION = TABLE)
GO
IF EXISTS(SELECT * FROM dbo.walletBlocks)
	 EXEC('INSERT INTO dbo.Tmp_walletBlocks (customerID, blockchain, tempWalletLastBlock, refundWalletLastBlock, archiveLastBlock, storageLastBlock)
		SELECT customerID, blockchain, tempWalletLastBlock, refundWalletLastBlock, archiveLastBlock, storageLastBlock FROM dbo.walletBlocks WITH (HOLDLOCK TABLOCKX)')
GO
DROP TABLE dbo.walletBlocks
GO
EXECUTE sp_rename N'dbo.Tmp_walletBlocks', N'walletBlocks', 'OBJECT' 
GO
ALTER TABLE dbo.walletBlocks ADD CONSTRAINT
	PK_walletBlocks PRIMARY KEY CLUSTERED 
	(
	customerID,
	blockchain
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

GO
ALTER TABLE dbo.walletBlocks ADD CONSTRAINT
	FK_walletBlocks_customer FOREIGN KEY
	(
	customerID
	) REFERENCES dbo.customer
	(
	id
	) ON UPDATE  NO ACTION 
	 ON DELETE  NO ACTION 
	
GO
COMMIT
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

	select * from walletBlocks w
	inner join @customerSubject s on w.customerID = s.customerID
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

select distinct cc.*, et.decimals ,et.contractAddress,  uc.customerID  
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
	,app.apiKey 
	,w.displayOrder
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
ALTER proc [dbo].[spUpdateCustomerLastBlock]
@id int,
@blockchain nvarchar(50),
@tempWalletLastBlock bigint = null,
@refundWalletlastBlock bigint = null,
@archiveLastBlock bigint = null,
@storageLastBlock bigint = null
as
 
 if @tempWalletLastBlock is not null or @refundWalletlastBlock is not null or @archiveLastBlock is not null or @storageLastBlock is not null
 begin
	if exists(select top 1 1 from walletBlocks where (@id = 0 or customerID = @id) and blockchain = @blockchain)
		UPDATE walletBlocks SET 
			tempWalletLastBlock =isnull(@tempWalletLastBlock ,tempWalletLastBlock),
			refundWalletlastBlock = isnull(@refundWalletlastBlock,refundWalletlastBlock),
			archiveLastBlock = isnull(@archiveLastBlock,archiveLastBlock),
			storageLastBlock = isnull(@storageLastBlock,storageLastBlock)
		WHERE (@id = 0 or customerID = @id) and blockchain = @blockchain
	else if @id>0
		INSERT walletBlocks(customerID,blockchain,tempWalletLastBlock,refundWalletlastBlock,archiveLastBlock,storageLastBlock)
		SELECT @id, @blockchain, @tempWalletLastBlock, @refundWalletlastBlock, @archiveLastBlock, @storageLastBlock
end
GO
drop view vCustomerApp
GO
CREATE VIEW [dbo].[vCustomerApp]
AS 
SELECT a.id, a.customerID, a.name, a.exchangeID, a.apiKey, a.secretKeyID, a.signerKeyID, a.bankID, a.bankName, a.plaidID, a.cardExternalID, a.autoReplinish, a.createDate, a.deleteDate, a.updateDate, a.updateBy, a.locked, a.lockedType, a.investTypeID, a.investAccountID, a.investAccessKey, a.investSecretKeyID, a.investUsername, a.investPassword, a.proxyID, a.groupID, a.archiveDate, 
         a.archiveScanDate, a.archiveLastTransferDate, a.recreateInterval, a.recreateCheckDate, b.storageLastBlock lastBlock, a.autoReplinishMinTrigger, a.autoReplinishAmount, a.multisig, a.useIntermediate, a.clearGas, a.tag, a.network, bb.storageLastBlock lastBlockBB
FROM  dbo.customerApp AS a
INNER JOIN (SELECT MAX(id) id
            FROM  dbo.customerApp AS aa
            WHERE (deleteDate IS NULL)
            GROUP BY groupID) AS data ON data.id = a.id
LEFT OUTER JOIN dbo.walletBlocks b ON a.customerID = b.customerID and b.blockchain='ETH'
LEFT OUTER JOIN dbo.walletBlocks bb ON a.customerID = bb.customerID and bb.blockchain='BBETH'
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
@billToHTML nvarchar(max) = null,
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
@updateBy int = null
as

declare @errMes varchar(200)


if isnull(@name,'') != '' and exists(select 1 from customer where name = @name and id != @id)
begin
	declare @mes nvarchar(500) 
	set @mes = 'Name [' + @name + '] is not available';
	THROW 50000,@mes,1
end

if @entryWallet = 'DELETE'
begin
	delete from destinationProfile where customerid = @id
	delete from customerCoinCode where customerid = @id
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
				,feeWithdrawSWoth,feeWithdrawSWothType,feeWithdrawSWothMin,feeWithdrawSWothMax
				,maxEthGasPrice,[language])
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
		1,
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
		@maxEthGasPrice,
		@language 

	select @id = SCOPE_IDENTITY()

	insert into customerCoinCode (customerID,coinCode,coinName) select @id, 'USDC','Circle'
	insert into customerCoinCode (customerID,coinCode,coinName) select @id, 'BTC','Bitcoin'
	insert into customerCoinCode (customerID,coinCode,coinName) select @id, 'ETH','Etherium'
	insert into customerCoinCode (customerID,coinCode,coinName) select @id, 'USDT','Tether'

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
	insert into customerApp (customerID,name, bankID,SecretKeyID, locked, createDate, groupID,useIntermediate)
	select @id, 'Primary Wallet ' + right(@entryWallet,5), @entryWallet, @privateKeyID, 1, getdate(), @groupID,0

	select @appID = SCOPE_IDENTITY()

	insert into customerAccount (customerID, typeid, appGroupID, name, updateBy, updateDate)
	select @id,1, @groupID, 'Primary', @updateBy, getdate()  

	insert into customerAddressCategory (customerID,typeID,name)   
	select @id,1,cat.value  from string_split('Advertising,Customer Service,Commission,Contractor',',') as cat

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
		  ,tempWallet = isnull(@tempWallet,tempWallet)
		  ,tempWalletPrivateKeyID = isnull(@tempWalletPrivateKeyID,tempWalletPrivateKeyID)
		  ,tempWalletAgreementHook = isnull(@tempWalletAgreementHook,tempWalletAgreementHook)
		  ,tempWalletRightSignatureAPI = isnull(@tempWalletRightSignatureAPI,tempWalletRightSignatureAPI)
		  ,refundWallet = isnull(@refundWallet,refundWallet)
		  ,refundWalletPrivateKeyID = isnull(@refundWalletPrivateKeyID,refundWalletPrivateKeyID)
		  ,signerName = isnull(@signerName,signerName)
		  ,signerEmail = isnull(@signerEmail,signerEmail)
		  ,billToHTML = isnull(@billToHTML,billToHTML)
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