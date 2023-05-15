ALTER PROCEDURE [dbo].[spSaveBBCoinBook] @id BIGINT
   ,@customerID INT = NULL
   ,@createDate DATETIME = NULL
   ,@opCode TINYINT = NULL
   ,@coinCode NVARCHAR(20) = NULL
   ,@address NVARCHAR(50) = NULL
   ,@amount DECIMAL(38, 18) = NULL
   ,@taskID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@confirmStatus TINYINT = 1
   ,@parentTransactionID INT = NULL
   ,@opTxId NVARCHAR(300) = NULL
AS
BEGIN
	if @id <= 0 and exists(select top 1 1 from bbCoinBook where @customerID =customerID and @opCode=opCode and @txid=txID)
		select @id=id from bbCoinBook where @customerID =customerID and @opCode=opCode and @txid=txID
    IF @id <= 0
    BEGIN
        INSERT INTO dbo.bbCoinBook (customerID, createDate, opCode, coinCode, [address], amount, taskID, txID, updateDate, confirmStatus, parentTransactionID, opTxId)
        SELECT @customerID
           ,ISNULL(@createDate, GETDATE())
           ,@opCode
           ,@coinCode
           ,@address
           ,@amount
           ,@taskID
           ,@txID
           ,GETDATE()
           ,@confirmStatus
           ,@parentTransactionID
           ,@opTxId;
        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN
        UPDATE dbo.bbCoinBook
        SET confirmStatus = ISNULL(@confirmStatus, confirmStatus)
           ,opTxId = ISNULL(@opTxId, opTxId)
        WHERE id = @id;
    END;

    SELECT @id id;
END;
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='inactiveDate')
	alter table customer add inactiveDate datetime null
GO
create or alter proc spGetInactiveCustomers
as
-- mark customers were inactive and having last logged in users less than 6 months ago as active again
	--update customer
 --   set inactiveDate = null
 --   from (select customerID,max(dt) lastVisit from userCustomerVisit where dt is not null group by customerID) v
 --   where customer.deleteDate is null and customer.inactiveDate is not null and customer.id=v.customerID and dateadd(mm,-6,getdate()) <v.lastVisit
-- mark customers were active and having last logged in customers more then 6 months ago or even never logged in
    update customer
    set inactiveDate = getdate(), activeStatus = 2
    from (select customerID,max(dt) lastVisit from userCustomerVisit group by customerID) v
    where customer.deleteDate is null and customer.inactiveDate is null and customer.id=v.customerID and ((v.lastVisit is null and dateadd(mm,-6,getdate())<startDate) or dateadd(mm,-6,getdate()) >v.lastVisit)
-- return inactive customers
    select c.id,c.inactiveDate, v.lastVisit
    from customer c
    left join (select customerID,max(dt) lastVisit from userCustomerVisit where dt is not null group by customerID) v on c.id=v.customerID
    where c.deleteDate is null and c.inactiveDate is not null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('etherToken') and name='preserveWallet')
	alter table etherToken add preserveWallet nvarchar(128) null
GO
ALTER proc [dbo].[spGetCustomerCoinCode]
as
	select cc.coinCode, cc.network , et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.preserveWallet
	from dbo.customerCoinCode cc
	left outer join etherToken et on cc.coinCode = et.coinCode and cc.network = et.network 
	group by cc.coinCode, cc.network, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.preserveWallet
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

	select cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.preserveWallet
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
create or alter proc spGetUnusedApplicant
@customerID int
as

declare @userID int, @applicantID nvarchar(50)
select @userID = u.id, @applicantID = f.applicantID from customer c 
inner join users u on c.masterUserID =u.id
inner join kycField f on u.id=f.userID 
where c.id = @customerID

if @applicantID is not null and exists(select 1 from customer c where c.deleteDate is null and  c.id != @id and masterUserID = @userID)
	set @applicantID = null

select 'userID' = @userID, 'applicantID' = @applicantID
GO
