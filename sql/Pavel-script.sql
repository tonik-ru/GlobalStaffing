
ALTER PROC [dbo].[spGetCustomers]
	@getAll as integer=1,
	@id int = null
AS
	declare @customerSubject table (customerID int primary key)

	insert @customerSubject
	select c.id from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
	where @getAll>0 or (DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0 and DATALENGTH (serviceWallet)>0)
	and (@id is null or c.id = @id)
	and c.activeStatus = 1
	and exists(select 1 from config where systemState = 1)

	select c.*,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	'serviceKeyID' = (select secretKeyID from customerApp where bankID = c.serviceWallet),
	'entryWallet' = app.bankID, 
	'privateKeyID' = app.secretKeyID,
	'signerKeyID' = app.signerKeyID,
	'lastBlock' = w.lastBlock,
	'exchangeApiKey' = binanceApps.apiKey,
	'exchangeSecretKeyID' = binanceApps.secretKeyID,
	'exchangeProxy' = binanceApps.proxy,
	'secretKeyID' = coinbaseApps.secretKeyID,
	'apiKey' = coinbaseApps.apiKey,
	'proxy' = coinbaseApps.proxy
	from customer c
	inner join @customerSubject s on c.id = s.customerID 
	inner join customerAccount w on c.id = w.customerID and w.typeID = 1
	inner join vCustomerApp app on w.appGroupID = app.groupID  
	left join (select customerID,apiKey,secretKeyID,zi.proxy
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 1 and locked = 1 and deleteDate is null group by customerID)) as binanceApps on c.id = binanceApps.customerID 
	left join (select customerID,apiKey,secretKeyID,zi.proxy 
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 2 and deleteDate is null group by customerID)) as coinbaseApps on c.id = coinbaseApps.customerID 

	select cc.*, et.contractAddress, et.decimals 
	from dbo.customerCoinCode cc
	inner join @customerSubject s on cc.customerID = s.customerID
	left outer join etherToken et on cc.coinCode = et.coinCode 

	select 
		w.[id]
		,w.[customerID]
		,w.[typeID]
		,w.[name]
		,w.[investAPR]
		,w.[autoInvest]
		,w.[autoInvestStartDate]
		,w.[lastBlock]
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
		,app.recreateInterval 
	from customerAccount w 
		inner join @customerSubject s on w.customerID = s.customerID 
		inner join vCustomerApp app on app.groupID = w.appGroupID 
	where w.deleteDate is null
	and app.deleteDate is null
GO
ALTER proc [dbo].[spGetCustomerApps]
@customerID int
as
	select 
		a.[id]
		,a.[customerID]
		,a.groupID 
		,a.recreateInterval
		,a.[name]
		,[exchangeID]
		,[apiKey]
		,a.[secretKeyID]
		,[signerKeyID]
		,[bankID]
		,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
		,[plaidID]
		,cardExternalID 
		,[proxyID]
		,[createDate]
		,a.[deleteDate]
		,a.[updateDate]
		,[updateBy]
		,[locked]
		,'profileCount' = (select count(*) from destinationProfile where deleteDate is null and customerID = @customerID and  withdrawAppID = a.id)
		,'accountCount' = (select count(*) from customerAccount where deleteDate is null and customerID = @customerID and  groupID = a.groupID)
		,'depositCount' = (select count(*) from depositSchedule where deleteDate is null and customerID = @customerID and  (fromGroupAppID = a.groupID or toGroupAppID = a.groupID))
		,autoReplinish 
		,archiveDate 
		
		,investTypeID
		,investAccountID
		,investAccessKey
		,investSecretKeyID
		,investUsername
		,investPassword

	from customerApp  a
	where a.deleteDate is null
	and a.customerID = @customerID
GO
ALTER proc [dbo].[spSaveCustomerApp]
@id int,
@customerID int,
@groupID int,
@recreateInterval tinyint = null,
@name nvarchar(100) = null,
@exchangeID int = null,
@apiKey nvarchar(600) = null,
@secretKeyID nvarchar(500) = null,
@signerKeyID nvarchar(500)= null,
@bankID nvarchar(100) = null,
@bankName nvarchar(50) = null,
@plaidID int = null,
@cardExternalID nvarchar(50) = null,
@autoreplenish bit = null,
@proxyID int = null,
@locked bit = null,
@updateBy int = NULL,
@investTypeID INT = NULL,
@investAccountID NVARCHAR(100) = NULL,
@investAccessKey NVARCHAR(200) = NULL,
@investSecretKeyID NVARCHAR(500) = NULL,
@investUsername NVARCHAR(50) = NULL,
@investPassword NVARCHAR(50) = NULL,
@archiveDate datetime = null

as

if @customerID <= 0
begin
	if exists(select 1 from destinationProfile where deleteDate is null and  withdrawAppID = @id)
		THROW 50000,'Profile exists from selected app',1
	else if exists(select 1 from customerAccount ac inner join customerApp ap on ap.groupID = ac.appGroupID where ac.deleteDate is null and groupID = @groupID)
		THROW 50000,'Account exists from selected app',1 
	else if exists(select 1 from depositSchedule where deleteDate is null and  (fromGroupAppID = @groupID or toGroupAppID = @groupID))
		THROW 50000,'Recurring Deposit exists from selected app',1

	update customerApp set 
		deleteDate = getdate(), updateBy = @updateBy
	where groupID = @groupID 
	and deleteDate is null
end
else if @id <= 0
begin
	if exists(select 1 from customerApp 
						where customerID= @customerID 
						and deleteDate is null 
						and isnull(apiKey,'') = isnull(@apiKey,'') 
						and isnull(bankID,'') = isnull(@bankID,'') 
						and isnull(bankName,'') = isnull(@bankName,'') 
						and isnull(plaidID,0) = isnull(@plaidID,0))
	begin
		RAISERROR ('Account already exists', 16, 1)
		return -1
	end		

	insert into customerAppGroup (customerID)
	select @customerID
	select @groupID = SCOPE_IDENTITY()

	insert into customerApp (
		customerID,
		name,
		exchangeID,
		apiKey,
		secretKeyID,
		signerKeyID,
		bankID,
		bankName,
		plaidID,
		cardExternalID, 
		autoReplinish, 
		proxyID,
		locked,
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
		recreateInterval 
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
		@plaidID, 
		@cardExternalID,
		@autoreplenish, 
		@proxyID,
		@locked,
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
		@recreateInterval 
		
	select @id = SCOPE_IDENTITY()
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
		plaidID = isnull(@plaidID,plaidID), 
		cardExternalID = isnull(@cardExternalID,cardExternalID),
		autoReplinish = isnull(@autoreplenish,autoReplinish),
		proxyID = isnull(@proxyID,proxyID),
		investTypeID = ISNULL(@investTypeID,investTypeID),
		investAccountID = ISNULL(@investAccountID,investAccountID),
		investAccessKey = ISNULL(@investAccessKey,investAccessKey),
		investSecretKeyID = ISNULL(@investSecretKeyID,investSecretKeyID),
		investUsername = ISNULL(@investUsername,investUsername),
		investPassword = ISNULL(@investPassword,investPassword),
		recreateInterval = isnull(@recreateInterval,recreateInterval),		
		archiveDate = ISNULL (@archiveDate,archiveDate),
		updateDate = getdate(),
		updateBy = @updateBy
	where id = @id
end

select 'id' = @id
GO