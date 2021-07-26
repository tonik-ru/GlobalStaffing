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
