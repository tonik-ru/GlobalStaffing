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
if not exists (select top 1 1 from sys.columns where object_id('reserveTransactions')=object_id and name='burnTaskID')
	alter table reserveTransactions ADD burnTaskID int null
GO
ALTER proc [dbo].[spSaveReserveTransaction]
	@id int,
	@customerID int=null,
	@reserveWalletID int=null,
	@parentTransactionID int=null,
	@fromWallet nvarchar(50)=null,
	@toWallet nvarchar(50)=null,
	@coinCode nvarchar(20)=null,
	@amount decimal(38,18)=null,
	@txID nvarchar(300)=null,
	@confirmStatus int =null,
	@burnTaskID int=null
as
	if @id<=0
	begin
		if @customerID is null or @parentTransactionID is null or @fromWallet is null or @coinCode is null or @amount is null
			THROW 50000,'Invalid Argument',1
		insert reserveTransactions (customerID,reserveWalletID,parentTransactionID,fromWallet,toWallet,coinCode,amount,txID,confirmStatus,confirmDate, burnTaskID)
		select @customerID,@reserveWalletID,@parentTransactionID,@fromWallet,@toWallet,@coinCode,@amount,@txID,@confirmStatus,getdate(), @burnTaskID 
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update reserveTransactions
		set txID = isnull(@txid,txID),
			toWallet =  isnull(@toWallet, toWallet),
			confirmStatus = isnull(@confirmStatus, confirmStatus ),
			confirmDate = getDate(),
			burnTaskID = isnull(@burnTaskID, burnTaskID)
		where id=@id
		select id from reserveTransactions where id=@id
	end
GO
