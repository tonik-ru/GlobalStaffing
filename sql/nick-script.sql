if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='deleteDate')
	ALTER TABLE customer ADD deleteDate datetime NULL
GO
if not exists(select top 1 1 from sys.columns where name = 'gasWallet' and object_id=object_id('customer'))
	ALTER TABLE customer ADD gasWallet nvarchar(50) null, gasWalletPrivateKeyID nvarchar(500) null
GO
if not exists(select top 1 1 from sys.columns where name = 'exchangeProviderAppID' and object_id=object_id('customer'))
	alter table customer add exchangeProviderAppID int null
GO
if not exists(select top 1 1 from sys.columns where name = 'exchangeProviderAppID' and object_id=object_id('customerTransferRule'))
	alter table customerTransferRule add exchangeProviderAppID int null
GO
if  COL_LENGTH('nftMining.dbo.poolDeposits', 'minerShare') IS NULL
	ALTER TABLE nftMining.dbo.poolDeposits ADD minerShare DECIMAL(5, 2) NULL
GO
if  COL_LENGTH('nftMining.dbo.poolDeposits', 'ma7fiat') IS NULL
	ALTER TABLE nftMining.dbo.poolDeposits ADD ma7fiat money NULL
GO
if  COL_LENGTH('nftMining.dbo.poolDeposits', 'locationCost') IS NULL
	ALTER TABLE nftMining.dbo.poolDeposits ADD locationCost money NULL
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('customerAccountBalance') and name = 'balanceFiat')
begin
	EXEC sp_rename 'customerAccountBalance.balance',  'balanceFiat', 'COLUMN'; 
	alter table customerAccountBalance add balanceCoin decimal(38,18) null;
END
GO

if not exists(select top 1 1 from sys.tables where name='blockInfo')
	CREATE TABLE dbo.blockInfo(
		network nvarchar(20) NOT NULL,
		chain int NULL,
		blockNum bigint NOT NULL,
		blockHash nvarchar(128) NULL,
		blockDate datetime NOT NULL
		)  ON [PRIMARY]
GO
if not exists(select top 1 1 from sys.tables where name='investOfferTVL')
begin
	CREATE TABLE dbo.investOfferTVL
		(
		id int NOT NULL IDENTITY (1, 1),
		offerID int NULL,
		tvl decimal(18, 0) NULL,
		createDate datetime NULL
		)  ON [PRIMARY]

	ALTER TABLE dbo.investOffer ADD tvl3 decimal(18, 0) NULL, tvl30 decimal(18, 0) NULL

	ALTER TABLE dbo.investOfferTVL ADD CONSTRAINT PK_investOfferTVL PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
end
GO

if not exists(select top 1 1 from sys.tables where name='customerNftInvoiceRule')
begin
	CREATE TABLE dbo.customerNftInvoiceRule
		(
		id int NOT NULL IDENTITY (1, 1),
		customerID int,
		typeID int,
		locationID int NULL,
		sourceAccountID int,
		destinationAccountID int
		)  ON [PRIMARY]
	ALTER TABLE dbo.customerNftInvoiceRule ADD CONSTRAINT PK_customerNftInvoiceRule PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.customerNftInvoiceRule ADD CONSTRAINT FK_customerNftInvoiceRule_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.customerNftInvoiceRule ADD CONSTRAINT FK_customerNftInvoiceRule_customerAccount FOREIGN KEY (sourceAccountID) REFERENCES dbo.customerAccount (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.customerNftInvoiceRule ADD CONSTRAINT FK_customerNftInvoiceRule_customerAccount1 FOREIGN KEY (destinationAccountID) REFERENCES dbo.customerAccount (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 

	CREATE UNIQUE NONCLUSTERED INDEX IX_customerNftInvoiceRule ON dbo.customerNftInvoiceRule (customerID,typeID,locationID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
end
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='intermediateWallet')
	ALTER TABLE customerApp ADD intermediateWallet nvarchar(100) null, intermediatePKID nvarchar(500) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name = 'incomingGasWallet')
	ALTER TABLE customer ADD incomingGasWallet nvarchar(100) null, incomingGasWalletPKID nvarchar(500) null
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNft') and name = 'locHostingCost')
begin
	ALTER TABLE dbo.customerNft drop column locationCost
	ALTER TABLE dbo.customerNft add locHostingCost decimal(10, 5) NULL, locOnsiteCost decimal(10, 5) NULL, locRemoteCost decimal(10, 5) NULL, locAdminCost decimal(10, 5) NULL
	ALTER TABLE dbo.customerNft add locationCost AS isnull(locHostingCost,0) + isnull(locOnsiteCost,0) + isnull(locRemoteCost,0) + isnull(locAdminCost,0)

	CREATE TABLE dbo.customerNftInvoice
		(
		id int NOT NULL IDENTITY (1, 1),
		clientID int NULL,
		managerID int NULL,
		locationID int NULL,
		nftID int NULL,
		typeID int NULL,
		memo nvarchar(MAX) NULL,
		deleteDate datetime NULL,
		createDate datetime NULL,
		approveDate datetime NULL,
		approveBy int NULL,
		payoutInvoiceID int NULL,
		startDate datetime NULL,
		endDate datetime NULL,
		distributionIDs varchar(max) null
		)  ON [PRIMARY]
		 TEXTIMAGE_ON [PRIMARY]
	ALTER TABLE dbo.customerNftInvoice ADD CONSTRAINT PK_Table_1 PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

	CREATE TABLE dbo.customerNftInvoiceItem
		(
		id int NOT NULL IDENTITY (1, 1),
		nftInvoiceID int NULL,
		description nvarchar(500) NULL,
		qty int NULL,
		note nvarchar(500) NULL,
		amountFiat money NULL,
		groupName nvarchar(100) NULL,
		startDate datetime NULL,
		endDate datetime NULL,
		indexValue decimal(12, 2) NULL,
		indexValue2 decimal(20, 4) NULL,
		indexValue3 decimal(20, 4) NULL,
		indexValue4 decimal(20, 4) NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.customerNftInvoiceItem ADD CONSTRAINT PK_Table_1_1 PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

end

if not exists(select top 1 1 from sys.columns where object_id=object_id('customView') and name = 'customerID')
	ALTER TABLE dbo.customView add customerID int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transferEvents') and name = 'blockHash')
	alter table transferEvents ADD blockHash nvarchar(128) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name = 'blockHash')
	alter table transactions ADD blockHash nvarchar(128) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='allowGasReplenish')
begin
	ALTER TABLE dbo.customer ADD allowGasReplenish bit NULL
	ALTER TABLE dbo.customer ADD CONSTRAINT DF_customer_allowGasReplenish DEFAULT 1 FOR allowGasReplenish
end
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='allowHotWallet')
begin
	ALTER TABLE dbo.customer ADD allowHotWallet bit NULL
	ALTER TABLE dbo.customer ADD allowReserve bit NULL
end
GO
if NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('customerNftAssetMissing')) 
begin
	CREATE TABLE dbo.customerNftAssetMissing
		(
		id int NOT NULL IDENTITY (1, 1),
		nftID int NULL,
		poolURL nvarchar(200) NULL,
		workerName nvarchar(50) NULL,
		createDate datetime NULL,
		deleteDate datetime NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.customerNftAssetMissing ADD CONSTRAINT PK_customerNftAssetMissing PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
end
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customernft') and name='grossFee')
	alter table customernft add grossFee decimal(5,2) null, grossWallet nvarchar(50) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customernft') and name='distributionCustomerID')
	alter table customernft add distributionCustomerID int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('users') and name='testingLevel')
	ALTER TABLE users ADD testingLevel tinyint NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('userCustomer') and name='allowAccounts')
	alter table userCustomer add allowAccounts bit null, allowTransferRules bit null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('userInvite') and name='allowAccounts')
	alter table userInvite add allowAccounts bit null, allowTransferRules bit null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='approveDate')
	ALTER TABLE dbo.customerApp ADD approveDate datetime NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='coldStorageApproveBy')
	ALTER TABLE dbo.customerApp ADD coldStorageApproveBy int NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='gasReplenishAppGroupID')
	alter table customerapp add gasReplenishAppGroupID int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerTransferRule') and name='approveDate')
	ALTER TABLE dbo.customerTransferRule ADD approveDate datetime NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApprovalRule') and name='ruleTypeID')
	alter table customerApprovalRule add ruleTypeID int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactionsApproval') and name='appID')
	alter table transactionsApproval add appID int null, transferRuleID int null, userNote nvarchar(200) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNft') and name='pauseDate')
	alter table customerNft add pauseDate datetime null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNftAsset') and name='soIDqty')
begin
	alter table customerNftAsset add soIDqty nvarchar(50) null
	alter table customerNftAsset add orderDate datetime null, deliveryDate datetime null
end
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('config') and name='defiSlippage')
	ALTER TABLE config ADD defiSlippage decimal null, defiRetries tinyint  null
GO
update config set defiSlippage=0.4, defiRetries=1
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('transferEvents') and name = 'customerID')
	ALTER TABLE transferEvents ADD customerID int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerClosing') and name='reason')
	alter table customerClosing add reason nvarchar(MAX) NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='notificationChatID')
	alter table customer add notificationChatID nvarchar(100) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerAddress') and name='tag')
	alter table customerAddress add tag nvarchar(50) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('ethertoken') and name='coldStorage')
	alter table ethertoken add coldStorage bit null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactionDetails') and name ='signStatus')
	ALTER TABLE transactionDetails ADD signStatus tinyint NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApp') and name ='coldStorageID')
	ALTER TABLE customerApp ADD coldStorageID nvarchar(50) NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customernftasset') and name='poID')
	ALTER TABle customernftasset add poID nvarchar(50) NULL,
		soID nvarchar(50) NULL,
		shipDate datetime NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='allowedFiatLoss')
	ALTER TABLE dbo.transactions ADD allowedFiatLoss money NULL, allowedRetries int NULL, maxAmountOverride bit NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerTransferRule') and name='isPause')
	alter table customerTransferRule add isPause bit NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerTransferRule') and name = 'frequencyID')
	ALTER TABLE dbo.customerTransferRule ADD frequencyID int NULL, lastRunDate datetime NULL
GO
--if not exists(select top 1 1 from globalStaffingAudit.sys.columns where object_id=object_id('AuditSQL') and name='placeTag')
--ALTER TABLE globalStaffingAudit.dbo.AuditSQL ADD placeTag nvarchar(max) NULL
--GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('config') and name='defiSpreadCollectAmount')
	ALTER TABLE config ADD defiSpreadCollectAmount money null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerClosing') and name='LastError')
	ALTER TABLE customerClosing ADD LastError nvarchar(128) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('spreadbook') and name='reserveID')
	alter table spreadbook add reserveID int null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactionDetails') and name='allowDecrease')
	ALTER TABLE transactionDetails ADD allowDecrease bit null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('config') and name= 'systemExchangeID')
	alter table config ADD systemExchangeID int null
GO
if not exists (select * from transactionType where id=13)
	insert transactionType(id,name) select 13,'Account Closing'
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='allowedSlippage')
	ALTER TABLE transactions ADD allowedSlippage decimal(3,1) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNFTasset') and name='algorithm')
	ALTER TABLE customerNFTasset ADD algorithm nvarchar(20) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('destinationProfile') and name='destinationWalletOriginID')
	alter table destinationProfile add destinationWalletOriginID int NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('payoutInvoiceItem') and name='startDate')
	ALTER TABLE payoutInvoiceItem ADD startDate datetime null, endDate datetime null, indexValue int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('payoutInvoiceItem') and name='indexValue2')
	ALTER TABLE payoutInvoiceItem ADD indexValue2 decimal(20,4) null,indexValue3 decimal(20,4) null,indexValue4 decimal(20,4) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='inactiveDate')
	alter table customer add inactiveDate datetime null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('etherToken') and name='preserveWallet')
	alter table etherToken add preserveWallet nvarchar(128) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('destinationProfile') and name='destinationTransactionNote')
	alter table destinationProfile add destinationTransactionNote nvarchar(200) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('config') and name='fiatCheckLastID')
	ALTER TABLE config ADD fiatCheckLastID int null
GO

IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('consolidationTransaction') AND c.name='destinationProfileId')
	ALTER TABLE dbo.consolidationTransaction ADD destinationProfileId INT NULL
GO

IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('customerReserveRule') AND c.name='source')
	ALTER TABLE dbo.customerReserveRule ADD source INT NULL
GO

IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('customerReserveRule') AND c.name='destinationProfileId')
	ALTER TABLE dbo.customerReserveRule ADD destinationProfileId INT NULL
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('spreadBook') and name='currentStatus')
	ALTER TABLE dbo.spreadBook ADD 	currentStatus int NULL, statusDate datetime NULL
GO
IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('spreadBook') AND c.name='bbBookId')
	ALTER TABLE dbo.spreadBook ADD bbBookId INT NULL,withdrawTaskId INT NULL
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='notVisible')
	ALTER TABLE dbo.transactions ADD notVisible bit NULL
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('bbCoinBook') and name='requestID')
    ALTER TABLE bbCoinBook ADD requestID nvarchar(300)
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('theme') and name='recaptchaServer')
	alter table theme add recaptchaServer nvarchar(50) null, recaptchaClient nvarchar(50) null
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNftAsset') and name='unitCost')
	alter table customerNftAsset add unitCost money NULL, purchaseDate datetime null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNftAsset') and name='unitCostFinal')
	alter table customerNftAsset add unitCostFinal money NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNftAsset') and name='purchasePO')
	ALTER TABLE customerNftAsset ADD purchasePO nvarchar(50) NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNftAsset') and name='errorID')
	alter table customernftasset add errorID int null, stageID int null, managementID nvarchar(50) null
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('customerReserveWallet') and name='defi')
	ALTER TABLE customerReserveWallet ADD defi tinyint null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('intermediateTransaction') and name='intermediateWallet')
	ALTER TABLE intermediateTransaction ADD intermediateWallet nvarchar(50) null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('theme') and name='serviceAppGroupID')
	alter table theme add serviceAppGroupID int null, feeServiceAppGroupID int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('etherToken') and name='exclude')
	alter table etherToken add exclude bit null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='estimateCoinAmount')
	ALTER TABLE transactions ADD estimateCoinAmount decimal(38,18) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('destinationProfile') and name='bankAccountNum')
begin
	alter table destinationProfile add 	[bankFirstName] [nvarchar](50) NULL,
		[bankLastName] [nvarchar](50) NULL,
		[bankAccountNum] [nvarchar](50) NULL,
		[bankRoutingNum] [nvarchar](50) NULL,
		[bankAccountType] [tinyint] NULL

	alter table customerAddress drop column bankCompanyType,bankAccountType,bankCurrency,bankFirstName,bankLastName,bankAccountNum,bankRoutingNum,bankSwiftBic,bankCountry

end
go

if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name = 'investID')
begin
	alter table transactions add investID int null

	CREATE TABLE [dbo].[invest](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[customerID] [int] NOT NULL,
		[providerID] [int] NOT NULL,
		[poolID] [int] NULL,
		[providerAccountID] [nvarchar](256) NULL,
		[createDate] [datetime] NULL,
		[createBy] [int] NULL,
		[status] [int] NOT NULL,
	 CONSTRAINT [PK_invest] PRIMARY KEY CLUSTERED 
	([id] ASC )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]) ON [PRIMARY]

	CREATE TABLE [dbo].[investBalance](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[investID] [int] NOT NULL,
		[principalBalanceCoin] [decimal](38, 18) NULL,
		[principalBalanceFiat] [money] NULL,
		[principalRunningBalanceCoin] [decimal](38, 18) NULL,
		[principalRunningBalanceFiat] [money] NULL,
		[earnBalanceCoin] [decimal](38, 18) NULL,
		[earnBalanceFiat] [money] NULL,
		[createDate] [datetime] NULL,
	 CONSTRAINT [PK_investBalance] PRIMARY KEY CLUSTERED 
	([id] ASC )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY] ) ON [PRIMARY]

	CREATE TABLE [dbo].[investOffer](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[providerID] [int] NOT NULL,
		[poolKey] [nvarchar](100) NOT NULL,
		[name] [nvarchar](20) NULL,
		[protocol] [nvarchar](20) NULL,
		[feeLevel] [decimal](8, 3) NULL,
		[tvl] [decimal](18, 0) NULL,
		[apy] [decimal](8, 3) NULL,
		[rewardAPY] [decimal](8, 3) NULL,
		[vol1] [decimal](18, 0) NULL,
		[vol30] [decimal](18, 0) NULL,
		[createDate] [datetime] NULL,
		[deleteDate] [datetime] NULL,
	 CONSTRAINT [PK_investOffer] PRIMARY KEY CLUSTERED 
	([id] ASC) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]) ON [PRIMARY]

	CREATE TABLE [dbo].[investPosition](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[investID] [int] NOT NULL,
		[coinCode] [nvarchar](20) NOT NULL,
		[network] [nvarchar](10) NOT NULL,
		[balance] [decimal](38, 18) NULL,
		[earned] [decimal](38, 18) NULL,
		[updateDate] [datetime] NULL,
	 CONSTRAINT [PK_investPosition] PRIMARY KEY CLUSTERED 
	([id] ASC )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]) ON [PRIMARY]

	CREATE TABLE [dbo].[investProvider](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[name] [nvarchar](50) NULL,
	 CONSTRAINT [PK_investProvider] PRIMARY KEY CLUSTERED 
	([id] ASC )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]) ON [PRIMARY]


	ALTER TABLE [dbo].[invest]  WITH CHECK ADD  CONSTRAINT [FK_invest_customer] FOREIGN KEY([customerID]) REFERENCES [dbo].[customer] ([id])
	ALTER TABLE [dbo].[invest]  WITH CHECK ADD  CONSTRAINT [FK_invest_investProvider] FOREIGN KEY([providerID]) REFERENCES [dbo].[investProvider] ([id])
	ALTER TABLE [dbo].[invest]  WITH CHECK ADD  CONSTRAINT [FK_invest_users] FOREIGN KEY([createBy]) REFERENCES [dbo].[users] ([id])
	ALTER TABLE [dbo].[investBalance]  WITH CHECK ADD  CONSTRAINT [FK_investBalance_invest] FOREIGN KEY([investID]) REFERENCES [dbo].[invest] ([id])
	ALTER TABLE [dbo].[investOffer]  WITH CHECK ADD  CONSTRAINT [FK_investOffer_investProvider] FOREIGN KEY([providerID]) REFERENCES [dbo].[investProvider] ([id])
	ALTER TABLE [dbo].[investPosition]  WITH CHECK ADD  CONSTRAINT [FK_investPosition_invest] FOREIGN KEY([investID]) REFERENCES [dbo].[invest] ([id])
	ALTER TABLE dbo.transactions ADD CONSTRAINT FK_transactions_invest FOREIGN KEY (investID) REFERENCES dbo.invest (id)
end
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name = 'offerID')
begin
	EXEC sp_rename 'invest.poolID',  'offerID', 'COLUMN'; 

	CREATE TABLE [dbo].[investBook](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[dt] [datetime] NULL,
		[investID] [int] NOT NULL,
		[transactionID] [int] NOT NULL,
		[direction] [tinyint] NOT NULL,
		[coinCode] [nvarchar](20) NOT NULL,
		[network] [nvarchar](10) NOT NULL,
		[amount] [decimal](38, 18) NULL,
		[amountFiat] [money] NULL,
	 CONSTRAINT [PK_investBook] PRIMARY KEY CLUSTERED 
	([id] ASC )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]) ON [PRIMARY]

	ALTER TABLE dbo.invest ADD CONSTRAINT FK_invest_investOffer FOREIGN KEY (offerID) REFERENCES dbo.investOffer (id)
	ALTER TABLE [dbo].[investBook]  WITH CHECK ADD  CONSTRAINT [FK_investBook_invest] FOREIGN KEY([investID]) REFERENCES [dbo].[invest] ([id])
end
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('investOffer') and name = 'network')
begin
	EXEC sp_rename 'investOffer.feeLevel',  'feeTier', 'COLUMN'; 
	ALTER TABLE dbo.investOffer ADD network nvarchar(20) NULL;

	insert investProvider (name) select 'Uniswap';
end
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('investOffer') and name = 'coinCode1')
	ALTER TABLE investOffer ADD coinCode1 nvarchar(10) null, coinCode2 nvarchar(10) null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name='transactionID')
	ALTER TABLE invest ADD transactionID int null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name='expectedTx')
	ALTER TABLE invest ADD expectedTx int null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('investBalance') and name='deposits')
	ALTER TABLE investBalance ADD deposits decimal(38,18) null, withdrawals decimal(38,18) null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name = 'appID')
	alter table invest ADD appID int null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('investBalance') and name='depositsFiat')
	ALTER TABLE investBalance ADD depositsFiat money null, withdrawalsFiat money null
GO

if NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('customView')) 
begin
	CREATE TABLE dbo.customView
		(
		id int NOT NULL IDENTITY (1, 1),
		name nvarchar(50) NULL,
		userID int NULL,
		viewType int NULL,
		viewData xml NULL,
		createDate datetime NULL,
		deleteDate datetime NULL
		)  ON [PRIMARY]
		 TEXTIMAGE_ON [PRIMARY]
	ALTER TABLE dbo.customView ADD CONSTRAINT PK_customView PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.customView ADD CONSTRAINT FK_customView_users FOREIGN KEY (userID) REFERENCES dbo.users (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end

if not exists(select top 1 1 from sys.columns where object_id=object_id('customerApp') and name='coldStorageData')
begin

	CREATE TABLE dbo.customerAppMpcAdmins
		(
		id int NOT NULL IDENTITY (1, 1),
		userID int NULL,
		publicKey nvarchar(1000) NULL,
		active bit NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.customerAppMpcAdmins ADD CONSTRAINT PK_customerAppMpcAdmins PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.customerApp ADD coldStorageData nvarchar(1000) NULL

	CREATE TABLE dbo.transactionsRecovery
		(
		id int NOT NULL IDENTITY (1, 1),
		appID int NULL,
		transactionID int NULL,
		createDate datetime NULL,
		createBy int NULL,
		admin1userID int NULL,
		admin2userID int NULL,
		admin1result nvarchar(MAX) NULL,
		admin1CompleteDate datetime NULL,
		admin2CompleteDate datetime NULL
		)  ON [PRIMARY]
		 TEXTIMAGE_ON [PRIMARY]

	ALTER TABLE dbo.transactionsRecovery ADD CONSTRAINT PK_transactionsRecovery PRIMARY KEY CLUSTERED  (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.transactionsRecovery ADD CONSTRAINT FK_transactionsRecovery_customerApp FOREIGN KEY (appID) REFERENCES dbo.customerApp (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.transactionsRecovery ADD CONSTRAINT FK_transactionsRecovery_transactions FOREIGN KEY (transactionID) REFERENCES dbo.transactions (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end
go

if  NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('controlCommands')) 
	create table controlCommands(
		id int  IDENTITY(1,1) NOT NULL,
		command nvarchar(300) not null
		)
GO

if not exists (select top 1 1 from sys.columns where object_id=object_id('config') and name='SpreadCollectAmount')
begin
	EXECUTE sp_rename N'dbo.config.defiSpreadCollectAmount', N'spreadCollectAmount', 'COLUMN' 
	alter table config ADD spreadCollectAmountUSDC money null ,
						   spreadCollectAmountUSDT money null,
						   spreadCollectAmountDOGE money null,
						   spreadCollectAmountLTC money null,
						   spreadCollectAmountETH money null,
						   spreadCollectAmountBTC money null,
						   spreadCollectAmountETC money null,
						   spreadCollectAmountZIL money null
end
GO

if NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('archiveTransactions')) 
	create table archiveTransactions (
		transactionID int,
		customerAppID int,
		blockNum bigint,
		constraint FK_archiveTransactions_Transactions foreign key (transactionID) references transactions(id),
		constraint FK_archiveTransactions_CustomerApp foreign key (customerAppID) references customerApp(id),
		constraint PK_archiveTransactions primary key (transactionID)
	)
GO

if NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('customerAccountBankBalanceHistory')) 
	CREATE TABLE [dbo].[customerAccountBankBalanceHistory](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[customerID] int NOT NULL,
		[accountID] [int] NOT NULL,
		[createDate] [datetime] NOT NULL,
		[stamp] [datetime] NOT NULL,
		[amountFiat] [money] NOT NULL,
		[amountCoin] [decimal](38, 18) NOT NULL,
		[currency] [nvarchar](10) NOT NULL,
		CONSTRAINT [PK_customerAccountBankBalanceHistory] PRIMARY KEY CLUSTERED  ([id] ASC ) WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, FILLFACTOR = 85, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF),
		CONSTRAINT [FK_customerAccountBankBalanceHistory_customerAccount] FOREIGN KEY([accountID]) REFERENCES [dbo].[customerAccount] ([id])
	) ON [PRIMARY]
GO

IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='finalizationTransactions')
BEGIN
	ALTER TABLE dbo.customerReserveWallet ALTER COLUMN address NVARCHAR(100) NULL
	ALTER TABLE dbo.transactions ALTER COLUMN fromWallet NVARCHAR(100) NULL
	ALTER TABLE dbo.transferEvents ALTER COLUMN fromAddress NVARCHAR(100) NULL

CREATE TABLE [dbo].[finalizationTransactions](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[parentTransactionId] [INT] NOT NULL,
	[status] [TINYINT] NOT NULL,
	[txId] [NVARCHAR](128) NOT NULL,
	[coinCode] [NVARCHAR](10) NOT NULL,
	[network] [NVARCHAR](20) NOT NULL,
	[finalizationTxId] [NVARCHAR](128) NULL,
	[finalizationRawTx] [NVARCHAR](1024) NULL,
	[createDate] [DATETIME] NOT NULL,
	[updateDate] [DATETIME] NULL,
 CONSTRAINT [PK_finalizationTransactions] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[finalizationTransactions] ADD  CONSTRAINT [DF_finalizationTransactions_status]  DEFAULT ((0)) FOR [status]

END
GO

IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='userCredential')
begin
	CREATE TABLE [dbo].[userCredential](
		[id] [NVARCHAR](128) NOT NULL,
		[userId] [INT] NOT NULL,
		[name] [NVARCHAR](50) NOT NULL, 
		[userHandle] [NVARCHAR](128) NOT NULL,
		[rawDescriptor] [NVARCHAR](512) NOT NULL,
		[signatureCounter] [INT] NOT NULL,
		[publicKey] [NVARCHAR](512) NULL,
		[credType] [NVARCHAR](64) NULL,
		[regDate] [DATETIME] NOT NULL,
		[aaGuid] [NVARCHAR](64) NULL,
	 CONSTRAINT [PK_userCredentials] PRIMARY KEY CLUSTERED 
	(
		[id] ASC
	)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
	) ON [PRIMARY]

	ALTER TABLE [dbo].[userCredential] ADD  CONSTRAINT [DF_userCredential_signatureCounter]  DEFAULT ((0)) FOR [signatureCounter]
END 
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('userCredential') and name='name')
Begin
	alter table userCredential add name nvarchar(50) null
	ALTER TABLE dbo.userCredential ADD CONSTRAINT FK_userCredential_users FOREIGN KEY (userId) REFERENCES dbo.users (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('userCredential') and name='lastUsed')
	alter table usercredential add lastUsed datetime null


IF NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('customerNftPendingBalance'))
begin
	CREATE TABLE dbo.customerNftPendingBalance
	(
	id int NOT NULL IDENTITY (1, 1),
	nftID int NULL,
	updateDate datetime NULL,
	coinCode nvarchar(20) NULL,
	balance decimal(38, 18) NULL
	)  ON [PRIMARY]
	ALTER TABLE dbo.customerNftPendingBalance ADD CONSTRAINT PK_customerNftPendingBalance PRIMARY KEY CLUSTERED  (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.customerNftPendingBalance ADD CONSTRAINT FK_customerNftPendingBalance_customerNft FOREIGN KEY (nftID) REFERENCES dbo.customerNft (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 	

	CREATE NONCLUSTERED INDEX IX_customerNftPendingBalance ON dbo.customerNftPendingBalance (nftID,coinCode) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
end
GO

if not exists(select top 1 1 from sys.tables where name = 'consolidationLosses')
	create table consolidationLosses (
		id int IDENTITY(1,1) primary key,
		dt datetime not null,
		consolidationID int null,
		transactionID int null,
		reserveID int not null,
		lossAmount money not null,
		bbBookID int null,
		considered bit not null DEFAULT(0)
		)
go

IF NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('reservePoolSettlementV2'))
BEGIN
	CREATE TABLE [dbo].[reservePoolSettlementV2](
		[id] [INT] IDENTITY(1,1) NOT NULL,
		[reserveId] [INT] NOT NULL,
		[isIncome] [BIT] NOT NULL,
		[date] [DATETIME] NOT NULL,
		[documentTypeId] [INT] NOT NULL,
		[documentId] [INT] NULL,
		[tokenId] [INT] NOT NULL,
		[amountCoin] [DECIMAL](38, 18) NOT NULL,
		[amountFiat] [MONEY] NOT NULL,
		[feeAmountFiat] [MONEY] NOT NULL,
		[direction] [SMALLINT] NOT NULL,
	 CONSTRAINT [PK_reservePoolSettlementV2] PRIMARY KEY CLUSTERED 
	(
		[id] ASC
	)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
	) ON [PRIMARY]
	ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_isIncome]  DEFAULT ((0)) FOR [isIncome]
	ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_amountCoin]  DEFAULT ((0)) FOR [amountCoin]
	ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_amountFiat]  DEFAULT ((0)) FOR [amountFiat]
	ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_feeAmountFiat]  DEFAULT ((0)) FOR [feeAmountFiat]
END
GO 

if not exists (select top 1 1 from sys.tables where name='spreadBook')
begin
	CREATE TABLE dbo.spreadBook
		(
		id int NOT NULL IDENTITY (1, 1),
		createDate datetime NOT NULL,
		entryType smallint NOT NULL,
		transactionID int NULL,
		coinCode nvarchar(20) NOT NULL,
		coinAmount decimal(38, 18) NOT NULL,
		fiatAmount money NOT NULL,
		exchangeAccountID int NULL,
		exchangeTaskID int NULL,
		themeID int NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.spreadBook ADD CONSTRAINT DF_spreadBook_createDate DEFAULT getdate() FOR createDate
	ALTER TABLE dbo.spreadBook ADD CONSTRAINT PK_spreadBook PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.spreadBook ADD CONSTRAINT FK_spreadBook_transactions FOREIGN KEY (transactionID) REFERENCES dbo.transactions (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end
go

IF NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('customerTransferRule'))
begin
	CREATE TABLE dbo.customerTransferRule
		(
		id int NOT NULL IDENTITY (1, 1),
		typeID smallint not null,
		appGroupID int NOT NULL,
		customerID int NULL,
		minBalanceFiat money NULL,
		maxBalanceFiat money NULL,
		transferAmountFiat money NULL,
		fundAppGroupID int NULL,
		invoiceLine nvarchar(200) NULL,
		createDate datetime NULL,
		createBy int NULL,
		updateDate datetime NULL,
		updateBy int NULL,
		deleteDate datetime NULL,
		lastCheckDate datetime NULL,
		versionStamp timestamp NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.customerTransferRule ADD CONSTRAINT PK_customerTransferRule PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	CREATE NONCLUSTERED INDEX IX_customerTransferRuleGroupID ON dbo.customerTransferRule (appGroupID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	CREATE NONCLUSTERED INDEX IX_customerTransferRuleCustomerID ON dbo.customerTransferRule (customerID, deleteDate) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.customerTransferRule ADD CONSTRAINT FK_customerTransferRule_customerAppGroup FOREIGN KEY (fundAppGroupID) REFERENCES dbo.customerAppGroup (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.customerTransferRule ADD CONSTRAINT FK_customerTransferRule_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.customerTransferRule ADD CONSTRAINT FK_customerTransferRule_customerAppGroup1 FOREIGN KEY (appGroupID) REFERENCES dbo.customerAppGroup (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end
GO
IF EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('customerTransferRule')) and NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('customerTransferRule') AND c.name='typeID')
begin
	ALTER TABLE dbo.customerTransferRule ADD typeID smallint NULL
end
GO
if not exists (select top 1 1 from sys.tables where name='customerTransferRuleTarget')
begin
CREATE TABLE dbo.customerTransferRuleTarget
	(
	id int NOT NULL IDENTITY (1, 1),
	ruleID int not NULL,
	appGroupID int NULL,
	profileID int NULL,
	percentage smallint not NULL
	)  ON [PRIMARY]
ALTER TABLE dbo.customerTransferRuleTarget ADD CONSTRAINT PK_customerTransferRuleTarget PRIMARY KEY CLUSTERED  (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
ALTER TABLE dbo.customerTransferRuleTarget ADD CONSTRAINT FK_customerTransferRuleTarget_customerTransferRule FOREIGN KEY (ruleID) REFERENCES dbo.customerTransferRule (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
ALTER TABLE dbo.customerTransferRuleTarget ADD CONSTRAINT FK_customerTransferRuleTarget_destinationProfile FOREIGN KEY (profileID) REFERENCES dbo.destinationProfile (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
ALTER TABLE dbo.customerTransferRuleTarget ADD CONSTRAINT FK_customerTransferRuleTarget_customerAppGroup FOREIGN KEY (appGroupID ) REFERENCES dbo.customerAppGroup (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 

END
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customerTransferRuleTarget') and name='deleteDate')
	ALTER TABLE customerTransferRuleTarget ADD deleteDate datetime null
GO

if not exists (select top 1 1 from sys.tables where name='announcement')
begin
	CREATE TABLE dbo.announcement
		(
		id int NOT NULL IDENTITY (1, 1),
		title nvarchar(200) NULL,
		text nvarchar(MAX) NULL,
		announceDate datetime NULL,
		expireDate datetime NULL,
		onePerUser bit NULL,
		applyToAllCustomers bit NULL
		)  ON [PRIMARY]
		 TEXTIMAGE_ON [PRIMARY]

	ALTER TABLE dbo.announcement ADD CONSTRAINT PK_announcement PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

	CREATE TABLE dbo.announcementCustomer
		(
		announceID int NOT NULL,
		customerID int NOT NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT PK_announcementCustomer PRIMARY KEY CLUSTERED (announceID,customerID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT FK_announcementCustomer_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT FK_announcementCustomer_announcement FOREIGN KEY (announceID) REFERENCES dbo.announcement (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 

	CREATE TABLE dbo.announcementUser
		(
		userID int NOT NULL,
		announceID int NOT NULL,
		customerID int NOT NULL,
		viewDate datetime NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT PK_announcementUser PRIMARY KEY CLUSTERED (userID,announceID,customerID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_announcement FOREIGN KEY (announceID) REFERENCES dbo.announcement (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_users FOREIGN KEY (userID) REFERENCES dbo.users (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end

if not exists (select top 1 1 from sys.tables where name='userCustomerVisit')
begin
	CREATE TABLE dbo.userCustomerVisit
		(
		userID int NOT NULL,
		dt datetime NOT NULL,
		customerID int NOT NULL
		)  ON [PRIMARY]

	ALTER TABLE dbo.userCustomerVisit ADD CONSTRAINT PK_userCustomerVisit PRIMARY KEY CLUSTERED (userID,dt,customerID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.userCustomerVisit ADD CONSTRAINT FK_userCustomerVisit_users FOREIGN KEY (userID) REFERENCES dbo.users (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.userCustomerVisit ADD CONSTRAINT FK_userCustomerVisit_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end

IF NOT EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('merchantTransaction') AND c.name='walletOrderId')
	ALTER TABLE dbo.merchantTransaction ADD walletOrderId NVARCHAR(100)
GO

if not exists(select top 1 1 from sys.tables where name='transferEvents')
	create table transferEvents(
		id bigint identity(1,1) primary key,
		amount decimal(38,0) not null,
        blockDate datetime not null,
        blockNum bigint not null,
        coinCode nvarchar(20) not null,
        network nvarchar(10) not null,
        fromAddress nvarchar(50) not null,
        gasLimit bigint not null,
        gasPrice bigint not null,
        nonce bigint null,
        rawTx nvarchar(max) null,
        toAddress nvarchar(max) not null,
        txID nvarchar(300) not null
	)
go
if not exists (select top 1 1 from sys.tables where name='blockchainInfo')
	create table blockchainInfo(
		blockchain nvarchar(10),
		variant int null,
		lastBlock bigint not null
	)
go

IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='coinRate')
begin

CREATE TABLE [dbo].[coinRate](
	[baseAsset] [NVARCHAR](10) NOT NULL,
	[quoteAsset] [NVARCHAR](10) NOT NULL,
	[dt] [datetime] NOT NULL,
	[rate] [DECIMAL](38, 18) NOT NULL,
 CONSTRAINT [PK_coinRate_1] PRIMARY KEY CLUSTERED 
(
	[baseAsset] ASC,
	[quoteAsset] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

end
GO

IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='coinHistoryRate')
begin

CREATE TABLE [dbo].[coinHistoryRate](
	[baseAsset] [nvarchar](10) NOT NULL,
	[quoteAsset] [nvarchar](10) NOT NULL,
	[dt] [datetime] NOT NULL,
	[rate] [decimal](38, 18) NOT NULL,
 CONSTRAINT [PK_coinHistoryRate] PRIMARY KEY CLUSTERED 
(
	[baseAsset] ASC,
	[quoteAsset] ASC,
	[dt] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

end
GO

IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='customerClosing')
begin

CREATE TABLE [dbo].[customerClosing](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[createdByUserId] [INT] NULL,
	[customerId] [INT] NOT NULL,
	[dt] [DATETIME] NOT NULL,
	[gasStationBalanceFiat] [MONEY] NOT NULL,
	[gasStationTransactionId] [INT] NOT NULL,
	[closingFinishDt] [DATETIME] NULL,
	[estimatedWithdrawalFeeFiat] [MONEY] NOT NULL,
	[gasReplenishmentTransactionId] [INT] NULL,
	[confirmStatus] [INT] NOT NULL,
 CONSTRAINT [PK_customerClosing] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[customerClosing] ADD  CONSTRAINT [DF_customerClosing_gasStationBalanceFiat]  DEFAULT ((0)) FOR [gasStationBalanceFiat]
ALTER TABLE [dbo].[customerClosing] ADD  CONSTRAINT [DF_customerClosing_gasStationTransactionId]  DEFAULT ((0)) FOR [gasStationTransactionId]
ALTER TABLE [dbo].[customerClosing] ADD  CONSTRAINT [DF_customerClosing_estimatedWithdrawalFeeFiat]  DEFAULT ((0)) FOR [estimatedWithdrawalFeeFiat]


CREATE TABLE [dbo].[customerClosingDetails](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[customerClosingId] [INT] NOT NULL,
	[amountCoin] [DECIMAL](38, 18) NOT NULL,
	[amountFiat] [MONEY] NOT NULL,
	[withdrawalAddress] [NVARCHAR](128) NULL,
	[transactionId] [INT] NULL,
	[balanceAmountCoin] [DECIMAL](38, 18) NOT NULL,
	[balanceAmountFiat] [MONEY] NOT NULL,
	[customerAppId] [INT] NOT NULL,
 CONSTRAINT [PK_customerClosingDetails] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_amountCoint]  DEFAULT ((0)) FOR [amountCoin]
ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_amountFiat]  DEFAULT ((0)) FOR [amountFiat]
ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_balanceAmountCoin]  DEFAULT ((0)) FOR [balanceAmountCoin]
ALTER TABLE [dbo].[customerClosingDetails] ADD  CONSTRAINT [DF_customerClosingDetails_balanceAmountFiat]  DEFAULT ((0)) FOR [balanceAmountFiat]
ALTER TABLE [dbo].[customerClosingDetails]  WITH CHECK ADD  CONSTRAINT [FK_customerClosingDetails_customerClosing] FOREIGN KEY([customerClosingId])
REFERENCES [dbo].[customerClosing] ([id])
ALTER TABLE [dbo].[customerClosingDetails] CHECK CONSTRAINT [FK_customerClosingDetails_customerClosing]

END
GO

IF NOT EXISTS (SELECT * FROM sys.columns c where c.name='defiReserveID' AND c.object_id=OBJECT_ID('customer'))
	ALTER TABLE dbo.customer ADD defiReserveID int NULL
GO

IF NOT EXISTS (SELECT * FROM sys.columns c where c.name='exchangeId' AND c.object_id=OBJECT_ID('stateDurationCheckRule'))
	ALTER TABLE dbo.stateDurationCheckRule ADD exchangeId INT NULL
GO

if not exists(select top 1 1 from sys.columns where name = 'type' AND object_id = object_id ('announcement'))
	alter table announcement add type int null
GO

if not exists(select top 1 1 from sys.columns where name = 'allowMasterUsers' AND object_id = object_id ('userCustomer'))
	alter table userCustomer add allowMasterUsers bit null, allowMasterKYC bit null, allowMasterTransactions bit null
GO

if not exists(select top 1 1 from sys.columns where name = 'masterWyreApiKey' AND object_id = object_id ('theme'))
begin
	alter table theme add masterWyreApiKey nvarchar(300) null
	alter table theme add masterWyreApiSecret nvarchar(300) null
end
GO

if not exists(select top 1 1 from sys.columns where name = 'cloudFlareEmail' AND object_id = object_id ('theme'))
begin
	alter table theme add cloudFlareEmail nvarchar(50) null
	alter table theme add cloudFlareAPI nvarchar(100) null
	alter table theme add cloudFlareAccountID nvarchar(50) null
end
GO

if not exists(select top 1 1 from sys.columns where name = 'exchangeStateDate' AND object_id = object_id ('transactions'))
	alter table transactions add exchangeStateDate datetime null
GO
if not exists(select top 1 1 from sys.columns where name = 'masterCustomerID' AND object_id = object_id ('customerReserve'))
	alter table customerReserve add masterCustomerID int null
GO

if not exists(select top 1 1 from sys.columns where name = 'ethReplenishAddress' AND object_id = object_id ('theme'))
begin
	alter table intermediateProfile add themeID int null
	alter table theme add masterCustomerID int null

	alter table theme add ethReplenishAddress nvarchar(100) null
	alter table theme add ethReplenishKeyId nvarchar(300) null
	alter table theme add ethReplenishProfileId int null

	alter table theme add ethInterReplenishAddress nvarchar(100) null
	alter table theme add ethInterReplenishKeyId nvarchar(300) null
	alter table theme add ethInterReplenishProfileId int null

	alter table theme add trxReplenishAddress nvarchar(100) null
	alter table theme add trxReplenishKeyId nvarchar(300) null
	alter table theme add trxReplenishProfileId int null

	alter table theme add ethRefundReplenishAddress nvarchar(100) null
	alter table theme add ethRefundReplenishKeyId nvarchar(300) null
end
GO

if not exists(select top 1 1 from sys.columns where name = 'ethReplenishAddressReserve' AND object_id = object_id ('theme'))
begin
	alter table theme add ethReplenishAddressReserve nvarchar(100) null
	alter table theme add ethReplenishKeyIdReserve nvarchar(300) null
end
GO

if not exists(select top 1 1 from sys.columns where name = 'reserveReplenishProfileIDUSDC' AND object_id = object_id ('theme'))
begin
	alter table theme add reserveReplenishProfileIDETH int null
	alter table theme add reserveReplenishProfileIDUSDC int null
	alter table theme add reserveReplenishProfileIDUSDT int null
	alter table theme add reserveReplenishProfileIDBTC int null
	alter table theme add nftDistributionProfileID int null
end
go

if not exists(select top 1 1 from sys.columns where name = 'consolidationCustomerId' AND object_id = object_id ('theme'))
begin
	alter table theme add consolidationCustomerId int null
	alter table theme add consolidationProfileId int null
end
go

IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='stateDurationCheckRule')
BEGIN
CREATE TABLE [dbo].[stateDurationCheckRule](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[confirmStatus] [INT] NULL,
	[minExchangeState] [INT] NOT NULL,
	[maxExchangeState] [INT] NOT NULL,
	[tokenId] [INT] NULL,
	[maxStateDurationSeconds] [INT] NOT NULL,
	[isActive] [BIT] NOT NULL,
 CONSTRAINT [PK_stateDurationCheckRule] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[stateDurationCheckRule] ADD  CONSTRAINT [DF_stateDurationCheckRule_maxStateDurationSeconds]  DEFAULT ((0)) FOR [maxStateDurationSeconds]

ALTER TABLE [dbo].[stateDurationCheckRule] ADD  CONSTRAINT [DF_stateDurationCheckRule_isActive]  DEFAULT ((0)) FOR [isActive]
END
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='logIndex')
	ALTER TABLE transactions ADD logIndex int NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transferEvents') and name='logIndex')
	ALTER TABLE transferEvents ADD logIndex int NULL
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('customer') and name='feeExchangeSpread')
begin
	ALTER TABLE customer ADD feeExchangeSpread decimal(18, 4) NULL
	alter table customer add allowSystemExchange bit null

	ALTER TABLE dbo.destinationProfile ADD exchangeProviderType int NULL, exchangeProviderAppID int NULL
	ALTER TABLE dbo.destinationProfile ADD CONSTRAINT FK_destinationProfile_customerApp1 FOREIGN KEY (exchangeProviderAppID) REFERENCES dbo.customerApp (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name='exchangeProviderType')
begin
	ALTER TABLE dbo.transactions ADD exchangeProviderType int NULL, exchangeProviderAppID int NULL
	ALTER TABLE dbo.transactions ADD CONSTRAINT FK_transactions_customerAppExhange FOREIGN KEY (exchangeProviderAppID) REFERENCES dbo.customerApp (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end
GO

IF NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('customerNftDepositApps'))
begin
	CREATE TABLE dbo.customerNftDepositApps
	(
	nftID int NOT NULL,
	depositAppID int NOT NULL
	)  ON [PRIMARY]

	ALTER TABLE dbo.customerNftDepositApps ADD CONSTRAINT PK_customerNftDepositApps PRIMARY KEY CLUSTERED (nftID,depositAppID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.customerNftDepositApps ADD CONSTRAINT FK_customerNftDepositApps_customerNft FOREIGN KEY (nftID) REFERENCES dbo.customerNft (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.customerNftDepositApps ADD CONSTRAINT FK_customerNftDepositApps_customerApp FOREIGN KEY (depositAppID) REFERENCES dbo.customerApp (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 

	ALTER TABLE dbo.customerNft DROP CONSTRAINT FK_customerNft_customerApp
end
GO
IF EXISTS (SELECT * FROM  sys.columns c WHERE c.object_id=OBJECT_ID('customerNft') AND c.name='depositAppId') and exists(select 1 from customerNftDepositApps)
	alter table customerNft drop column depositAppId
GO
if not exists(select top 1 1 from sys.columns where name = 'createDate' and object_id=object_id('customerNftDepositApps'))
begin
	ALTER TABLE dbo.customerNftDepositApps ADD createDate datetime NULL
	ALTER TABLE dbo.customerNftDepositApps ADD CONSTRAINT DF_customerNftDepositApps_createDate DEFAULT getdate() FOR createDate
end
GO

CREATE OR ALTER VIEW [dbo].[v_ReserveSettlementV2_Rest]
WITH SCHEMABINDING 
AS
	SELECT st.reserveId, st.tokenId, SUM(st.amountCoin * CASE WHEN st.IsIncome = 1 THEN 1.0 ELSE - 1.0 END) AS AmountCoinRest, SUM(st.amountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS AmountFiatRest, 
				 SUM(st.feeAmountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS FeeAmountFiatRest, COUNT_BIG(*) AS cb, et.coinCode, et.network, st.direction
	FROM   dbo.reservePoolSettlementV2 AS st INNER JOIN
				 dbo.etherToken AS et ON et.id = st.tokenId
	GROUP BY st.reserveId, st.tokenId, et.coinCode, et.network, st.direction
GO

IF NOT EXISTS (SELECT * FROM sys.indexes o WHERE o.name='IX_v_ReserveSettlementV2_Rest')
BEGIN
	CREATE UNIQUE CLUSTERED INDEX [IX_v_ReserveSettlementV2_Rest] ON [dbo].[v_ReserveSettlementV2_Rest]
	(
		[reserveId] ASC,
		[tokenId] ASC,
		[direction] ASC
	)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
END
GO

if not exists(select top 1 1 from sys.columns where object_id=object_id('customerNftDepositApps') and name='hostingFee')
	ALTER TABLE customerNftDepositApps ADD hostingFee bit null
GO

CREATE or alter VIEW vTransactionFees AS
SELECT transactionID,customerID, sum(amount) 'amount', sum(spent) 'spent', min(createDate) 'createDate'
FROM transactionFees 
group by transactionID,customerID
GO

INSERT INTO dbo.apiMethod (name)
SELECT 'AuthorizeCharge' WHERE NOT EXISTS (SELECT * FROM dbo.apiMethod m WHERE m.name='AuthorizeCharge')
GO

INSERT INTO dbo.apiMethod (name)
SELECT 'GetChargeStatus' WHERE NOT EXISTS (SELECT * FROM dbo.apiMethod m WHERE m.name='GetChargeStatus')
GO

if not exists(select 1 from ethertoken where coinCode = 'WBTC')
begin
	insert ethertoken(coinCode,network,contractAddress,decimals,bbContractAddress,bbCoinCode)
	select 'WBTC','ETH','0x2260FAC5E5542a773Aa44fBCfeDf7C193bc2C599',8,'0x9cc52d4D3BEb154d6B012F2a7f0561346FF91a58','BBWBTC';
	insert ethertoken(coinCode,network,contractAddress,decimals)
	select 'BBWBTC','BB','0x9cc52d4D3BEb154d6B012F2a7f0561346FF91a58',8;

	insert customerCoinCode (customerID,coinCode,coinName,network)
	select c.id,'WBTC','Wrapped Bitcoin','ETH' from customer c left join customerCoinCode cc on c.id=cc.customerID and cc.coinCode = 'WBTC' where cc.id is null;

	insert customerCoinCode (customerID,coinCode,coinName,network)
	select c.id,'BBWBTC','BB Wrapped Bitcoin','BB' from customer c left join customerCoinCode cc on c.id=cc.customerID and cc.coinCode = 'BBWBTC' where cc.id is null
end
GO


CREATE OR ALTER PROCEDURE spGetStateDurationCheckRules
AS
BEGIN
	SET NOCOUNT ON;

	SELECT * FROM dbo.stateDurationCheckRule
END
GO

CREATE or alter FUNCTION [dbo].[Levenshtein](
    @s nvarchar(4000)
  , @t nvarchar(4000)
  , @max int
)
RETURNS int
WITH SCHEMABINDING
AS
BEGIN
    DECLARE @distance int = 0 -- return variable
          , @v0 nvarchar(4000)-- running scratchpad for storing computed distances
          , @start int = 1      -- index (1 based) of first non-matching character between the two string
          , @i int, @j int      -- loop counters: i for s string and j for t string
          , @diag int          -- distance in cell diagonally above and left if we were using an m by n matrix
          , @left int          -- distance in cell to the left if we were using an m by n matrix
          , @sChar nchar      -- character at index i from s string
          , @thisJ int          -- temporary storage of @j to allow SELECT combining
          , @jOffset int      -- offset used to calculate starting value for j loop
          , @jEnd int          -- ending value for j loop (stopping point for processing a column)
          -- get input string lengths including any trailing spaces (which SQL Server would otherwise ignore)
          , @sLen int = datalength(@s) / datalength(left(left(@s, 1) + '.', 1))    -- length of smaller string
          , @tLen int = datalength(@t) / datalength(left(left(@t, 1) + '.', 1))    -- length of larger string
          , @lenDiff int      -- difference in length between the two strings
    -- if strings of different lengths, ensure shorter string is in s. This can result in a little
    -- faster speed by spending more time spinning just the inner loop during the main processing.
    IF (@sLen > @tLen) BEGIN
        SELECT @v0 = @s, @i = @sLen -- temporarily use v0 for swap
        SELECT @s = @t, @sLen = @tLen
        SELECT @t = @v0, @tLen = @i
    END
    SELECT @max = ISNULL(@max, @tLen)
         , @lenDiff = @tLen - @sLen
    IF @lenDiff > @max RETURN NULL

    -- suffix common to both strings can be ignored
    WHILE(@sLen > 0 AND SUBSTRING(@s, @sLen, 1) = SUBSTRING(@t, @tLen, 1))
        SELECT @sLen = @sLen - 1, @tLen = @tLen - 1

    IF (@sLen = 0) RETURN @tLen

    -- prefix common to both strings can be ignored
    WHILE (@start < @sLen AND SUBSTRING(@s, @start, 1) = SUBSTRING(@t, @start, 1)) 
        SELECT @start = @start + 1
    IF (@start > 1) BEGIN
        SELECT @sLen = @sLen - (@start - 1)
             , @tLen = @tLen - (@start - 1)

        -- if all of shorter string matches prefix and/or suffix of longer string, then
        -- edit distance is just the delete of additional characters present in longer string
        IF (@sLen <= 0) RETURN @tLen

        SELECT @s = SUBSTRING(@s, @start, @sLen)
             , @t = SUBSTRING(@t, @start, @tLen)
    END

    -- initialize v0 array of distances
    SELECT @v0 = '', @j = 1
    WHILE (@j <= @tLen) BEGIN
        SELECT @v0 = @v0 + NCHAR(CASE WHEN @j > @max THEN @max ELSE @j END)
        SELECT @j = @j + 1
    END

    SELECT @jOffset = @max - @lenDiff
         , @i = 1
    WHILE (@i <= @sLen) BEGIN
        SELECT @distance = @i
             , @diag = @i - 1
             , @sChar = SUBSTRING(@s, @i, 1)
             -- no need to look beyond window of upper left diagonal (@i) + @max cells
             -- and the lower right diagonal (@i - @lenDiff) - @max cells
             , @j = CASE WHEN @i <= @jOffset THEN 1 ELSE @i - @jOffset END
             , @jEnd = CASE WHEN @i + @max >= @tLen THEN @tLen ELSE @i + @max END
        WHILE (@j <= @jEnd) BEGIN
            -- at this point, @distance holds the previous value (the cell above if we were using an m by n matrix)
            SELECT @left = UNICODE(SUBSTRING(@v0, @j, 1))
                 , @thisJ = @j
            SELECT @distance = 
                CASE WHEN (@sChar = SUBSTRING(@t, @j, 1)) THEN @diag                    --match, no change
                     ELSE 1 + CASE WHEN @diag < @left AND @diag < @distance THEN @diag    --substitution
                                   WHEN @left < @distance THEN @left                    -- insertion
                                   ELSE @distance                                        -- deletion
                                END    END
            SELECT @v0 = STUFF(@v0, @thisJ, 1, NCHAR(@distance))
                 , @diag = @left
                 , @j = case when (@distance > @max) AND (@thisJ = @i + @lenDiff) then @jEnd + 2 else @thisJ + 1 end
        END
        SELECT @i = CASE WHEN @j > @jEnd + 1 THEN @sLen + 1 ELSE @i + 1 END
    END
    RETURN CASE WHEN @distance <= @max THEN @distance ELSE NULL END
END
GO

ALTER FUNCTION [dbo].[ftAvailableBalanace]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@upToID int = 0,
	@coinCode nvarchar(10) = '',
	@includePending int = 0
)
RETURNS @balance TABLE (
        amountCoin decimal(38, 18),
        amountFiat money,
		amountCoinPending decimal(38, 18),
		amountFiatPending money,
		amountFiatTotal money,
		interestFiatPending money,
		dt datetime,
		amountEarned money,
		toAmountCoinPending decimal(38, 18)
    )
AS
BEGIN
	declare @accountID int, @typeID int, @amountFiat money, @amountCoin decimal(38, 18), @amountCoinPending decimal(38, 18), @amountFiatPending money, @amountFiatTotal money, @interestFiatPending money, @dt datetime, @amountEarned money, @toAmountCoinPending decimal(38, 18)
	
	SET @upToID = ISNULL(@upToID,0);

	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @coinCode = ''
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @coinCode =  case when app.exchangeID in (3,5) then 'USDC' else '' end
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select @accountID = a.id, @typeID = typeID, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
		else
			select @accountID = a.id, 
				 @typeID = case when a.typeID = 2 and isnull(secretKeyID,'') = '' and providerId != 1 and isnull(bbSecretKeyID,'') = '' then 5 --readonly wallet = exchange
							when a.typeID = 7 then 2 --internal use = storage
							when a.typeID is not null then a.typeID 
							when app.exchangeID is not null then 5 --if account not available, resolve type
							when app.plaidID is not null then 4 --if account not available, resolve type
							when app.investTypeId is not null then 3 --if account not available, resolve type
							when app.locked is null then 2 --if account not available, resolve type
							else 1 --if account not available, resolve type
						  end
			from vCustomerApp app with(nolock) left join customerAccount a with(nolock) on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		if (@coinCode = 'USDC' or @coinCode = '')
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) and [type] != 14  ),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) and [type] != 14 ),0))
		
			set @amountFiat = FLOOR(@amountCoin * 100) / 100
		end
		else
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress  and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode =@coinCode  and (fromAmount >=0 or confirmStatus in (2,3)) and [type] != 14 ),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) and [type] != 14 ),0))

			select @amountFiat =
			(select isnull((select 'amount' = sum(toAmountFiat) from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) and [type] != 14 ),0))
			-
			(select isnull((select 'amount' = sum(fromAmountFiat) from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) and [type] != 14 ),0))

			set @amountFiat = FLOOR(@amountFiat * 100) / 100
		end

		set @dt = getdate() 

		if @includePending = 1
		begin
			-- from amount pending. don't count if completed/canceled (2,3) or paused(-1) or deducted from fromWallet (8)
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0)),
				@amountCoinPending = sum(isnull(fromAmount,0))	
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8,10) and (confirmStatusBB is null or confirmStatusBB <>2) and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and [type] != 14  

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress  and confirmStatus not in (2,3,10)  and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode and [type] != 14 
		end
	end
	else if @typeID = 3 --saving interest
	begin
		select @amountCoin = balance,
			 @amountFiat = balance,
			 @interestFiatPending = marketPendingAccrual,
			 @amountFiatTotal = accrued,
			 @amountEarned = accrued
		from customerAccountInvestBalance with(nolock)
		where accountID = @accountID

		select @amountFiatTotal = @amountFiatTotal + sum(case when typeID = 1 then amountFiat else amountFiat * -1 end)
		from investTransaction with(nolock) 
		where accountID = @accountID 
		and confirmStatus in (2,4)

		select @amountFiatPending = 0,--sum(isnull(estimateFee,0)) from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
			@amountCoinPending=0

		set @dt = getdate() 
	end
	else if @typeID = 5 --exchange/bank app
	begin
		if @coinCode = ''
		begin
			select top 1 @dt=createDate from customerAccountBankBalance with(nolock) where accountID = @accountID order by id desc

			select @amountFiat = sum(amountFiat),
				@amountCoin =sum(amountCoin)
			from customerAccountBankBalance with(nolock) where accountID = @accountID and createDate=@dt
		end
		else
			select top 1 @amountFiat = amountFiat,
				@amountCoin =amountCoin,
				@dt = createDate  
			from customerAccountBankBalance with(nolock) where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc

		if @includePending = 1
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
				@amountCoinPending=sum(isnull(fromAmount,0)) 
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus not in (2,3,10)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = amountCoin ,
			@dt = createDate  
		from customerAccountBankBalance with(nolock) where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc
	end

	insert into @balance select isnull(@amountCoin,0),  isnull(@amountFiat,0), isnull(@amountCoinPending,0), isnull(@amountFiatPending,0), isnull(@amountFiatTotal,0), isnull(@interestFiatPending,0), @dt, isnull(@amountEarned,0), isnull(@toAmountCoinPending,0)

	return 
END
GO

create or ALTER FUNCTION [dbo].[ftAvailableBalanaceV2]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@coinCode nvarchar(10) = '',
	@includePending int = 0
)
RETURNS @balance TABLE (
        amountCoin decimal(38, 18),
        amountFiat money,
		amountCoinPending decimal(38, 18),
		amountFiatPending money,
		amountFiatTotal money,
		interestFiatPending money,
		dt datetime,
		amountEarned money,
		toAmountCoinPending decimal(38, 18)
    )
AS
BEGIN
	declare @accountID int, @typeID int, @appID int, @amountFiat money, @amountCoin decimal(38, 18), @amountCoinPending decimal(38, 18), @amountFiatPending money, @amountFiatTotal money, @interestFiatPending money, @dt datetime, @amountEarned money, @toAmountCoinPending decimal(38, 18)

	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = ''
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode =  case when app.exchangeID in (3,5) then 'USDC' else '' end
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app with(nolock) inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
		else
			select @accountID = a.id, @appID = app.id, 
				 @typeID = case when a.typeID = 2 and isnull(secretKeyID,'') = '' and providerId != 1 and isnull(bbSecretKeyID,'') = '' then 5 --readonly wallet = exchange
							when a.typeID = 7 then 2 --internal use = storage
							when a.typeID is not null then a.typeID 
							when app.exchangeID is not null then 5 --if account not available, resolve type
							when app.plaidID is not null then 4 --if account not available, resolve type
							when app.investTypeId is not null then 3 --if account not available, resolve type
							when app.locked is null then 2 --if account not available, resolve type
							else 1 --if account not available, resolve type
						  end
			from vCustomerApp app with(nolock) left join customerAccount a with(nolock) on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		select @amountCoin = balance,
			@amountFiat = FLOOR(balanceFiat * 100) / 100 
		from customerAppBalance with(nolock) 
		where appId = @appID

		set @dt = getdate() 

		if @includePending > 0
		begin
			-- from amount pending. don't count if completed/canceled (2,3) or paused(-1) or deducted from fromWallet (8)

			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0)),
				@amountCoinPending = sum(isnull(fromAmount,0)),
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and (@includePending=1 and confirmStatus not in (2,3,8,10) or @includePending=2 and confirmStatus not in (-2,-1,2,3,8,10)) and (confirmStatusBB is null or confirmStatusBB <>2) and fromCoinCode = @coinCode and [type] != 14 

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress and (@includePending=1 and confirmStatus not in (2,3,10) or @includePending=2 and confirmStatus not in (-2,-1,2,3,10)) and toCoinCode = @coinCode and [type] != 14

			if @includePending = 2
			select
				@amountCoin = @amountCoin + 
				 isnull((select sum(isnull(fromAmount,0))
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus in (-1,-2) and fromCoinCode = @coinCode and [type] != 14),0) 
		end
	end
	else if @typeID = 3 --saving interest
	begin
		select @amountCoin = balance,
			 @amountFiat = balance,
			 @interestFiatPending = marketPendingAccrual,
			 @amountFiatTotal = accrued,
			 @amountEarned = accrued
		from customerAccountInvestBalance with(nolock)
		where accountID = @accountID

		select @amountFiatTotal = @amountFiatTotal + sum(case when typeID = 1 then amountFiat else amountFiat * -1 end)
		from investTransaction with(nolock) 
		where accountID = @accountID 
		and confirmStatus in (2,4)

		select @amountFiatPending = 0,--sum(isnull(estimateFee,0)) from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
			@amountCoinPending=0

		set @dt = getdate() 
	end
	else if @typeID = 5 --exchange/bank app
	begin
		if @coinCode = ''
		begin
			select top 1 @dt=createDate from customerAccountBankBalance with(nolock) where accountID = @accountID order by id desc

			select @amountFiat = sum(amountFiat),
				@amountCoin =sum(amountCoin)
			from customerAccountBankBalance with(nolock) where accountID = @accountID and createDate=@dt
		end
		else
			select top 1 @amountFiat = amountFiat,
				@amountCoin =amountCoin,
				@dt = createDate  
			from customerAccountBankBalance with(nolock) where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc

		if @includePending > 0
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
				@amountCoinPending=sum(isnull(fromAmount,0)) 
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and (@includePending=1 and confirmStatus not in (2,3,10) or @includePending=2 and confirmStatus not in (-2,-1,2,3,10)) and fromCoinCode = @coinCode and [type] != 14 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = amountCoin ,
			@dt = createDate  
		from customerAccountBankBalance with(nolock) where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc
	end

	if @coinCode != 'USDC'
		select @amountFiat = isnull((select @amountCoin * rate from coinrate with(nolock) where quoteAsset='USDC' and baseAsset = @coinCode),@amountFiat)

	insert into @balance select isnull(@amountCoin,0),  isnull(@amountFiat,0), isnull(@amountCoinPending,0), isnull(@amountFiatPending,0), isnull(@amountFiatTotal,0), isnull(@interestFiatPending,0), @dt, isnull(@amountEarned,0), isnull(@toAmountCoinPending,0)

	return 
END
GO

create or alter function ftCustomerActivity
(@customerID int)
returns @info table  (		
	coinBalance money,
	fiatBalance money,
	activityTotal money,
	activity30Days money)
as 
begin
	
	declare @balance money, @balanceFiat money, @activityTotal money, @activity30Days money

	select  
		@balance= sum(balance),
		@balanceFiat= sum(balanceFiat)
	from customerApp app inner join customerAppBalance b on app.id = b.appId 
	where app.customerID = @customerID 

	select 
		@activity30Days= sum(case when dateadd(month,1,createDate) > getdate() then fromAmountFiat else 0 end),
		@activityTotal= sum(fromAmountFiat)
	from transactions t 
	where customerID = @customerID 
		and type in (1,5,6,7) 
		and confirmStatus = 2 

	insert into @info
	select @balance, @balanceFiat, @activityTotal, @activity30Days

	return
end
GO

ALTER FUNCTION [dbo].[fAvailableBalanace]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@upToID int = 0,
	@coinCode nvarchar(10) = ''
)
RETURNS money
AS
BEGIN
	declare @accountID int, @typeID int, @amount money, @groupID int = null
	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select @accountID = a.id, @typeID = typeID, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
		else
			select @accountID = a.id, 
				 @typeID = case when a.typeID = 2 and isnull(secretKeyID,'') = '' and providerId != 1 and isnull(bbSecretKeyID,'') = '' then 5 --readonly wallet = exchange
							when a.typeID = 7 then 2 --internal use = storage
							when a.typeID is not null then a.typeID 
							when app.exchangeID is not null then 5 --if account not available, resolve type
							when app.plaidID is not null then 4 --if account not available, resolve type
							when app.investTypeId is not null then 3 --if account not available, resolve type
							when app.locked is null then 2 --if account not available, resolve type
							else 1 --if account not available, resolve type
						  end
			from vCustomerApp app left join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2)
	begin
		if exists(select 1 from transactions where customerID = @customerID and fromWallet = @walletAddress and fromCoinCode = @coinCode and fromAmount = -100)
			select @amount=0
		else
		begin
			select @amount =
			(select isnull((select 'amount' = sum(toAmountFiat) from transactions where customerID = @customerID and (toWallet = @walletAddress or @groupID = toGroupID) and toCoinCode = @coinCode and confirmStatus in (2,3,8) and [type] != 14 and (@uptoID = 0 or id < @upToID)  ),0))
			-
			(select isnull((select 'amount' = sum(fromAmountFiat) from transactions where customerID = @customerID and (fromWallet = @walletAddress or @groupID = fromGroupID) and fromCoinCode = @coinCode and [type] != 14 and (@uptoID = 0 or id < @upToID) ),0))

			set @amount = FLOOR(@amount * 100) / 100
		end
	end
	else if @typeID = 5
		select @amount =
		isnull(
			(select sum(amountFiat) from customerAccountBankBalance 
					where accountID = @accountID and createDate = (select top 1 createDate from customerAccountBankBalance where accountID = @accountID order by id desc))
		,0)
	else
		select @amount =
		isnull(
			(select top 1 amountFiat from customerAccountBankBalance where accountID = @accountID and currency = @coinCode order by id desc)
		,0)

	return @amount
END
GO

create or ALTER FUNCTION [dbo].[fAvailableBalanaceV2]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@upToID int = 0,
	@coinCode nvarchar(10) = ''
)
RETURNS money
AS
BEGIN
	declare @accountID int, @typeID int, @appID int, @amount money, @groupID int = null
	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select top 1 @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
		else
			select top 1
				 @accountID = a.id, @appID = app.id, 
				 @typeID = case when a.typeID = 2 and isnull(secretKeyID,'') = '' and providerId != 1 and isnull(bbSecretKeyID,'') = '' then 5 --readonly wallet = exchange
							when a.typeID = 7 then 2 --internal use = storage
							when a.typeID is not null then a.typeID 
							when app.exchangeID is not null then 5 --if account not available, resolve type
							when app.plaidID is not null then 4 --if account not available, resolve type
							when app.investTypeId is not null then 3 --if account not available, resolve type
							when app.locked is null then 2 --if account not available, resolve type
							else 1 --if account not available, resolve type
						  end
			from vCustomerApp app left join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2)
	begin
		if exists(select 1 from transactions where customerID = @customerID and fromWallet = @walletAddress and fromCoinCode = @coinCode and fromAmount = -100)
			select @amount=0
		else
		begin
			select @amount = balanceFiat 
			from customerAppBalance where appId = @appID

			set @amount = FLOOR(@amount * 100) / 100
		end
	end
	else if @typeID = 5
		select @amount =
		isnull(
			(select sum(amountFiat) from customerAccountBankBalance 
					where accountID = @accountID and createDate = (select top 1 createDate from customerAccountBankBalance where accountID = @accountID order by id desc))
		,0)
	else
		select @amount =
		isnull(
			(select top 1 amountFiat from customerAccountBankBalance where accountID = @accountID and currency = @coinCode order by id desc)
		,0)

	return isnull(@amount,0)
END
GO

create or ALTER TRIGGER [dbo].[trTransactionsUpdateBalance]
   ON  [dbo].[transactions]
   AFTER INSERT,DELETE,UPDATE
AS 
BEGIN
	SET NOCOUNT ON;

    --IF NOT UPDATE(confirmStatus)
	--	RETURN

	declare @depositWalletID int = null, @depositTypeID int = NULL, @depositAppId INT
	DECLARE @withdrawWalletID int = null, @withdrawTypeID int = NULL, @withdrawAppId INT
	DECLARE @availableBalanceDeposit DECIMAL(38,18), @availableBalanceWithdraw DECIMAL(38, 18), @availableBalanceFiatDeposit MONEY, @availableBalanceFiatWithdraw MONEY,
	@pendingBalanceDeposit decimal(38,18), @pendingBalanceWithdraw DECIMAL(38, 18)

	
	/* declare variables */
	DECLARE @id INT, @customerId INT, @confirmStatus INT, @fromWallet NVARCHAR(100), @toWallet NVARCHAR(100), @fromCoinCode NVARCHAR(20), @toCoinCode NVARCHAR(20), @toAmountFiat MONEY, @fromAmountFiat MONEY, @fromAmount DECIMAL(38, 18), @toAmount DECIMAL(38, 18)
			declare @extfromAmountFiat money, @extToAmountFiat money, @extFromAmountCoin money, @extToAmountCoin money, @extConfirmStatus INT = 0, @rowAction char(6)

	DECLARE cur_trx CURSOR FAST_FORWARD LOCAL READ_ONLY FOR 
	SELECT ISNULL(t.id, d.id), ISNULL(t.customerID, d.customerID), t.confirmStatus, ISNULL(t.fromWallet, d.fromWallet), ISNULL(t.toWallet, d.toWallet), ISNULL(t.fromCoinCode, d.fromCoinCode), ISNULL(t.toCoinCode, d.toCoinCode), t.fromAmount, t.fromAmountFiat, t.toAmount, t.toAmountFiat
		, ISNULL(d.confirmStatus, 0), ISNULL(d.fromAmountFiat, 0), ISNULL(d.toAmountFiat, 0), ISNULL(d.fromAmount, 0), ISNULL(d.toAmount, 0)
		, case when d.id is null then 'insert' when t.id is null then 'delete' else 'update' end
		FROM inserted t
	FULL JOIN deleted d ON t.id = d.id
	WHERE (ISNULL(t.confirmStatus, 0) <> ISNULL(d.confirmStatus, 0)
	AND (
		(ISNULL(t.confirmStatus, 0) IN (2, 3, 8) OR ISNULL(d.confirmStatus, 0) IN (2, 3, 8))  --confirmStatus changed to/from (2, 3)
		OR t.confirmStatus IS NULL --tx deleted
		OR (ISNULL(t.confirmStatus, 0) = 1 AND ISNULL(d.confirmStatus, 0) = 0) --new inserted in confirmStatus=1
		))
	OR ISNULL(t.fromAmount, 0) <> ISNULL(d.fromAmount, 0)
	OR ISNULL(t.toAmount, 0) <> ISNULL(d.toAmount, 0)


	OPEN cur_trx
	
	FETCH NEXT FROM cur_trx INTO @id, @customerId, @confirmStatus, @fromWallet, @toWallet, @fromCoinCode, @toCoinCode, @fromAmount, @fromAmountFiat, @toAmount, @toAmountFiat
		,@extConfirmStatus, @extfromAmountFiat, @extToAmountFiat, @extFromAmountCoin, @extToAmountCoin, @rowAction

	WHILE @@FETCH_STATUS = 0
	BEGIN
		SELECT top 1 @depositWalletID = id, @depositTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp with (nolock) where customerID = @customerID and bankID = @toWallet and isnull(bankName,'USDC') = @toCoinCode and deleteDate is null) and deleteDate is null
		SELECT top 1 @withdrawWalletID = id, @withdrawTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp with (nolock) where customerID = @customerID and bankID = @fromWallet and isnull(bankName,'USDC') = @fromCoinCode and deleteDate is null) and deleteDate is null

		IF @depositWalletID = @withdrawWalletID
			SET @withdrawWalletID = null --in case of refund depost and withdrawal wallets are the same, only one record needed 

		SELECT @depositAppId = (select top 1 a.id from customerApp a with (nolock) WHERE a.customerID = @customerID and a.bankID = @toWallet and isnull(a.bankName,'USDC') = @toCoinCode AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)
		SELECT @withdrawAppId = (select top 1 a.id from customerApp a with (nolock) WHERE a.customerID = @customerID and a.bankID = @fromWallet and isnull(a.bankName,'USDC') = @fromCoinCode AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)

		IF @depositAppId IS NOT NULL
			SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat - b.amountFiatPending FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode,0) b
		IF @withdrawAppId IS NOT NULL
			SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat - b.amountFiatPending FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @fromCoinCode,0) b

		IF @depositAppId IS NOT NULL
			EXEC dbo.spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

		IF @withdrawAppId IS NOT NULL
			EXEC dbo.spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw	    
	
		if (@extConfirmStatus <> 2 and @confirmStatus = 2) or (@extConfirmStatus <> 3 and @confirmStatus = 3) or @rowAction = 'insert'
		begin
			IF @depositAppId IS NOT NULL
				SELECT @availableBalanceDeposit = b.amountCoin, @pendingBalanceDeposit = 0, @availableBalanceFiatDeposit = b.amountFiat - b.amountFiatPending FROM dbo.ftAvailableBalanace(@customerID, @toWallet, @id+1, @toCoinCode,1) b
			IF @withdrawAppId IS NOT NULL
				SELECT @availableBalanceWithdraw = b.amountCoin, @pendingBalanceWithdraw = b.amountCoinPending, @availableBalanceFiatWithdraw = b.amountFiat - b.amountFiatPending FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, @id+1, @fromCoinCode,1) b

			if @depositWalletID is not null and @depositTypeID in (1,2,7) 
			begin
				if not exists(select 1 from customerAccountBalance with (nolock) where accountid = @depositWalletID and transactionid = @id)
					insert into customerAccountBalance (accountID,transactionID,balanceFiat,balanceCoin)
					select @depositWalletID,@id, @availableBalanceFiatDeposit,@availableBalanceDeposit - @pendingBalanceDeposit 
				else
					update customerAccountBalance set balanceFiat = @availableBalanceFiatDeposit, balanceCoin = @availableBalanceDeposit - @pendingBalanceDeposit 
					where accountid = @depositWalletID and transactionid = @id
			end
			if @withdrawWalletID is not null and @withdrawTypeID in (1,2,7) 
			begin
				if not exists(select 1 from customerAccountBalance with (nolock) where accountid = @withdrawWalletID and transactionid = @id)
					insert into customerAccountBalance (accountID,transactionID,balanceFiat,balanceCoin)
					select @withdrawWalletID,@id, @availableBalanceFiatWithdraw,@availableBalanceWithdraw - @pendingBalanceWithdraw 
				else
					update customerAccountBalance set balanceFiat = @availableBalanceFiatWithdraw, balanceCoin = @availableBalanceWithdraw - @pendingBalanceWithdraw  
					where accountid = @withdrawWalletID and transactionid = @id
			end
		end

		if (@extConfirmStatus <> 0 AND @extConfirmStatus <> 2 and @confirmStatus = 2) or @rowAction = 'insert'
		begin
			if @depositWalletID is not null
			begin
				if @depositTypeID not in (1,2,7)
					insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
					select @depositWalletID, 
							getdate(), 
							@availableBalanceFiatDeposit +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), 
							@availableBalanceDeposit + isnull(@toAmount,isnull(@fromAmount,isnull(@extToAmountCoin,0))),
							@toCoinCode, 0 			
			end
			if @withdrawWalletID is not null
			begin
				if @withdrawTypeID not in (1,2,7)
					insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
					select @withdrawWalletID, 
							getdate(), 
							@availableBalanceFiatWithdraw + isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0)),
							@availableBalanceWithdraw + isnull( @fromAmount,isnull(@extfromAmountCoin,0)), 
							@fromCoinCode,0 
			end
		end

		if (
			(@extConfirmStatus <> 2 and @confirmStatus = 2) or 
			(@extConfirmStatus <> 8 and @confirmStatus = 8)
		   ) and @rowAction = 'update'
		begin
			update spreadBook set entryType =1 where entryType =0 and transactionID = @id
		end

	    FETCH NEXT FROM cur_trx INTO @id, @customerId, @confirmStatus, @fromWallet, @toWallet, @fromCoinCode, @toCoinCode, @fromAmount, @fromAmountFiat, @toAmount, @toAmountFiat
			,@extConfirmStatus, @extfromAmountFiat, @extToAmountFiat, @extFromAmountCoin, @extToAmountCoin, @rowAction
	END
	
	CLOSE cur_trx
	DEALLOCATE cur_trx
END
GO


CREATE OR ALTER VIEW [dbo].[vCustomerApp]
  WITH SCHEMABINDING
AS
SELECT        a.id, a.customerID, a.name, a.exchangeID, a.apiKey, a.secretKeyID, a.signerKeyID, a.bankID, a.bankName, a.plaidID, a.cardExternalID, a.wyreUserID, a.autoReplinish, a.createDate, a.deleteDate, a.updateDate, a.updateBy, 
                         a.locked, a.lockedType, a.investTypeID, a.investAccountID, a.investAccessKey, a.investSecretKeyID, a.investUsername, a.investPassword, a.proxyID, a.groupID, a.archiveDate, a.archiveScanDate, a.archiveLastTransferDate, 
                         a.recreateInterval, a.recreateCheckDate, b.storageLastBlock AS lastBlock, a.autoReplinishMinTrigger, a.autoReplinishAmount, a.multisig, a.useIntermediate, a.clearGas, a.tag, a.network, a.secretKeyExposedDate, 
                         a.secretKeyExposedBy, bb.storageLastBlock AS lastBlockBB, a.bbWallet, a.bbSecretKeyID, t.bbCoinCode, t2.isCredit, a.providerId, a.providerData, a.coldStorageID, a.coldStorageData, a.coldStorageApproveBy, a.approveDate, a.gasReplenishAppGroupID, a.intermediateWallet, a.intermediatePKID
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

create or alter proc spSaveAnnouncement
	@id int = null,
	@ids nvarchar(max) = null,
	@type int = null,
	@title nvarchar(200) = NULL,
	@text nvarchar(MAX) = NULL,
	@announceDate datetime = NULL,
	@expireDate datetime = NULL,
	@onePerUser bit = NULL,
	@applyToAllCustomers bit = NULL,
	@customerIDs nvarchar(max) = null,
	@viewUserID int = null,
	@viewCustomerID int = null
as

if @viewUserID > 0
begin
	if exists(select 1 from announcement where id = @id and applyToAllCustomers = 1)
		select @viewCustomerID = null

	if not exists(select 1 from announcementUser where announceID = @id and userID = @viewUserID and isnull(customerID,0) = isnull(@viewCustomerID,0))
		if @id is not null
			insert into announcementUser (announceID,userID,customerID,viewDate)
			select @id,@viewUserID,@viewCustomerID,getdate()
		else
			insert into announcementUser (announceID,userID,customerID,viewDate)
			select value,@viewUserID,@viewCustomerID,getdate()
			from string_split(@ids,',')

end		
else if @id<=0
begin
	if isnull(@applyToAllCustomers,0) = 0 and isnull(@customerIDs,'') = ''
		throw 50000, 'UVE:Customer list not defined',1
	if isnull(@type,0) = 0
		throw 50000, 'UVE:Announcement Type is required',1

	if @onePerUser is null
		set @onePerUser = 0
	if @applyToAllCustomers is null
		set @applyToAllCustomers = 0

	insert into announcement (type,title,text,announceDate,expireDate,onePerUser,applyToAllCustomers)
	select @type,@title,@text,isnull(@announceDate,getdate()),@expireDate,@onePerUser,@applyToAllCustomers 

	select @id = SCOPE_IDENTITY()

	if @customerIDs is not null
		insert into announcementCustomer (announceID,customerID)
		select @id,value
		from string_split(@customerIDs,',')
end
else
	update announcement set
		text = isnull(@text,text),
		expireDate = isnull(@expireDate,expireDate)
	where id = @id


select 'id' = @id
GO

create or alter proc spGetAnnouncement
	@userID int,
	@customerID int,
	@includeViewed bit = null
as

if @includeViewed is null 
	set @includeViewed = 0

select a.id,a.type,a.title,a.text,a.announceDate,
	'lastView' = max(isnull(auc.viewDate,au.viewDate))
from announcement a 
	left join announcementCustomer ac on a.id = ac.announceID and ac.customerID = @customerID  
	left join announcementUser au on a.id = au.announceID and au.userID = @userID 
	left join announcementUser auc on a.id = au.announceID and au.userID = @userID and au.customerID = @customerID 
where (a.applyToAllCustomers = 1 or ac.customerID is not null)
	and (@includeViewed = 1 or (@includeViewed != 1 and a.onePerUser = 1 and au.userID is null) or (@includeViewed != 1 and a.onePerUser != 1 and auc.userID is null))
	and (@includeViewed = 1 or a.announceDate <= getdate())
	and isnull(a.expireDate,getdate()) >= getdate()
group by a.id,a.type,a.title,a.text,a.announceDate
GO

create or alter proc [spGetReportCredits]
@customerID int,
@clientName nvarchar(300) = null,
@fromIssueDt datetime = null,
@toIssueDt datetime = null,
@fromUsedDt datetime = null,
@toUsedDt datetime = null
as
select issued.name,issued.coinCode, issued.issued, isnull(spent.spent,0) 'spent', isnull(spent.used,0) 'used', issued.issued - isnull(spent.spent,0) 'remaining'
from
	(select p.id,p.name, token.coinCode,  sum(tIssue.fromamountfiat) 'issued'
	from transactions tIssue
		inner join etherToken token on tIssue.fromCoinCode = token.coinCode and token.isCredit = 1
		inner join destinationProfile p on p.id = tIssue.destinationProfileID 
	where tIssue.customerID = @customerID 
	and tIssue.type = 6 
	and toWallet != 'Burn'
	and (@clientName is null or p.name like '%' + @clientName + '%')
	and (@fromIssueDt is null or tIssue.createDate >= @fromIssueDt)
	and (@toIssueDt is null or tIssue.createDate <= dateadd(day,1,@toIssueDt) )
	group by p.id, p.name, token.coinCode
	having sum(tIssue.fromamountfiat) >0 
	) as issued
	left join
	(select p.id, token.coinCode,isnull(sum(tSpent.fromAmountFiat),0) 'spent', isnull(count(*),0) 'used'
	from transactions tSpent
		inner join etherToken token on tSpent.fromCoinCode = token.coinCode and token.isCredit = 1
		inner join destinationProfile p on p.id = tSpent.destinationProfileID 
	where tSpent.customerID = 195 
	and tSpent.type = 1 
	and tSpent.fromWallet is not null
	and (@fromUsedDt is null or tSpent.createDate >= @fromUsedDt)
	and (@toUsedDt is null or tSpent.createDate <= dateadd(day,1,@toUsedDt) )
	group by p.id, p.name, token.coinCode
	) as spent on issued.id = spent.id and issued.coinCode = spent.coinCode 
GO

ALTER proc [dbo].[spGetInvoiceToSync]
	@customerID int,
	@id int = null,
	@approveStatus tinyint = null
AS

declare @ids table  (id int primary key, dt datetime, toCoin nvarchar(10), network nvarchar(10), transactionType int, profileID int)

declare @output table (id int, invoiceDate datetime, toCoin nvarchar(10), transactionType int, 
			customerID int, accountingCompany nvarchar(300), accountingToken nvarchar(300), 
			accountingTokenExpireDate datetime,accountingVendor nvarchar(300),accountingCategory nvarchar(100),
			type int, discount money, shipping money, tax money, exchangeFee decimal(18,2), networkFee decimal(18,2), 
			accountingID int,  accountingCustomer nvarchar(300), coinID int, accountingProxy nvarchar(300),
			profileID int, attachmentID nvarchar(50), hasPublicInvoice bit, addressID int, accountingSyncDate datetime, themeID int, groupNameExists bit)

SET NOCOUNT ON;

insert into @ids
select 
	[pi1].id,
	isnull(t.invoiceDate, pi1.createDate),
	max(t.toCoinCode),
	max(t.network),
	t.type,
	t.destinationProfileID
from transactions t with (NOLOCK)
		inner join payoutInvoice [pi1] with (NOLOCK) on [pi1].id = t.externalPrivateInvoiceID
		inner join customerAddress ca1 with (NOLOCK) on ca1.id = [pi1].addressID 
where
ca1.type=1 and t.externalPrivateInvoiceID is not null 
and (
		(isnull(@id,0) > 0 and [pi1].id = @id and (@approveStatus is null or @approveStatus = pi1.approveStatus))
		or
		(
		isnull(@id,0)=0 and @approveStatus = 1 and @approveStatus = pi1.approveStatus --approved
		and (
			(isnull([pi1].accountingError,'') ='' and ([pi1].accountingSyncDate is null or [pi1].attachmentID is null))
			or (dateadd(MINUTE,30,[pi1].accountingSyncDate) < getdate() and  [pi1].accountingError like 'Error getting GetQBclient for company%')
			or (dateadd(MINUTE,30,[pi1].accountingSyncDate) < getdate() and  [pi1].accountingError like 'The remote server returned an error%')
			or (dateadd(MINUTE,30,[pi1].accountingSyncDate) < getdate() and  [pi1].accountingError like 'Access token cannot be null or empty%')
			)
		)
		or
		(
		isnull(@id,0)=0 and @approveStatus = 0 and isnull([pi1].approveStatus,0) = 0 and [pi1].accountingSyncDate is null --pending
		)
		or 
		(
		isnull(@id,0)=0 and @approveStatus = 2 and [pi1].approveStatus = 2 --synced or gave up syncing
		)
)
and (@id is not null or confirmStatus = 2) --completed
and (@customerID=-1 or t.customerID = @customerID)
group by [pi1].id,isnull(t.invoiceDate, pi1.createDate),
	t.type,
	t.destinationProfileID  --need group by in case invoice was covered by credits and coins

UNION -- add public

select 
	[pi2].id,
	isnull(t.invoiceDate, pi2.createDate),
	t.toCoinCode,
	t.network,
	t.type ,
	t.destinationProfileID
from transactions t  with (NOLOCK)
		inner join payoutInvoice [pi2] with (NOLOCK) on [pi2].id = t.externalPublicInvoiceID 
		inner join customerAddress ca2 with (NOLOCK) on ca2.id = [pi2].addressID 
where
ca2.type=2 and t.externalPublicInvoiceID is not null 
and (
		(isnull(@id,0) > 0 and [pi2].id = @id and (@approveStatus is null or @approveStatus = pi2.approveStatus))
		or
		(
		isnull(@id,0)=0 and @approveStatus = 1 and @approveStatus = pi2.approveStatus --approved
		and (
			(isnull([pi2].accountingError,'') ='' and ([pi2].accountingSyncDate is null or [pi2].attachmentID is null))
			or (dateadd(MINUTE,30,[pi2].accountingSyncDate) < getdate() and  [pi2].accountingError like 'Error getting GetQBclient for company%')
			or (dateadd(MINUTE,30,[pi2].accountingSyncDate) < getdate() and  [pi2].accountingError like 'The remote server returned an error%')
			or (dateadd(MINUTE,30,[pi2].accountingSyncDate) < getdate() and  [pi2].accountingError like 'Access token cannot be null or empty%')
			)
		)
		or
		(
		isnull(@id,0)=0 and @approveStatus = 0 and isnull([pi2].approveStatus,0) = 0 and [pi2].accountingSyncDate is null --pending
		)
		or 
		(
		isnull(@id,0)=0 and @approveStatus = 2 and  [pi2].approveStatus = 2 --synced or gave up syncing
		)
)
and confirmStatus = 2 --completed
and (@customerID=-1 or t.customerID = @customerID)

UNION -- add sale

select 
	[pi3].id,
 	isnull(t.invoiceDate, pi3.createDate),
	t.toCoinCode,
	t.network,
	100,
	t.destinationProfileID     
from transactions t with (NOLOCK)
		inner join payoutInvoice [pi3] with (NOLOCK) on [pi3].id = t.externalSalesInvoiceID 
where
t.externalSalesInvoiceID is not null 
and (
		(isnull(@id,0) > 0 and [pi3].id = @id and (@approveStatus is null or @approveStatus = pi3.approveStatus))
		or
		(
		isnull(@id,0)=0 and @approveStatus = 1 and @approveStatus = pi3.approveStatus --approved
		and (
			(isnull([pi3].accountingError,'') ='' and ([pi3].accountingSyncDate is null or [pi3].attachmentID is null))
			or (dateadd(MINUTE,30,[pi3].accountingSyncDate) < getdate() and  [pi3].accountingError like 'Error getting GetQBclient for company%')
			or (dateadd(MINUTE,30,[pi3].accountingSyncDate) < getdate() and  [pi3].accountingError like 'The remote server returned an error%')
			or (dateadd(MINUTE,30,[pi3].accountingSyncDate) < getdate() and  [pi3].accountingError like 'Access token cannot be null or empty%')
			)
		)
		or
		(
		isnull(@id,0)=0 and @approveStatus = 0 and isnull([pi3].approveStatus,0) = 0 and [pi3].accountingSyncDate is null --pending
		)
		or 
		(
		isnull(@id,0)=0 and @approveStatus = 2 and  [pi3].approveStatus = 2 --synced or gave up syncing
		)
)
and confirmStatus = 2 --completed
and (@customerID=-1 or t.customerID = @customerID) 

UNION --add pending invoices to be paid

select 
	[p].id,
 	isnull(t.invoiceDate, p.createDate),
	isnull(t.toCoinCode,app.bankName),
	isnull(t.network,app.network),
	0,
	null    
from payoutInvoice p  with (NOLOCK) 
	inner join customerAccount ac on ac.id = p.toAccountID 
	inner join vCustomerApp app on app.groupID = ac.appGroupID 
	left join transactions t on p.id = t.externalPrivateInvoiceID 
where p.id = @id 
and t.id is null

--and (accountingSyncDate is null or accountingSyncDate < [pi].updateDate)

insert into @output 
select i.id,
	'invoiceDate' = ids.dt,
	ids.toCoin, 
	ids.transactionType,
	i.customerID,
	'accountingCompany'= case when ca.type=1 then isnull(c.accountingCompanyPrivate,'') 
							when ca.type=2 then isnull(c.accountingCompanyPublic,'')
							else '' end,
	'accountingToken' = case when ca.type=1 then isnull(c.accountingTokenPrivate,'')
					when ca.type=2 then isnull(c.accountingTokenPublic,'')
					else '' end,
	'accountingTokenExpireDate' = case when ca.type=1 then c.accountingTokenExpireDatePrivate 
					when ca.type=2 then c.accountingTokenExpireDatePublic end,
	isnull(ca.accountingVendor,''),
	isnull(ca.accountingCategory,''),
	ca.type,
	discount,
	shipping,
	tax,
	i.exchangeFee,
	networkFee,
	isnull(i.accountingID,0),
	'accountingCustomer'= case when ca.type=1 then isnull(cc.accountingCustomerIDPrivate,'') 
					when ca.type=2 then isnull(cc.accountingCustomerIDPublic,'') 
					else '' end,
	'coinID' = cc.id,
	'accountingProxy' = case when ca.type=1 then ziPr.proxy  
					when ca.type=2 then ziPu.proxy  
					else '' end,
	ids.profileID,
	i.attachmentID,
	c.publicInvoice,
	i.addressID,
	i.accountingSyncDate,
	c.themeID,
	i.groupNameExists     
from payoutInvoice i with (NOLOCK) inner join @ids as ids on i.id = ids.id and ids.transactionType != 100
	left join customer c on c.id = i.customerID 
	left join customerAddress ca with (NOLOCK) on ca.id = i.addressID 
	left join customerCoinCode cc on c.id = cc.customerID  and ids.toCoin = cc.coinCode and ids.network = cc.network 
	left join proxyZoneItem ziPu on ziPu.id = c.accountingProxyPublicID
	left join proxyZoneItem ziPr on ziPr.id = c.accountingProxyPublicID
where (ids.transactionType = 1 or (accountingVendor != '' and accountingCategory != '') or ids.id = @id)

-- add sale
insert into @output
select i.id,
	'invoiceDate' = ids.dt,
	ids.toCoin, 
	ids.transactionType,
	i.customerID,
	'accountingCompany'= isnull(p.accountingCompanySale,'') ,
	'accountingToken' = isnull(p.accountingTokenSale,'') ,
	'accountingTokenExpireDate' = p.accountingTokenExpireDateSale ,
	'accountingVendor' = '',
	'accountingCategory' = '',
	'type' = 0,
	discount,
	shipping,
	tax,
	i.exchangeFee,
	networkFee,
	isnull(i.accountingID,0),
	'accountingCustomer'= CONCAT( ip.name , '|' , ip.company, '|', ip.address1, '|', ip.address2, '|', ip.city, '|', ip.state, '|', ip.zip,'|', ip.country,'|', ip.phone,'|', ip.emailAddress),
	'coinID' = 0,  
	'accountingProxy' = isnull(zi.proxy,''),
	ids.profileID,
	i.attachmentID,
	c.publicInvoice ,
	i.addressID,
	i.accountingSyncDate,
	c.themeID,
	i.groupNameExists     
from payoutInvoice i with (NOLOCK) inner join @ids as ids on i.id = ids.id and ids.transactionType = 100
	inner join transactions t with (NOLOCK) on t.externalSalesInvoiceID = i.id 
	inner join intermediateTransaction it with (NOLOCK) on it.parentTransactionID = t.id and it.transactionType is null
	inner join intermediateProfile [ip] with (NOLOCK) on [ip].id = it.intermediateProfileID 
	inner join destinationProfile p with (NOLOCK) on it.destinationProfileID = p.id 
	inner join customer c on c.id = i.customerID 
	left join proxyZoneItem zi on zi.id = p.accountingCompanySaleProxyID


select o.*,t.url from @output o inner join theme t on t.id = o.themeID  where isnull(accountingCompany,'') != '' or o.id = @id


select invoiceID,
 	description,
	item.qty,
	item.amountFiat,
	'amount' = item.qty * item.amountFiat,
	groupName 
from payoutInvoiceItem item with (NOLOCK) inner join @output as ids on item.invoiceID = ids.id 
where isnull(accountingCompany,'') != '' or ids.id = @id


select distinct p.* from destinationProfile p with (NOLOCK)
	inner join @output as o on p.id = o.profileID 
where isnull(accountingCompany,'') != '' or o.id = @id

select distinct a.* from customerAddress a with (NOLOCK)
	left join destinationProfile p with (NOLOCK) on (p.addressID = a.id or  p.publicAddressID= a.id )
	inner join @output as o on p.id = o.profileID or o.addressID = a.id
where isnull(accountingCompany,'') != '' or o.id = @id
OPTION (MAXDOP 2);

select distinct c.id, 
	'billToHTML' = 
				isnull(
				c.company +
				case when isnull(c.address1,'') != '' then '<br/>' + c.address1 else '' end +
				case when isnull(c.address2,'') != '' then '<br/>' + c.address2 else '' end +
				case when isnull(c.city,'') != '' or isnull(c.state,'') != '' or isnull(c.zip,'') != '' then '<br/>' else '' end +
				case when isnull(c.city,'') != '' then c.city else '' end +
				case when isnull(c.state,'') != '' then ', ' + c.state else '' end +
				case when isnull(c.zip,'') != '' then ' ' + c.zip else '' end +
				case when isnull(c.country,'') != '' then '<br/>' + c.country else '' end +
				case when isnull(c.phone,'') != '' then '<br/>' + c.phone else '' end
				,'') 
from customer c 
	JOIN @output o ON c.id = o.customerID
--where id in (select distinct customerID from @output) 


SET NOCOUNT OFF;
GO

ALTER proc [dbo].[spGetInvoice]
@id int = null,
@profileID int = null, --get last outgoing invoice for profile
@publicInvoiceID nvarchar(50) = null
as

  if @profileID is not null
	select @id = i.id 
	from payoutInvoice i inner join transactions t on t.externalPrivateInvoiceID = i.id 
	where t.confirmStatus = 2 --complete
	and t.type >= 5 --outgoing
	and t.destinationProfileID = @profileID 
  else if @publicInvoiceID is not null
    select @id = i.id
	from payoutInvoice i
	where publicInvoiceID = @publicInvoiceID 

  SELECT [id]
      ,[customerID]
      ,[addressID]
      ,[payoutID]
      ,[exchangeFee]
      ,[networkFee]
      ,[discount]
      ,[shipping]
      ,[tax]
      ,[memo]
      ,[attachment]
	  ,[createDate]
	  ,groupNameExists
  FROM [dbo].[payoutInvoice]
  WHERE id = @id

  SELECT [id]
      ,[invoiceID]
      ,[description]
      ,[qty]
      ,[note]
      ,[amountFiat]
	  ,[groupName]
  FROM [dbo].[payoutInvoiceItem]
  WHERE invoiceID = @id
GO

ALTER proc [dbo].[spGetAgreements]
@customerID int,
@pending bit = null,
@fromDt datetime = null,
@toDt datetime = null,
@status int = null,
@source int = null
as

if isnull(@pending,0) <> 0
	select [source],'amount' = sum(amount) from agreement 
	where customerID = @customerID 
	and @fromDt > DATEADD(day,-5,getdate()) and status != 4
	group by [source]
else
	select * from agreement 
	where ((@customerID = -1 and customerID is not null) or customerID = @customerID)
	and (@fromDt is null or createDate >= @fromDt)
	and (@toDt is null or createDate <= @toDt)
	and (@status is null or (@status=-1 and status in (2,3)) or (status<>-1 and status = @status))  
	and (@source is null or source = @source)
GO

ALTER proc [dbo].[spGetReportNFTIncome]
@customerID int,
@userID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@clientName nvarchar(300) = null
as

select Client
	,'Package' = NFT + ' (' + cast(combined.id as varchar(20)) + ')'
	,Location
	,'units' = max(units.units)
	,'avg online units' = max(stat.avg)
	,'efficiency %' = cast( max(avgHashrate) * 100 / max([output]) as decimal(5,1))
	,'uptime %' = max(hrs) * 100 / (max(units.units) * (DATEDIFF(hour,@fromDt,@toDt)+24))
	,'avg kW' = max(units.[power])
	,'kW Used' = cast(sum(isnull(kWUsed,0)) as int)
	,'max kW Output' = cast( max(stat.avg) * max(units.[power]) * 24 * (DATEDIFF(day,@fromDt,@toDt) + 1) as int)
	,'kW Cost' = cast(locationCost as numeric(10,4)) 
	,'Billable Hosting' = cast(sum(data.Hosting) as numeric(9,2) )
	,'Max Avg Hosting Fee' = cast( max(stat.avg) * max(units.[power]) * 24 * (DATEDIFF(day,@fromDt,@toDt) + 1) * locationCost as int)
	,'Management' = cast(sum(data.Management) as numeric(9,2))
	,'Invoiced' = cast(sum(data.Hosting) + sum(data.Management) as numeric(9,2))
	,'Balance' = cast(sum(isnull(Balance,0)) as numeric(9,2))
	,'Credits' = cast(sum(isnull(Credits,0)) as numeric(9,2))
	,'Coupons' = cast(sum(isnull(Coupons,0)) as numeric(9,2))
	,'Paid' = cast(sum(isnull(Paid,0)) as numeric(9,2))
	,'Past Due' = cast(sum(isnull([Past Due],0)) as numeric(9,2))
	,'Received' = cast(sum(isnull(Received,0)) as numeric(9,2))
	--,'Profile' = combined.Profile 
	--,'Pending' = cast(cast(round(max(Pending),5) as decimal(10,5)) as varchar(50))
from
(
	select n.id, u.fname + ' ' + u.lname 'Client', n.name 'NFT', loc.name 'Location', i.id 'invoiceID', n.locationCost 
		,'Credits' = 0
		,'Coupons' = 0
		,'Balance' = cast(sum(isnull(tCoin.toAmountFiat,0) ) as numeric(9,2)) --+ isnull(tCR.toAmountFiat,0) + isnull(tCP.toAmountFiat,0)
		,'Paid' = cast(sum(
					isnull(case when tCoin.confirmstatus=2 then tCoin.toAmountFiat end,0)
					--+ isnull(case when tCR.confirmstatus=2 then tCR.toAmountFiat end,0)
					--+ isnull(case when tCP.confirmstatus=2 then tCP.toAmountFiat end,0)
					) as numeric(9,2))
		,'Past Due' = cast(sum(isnull(tCoin.toAmountFiat,0))
					-
				  sum(
					isnull(case when tCoin.confirmstatus=2 then tCoin.toAmountFiat end,0)
					) as numeric(9,2))
		,'Received' = cast(sum(isnull(tIncomeCoin.toAmountFiat,0)) as numeric(9,2)) 
		,'Profile' = pCoin.name
		,'kWUsed' = cast(sum(kw) as numeric(18,2))
	from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
		inner join customer c on c.id = appn.customerID 
		inner join users u on u.id = c.masterUserID
		left join customerAccount a on a.id = appN.preferredFeeAccountID
		inner join customerNftLocation loc on loc.id = n.locationID 
		inner join nftIncomeDistributionFees dist on n.id = dist.nftID and dist.feeTypeID = 2
		inner join (select min(id) 'id', externalPrivateInvoiceID from transactions group by externalPrivateInvoiceID) tPrep on tPrep.id = dist.feeTransactionID  
		inner join payoutInvoice i on i.id = tPrep.externalPrivateInvoiceID 
		--inner join customerApp appC1prep on appC1prep.id = appN.appID
		--left join customerApp appC1 on appC1.customerid = c.id and appC1.bankID = appC1prep.bankID and appC1.deleteDate is null and appC1.archiveDate is null and appC1.bankName != ''
		--left join customerApp appC2 on appC2.groupID = a.appGroupID and appC2.deleteDate is null and appC2.archiveDate is null and appC2.bankName != ''
		inner join transactions tCoin on tCoin.externalPrivateInvoiceID = i.id and tCoin.customerID = c.id and tCoin.confirmStatus not in (3,8) and tCoin.type = 6 --and (tCoin.fromGroupID = appC1.groupID or tCoin.fromGroupID = appC2.groupID) and tCoin.notes like 'hosting%'
		inner join etherToken coinToken on coinToken.coinCode = tCoin.toCoinCode and coinToken.network = tCoin.network and isnull(coinToken.isCredit,0)=0
		inner join (select i2.id, cast(sum(ii2.indexValue) as numeric(18,2)) 'kw' from payoutinvoice i2 inner join payoutInvoiceItem ii2 on i2.id = ii2.invoiceID group by i2.id  ) as indexValues on indexValues.id = i.id 
		left join transactions tIncomeCoin on tIncomeCoin.externalPrivateInvoiceID = i.id and tIncomeCoin.customerID = @customerID and tIncomeCoin.type = 1 --and tIncomeCoin.fromCoinCode = tCoin.fromCoinCode
		left join destinationProfile pCoin on tIncomeCoin.destinationProfileID = pCoin.id 
	where n.customerID = @customerID
		and (@fromDt is null or dist.createDate >= @fromDt)
		and (@toDt is null or dist.createDate < dateadd(day,1,@toDt))
		and (@userID is null or u.id = @userID)
		and (@clientName is null or u.fname like @clientName + '%' or u.lname like @clientName + '%')
	group by u.fname + ' ' + u.lname, n.id, n.name, loc.name,pCoin.name,tIncomeCoin.fromCoinCode, i.id, n.locationCost 

	union	

	select n.id, u.fname + ' ' + u.lname 'Client', n.name 'NFT', loc.name 'Location', i.id 'invoiceID', n.locationCost
		,'Credits' = cast(sum(isnull(tCR.toAmountFiat,0)) as numeric(9,2))
		,'Coupons' = 0
		,'Balance' = cast(sum(isnull(tCR.toAmountFiat,0)) as numeric(9,2))
		,'Paid' = cast(sum(isnull(tCR.toAmountFiat,0)) as numeric(9,2))
		,'Past Due' = 0
		,'Received' = cast(sum(isnull(tIncomeCR.toAmountFiat,0)) as numeric(9,2)) 
		,'Profile' = pCR.name
		,'kWUsed' = cast(sum(kw) as numeric(18,2))
	from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
		inner join customer c on c.id = appn.customerID 
		inner join users u on u.id = c.masterUserID
		inner join customerNftLocation loc on loc.id = n.locationID 
		inner join nftIncomeDistributionFees dist on n.id = dist.nftID and dist.feeTypeID = 2
		inner join (select min(id) 'id', externalPrivateInvoiceID from transactions group by externalPrivateInvoiceID) tPrep on tPrep.id = dist.feeTransactionID  
		inner join payoutInvoice i on i.id = tPrep.externalPrivateInvoiceID 
		--left join customerApp appCCR on appCCR.customerID = appN.customerID and appCCR.deleteDate is null and appCCR.archiveDate is null and appCCR.bankName = 'BBWCR'
		--left join customerApp appVCR on appVCR.customerID = @customerID and appVCR.deleteDate is null and appVCR.archiveDate is null and appVCR.bankName = 'BBWCR'
		inner join transactions tCR on tCR.externalPrivateInvoiceID = i.id and tCR.customerID = c.id and tCR.confirmStatus not in (3,8) and tCR.type = 6 --and tCR.fromGroupID = appCCR.groupID and tCR.notes like 'hosting%'
		inner join etherToken coinToken on coinToken.coinCode = tCR.toCoinCode and coinToken.network = tCR.network and isnull(coinToken.isCredit,0)=1 and coinToken.coinCode like '%CR'
		inner join (select i2.id, cast(sum(ii2.indexValue) as numeric(18,2)) 'kw' from payoutinvoice i2 inner join payoutInvoiceItem ii2 on i2.id = ii2.invoiceID group by i2.id  ) as indexValues on indexValues.id = i.id 
		left join transactions tIncomeCR on tIncomeCR.externalPrivateInvoiceID = i.id and tIncomeCR.customerID = @customerID and tIncomeCR.type = 1 --and tIncomeCR.fromCoinCode = appCCR.bankName
		left join destinationProfile pCR on tIncomeCR.destinationProfileID = pCR.id 
	where n.customerID = @customerID
		and (@fromDt is null or dist.createDate >= @fromDt)
		and (@toDt is null or dist.createDate < dateadd(day,1,@toDt))
		and (@userID is null or u.id = @userID)
		and (@clientName is null or u.fname like @clientName + '%' or u.lname like @clientName + '%')
	group by u.fname + ' ' + u.lname, n.id, n.name, loc.name,pCR.name,tIncomeCR.fromCoinCode, i.id, n.locationCost 

	union	

	select n.id, u.fname + ' ' + u.lname 'Client', n.name 'NFT', loc.name 'Location', i.id 'invoiceID', n.locationCost
		,'Credits' = 0
		,'Coupons' = cast(sum(isnull(tCP.toAmountFiat,0)) as numeric(9,2))
		,'Balance' = cast(sum(isnull(tCP.toAmountFiat,0)) as numeric(9,2))
		,'Paid' = cast(sum(isnull(tCP.toAmountFiat,0)) as numeric(9,2))
		,'Past Due' = 0
		,'Received' = cast(sum(isnull(tIncomeCP.toAmountFiat,0)) as numeric(9,2)) 
		,'Profile' = pCP.name
		,'kWUsed' = cast(sum(kw) as numeric(18,2))
	from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
		inner join customer c on c.id = appn.customerID 
		inner join users u on u.id = c.masterUserID
		inner join customerNftLocation loc on loc.id = n.locationID 
		left join nftIncomeDistributionFees dist on n.id = dist.nftID and dist.feeTypeID = 2
		left join (select min(id) 'id', externalPrivateInvoiceID from transactions group by externalPrivateInvoiceID) tPrep on tPrep.id = dist.feeTransactionID  
		left join payoutInvoice i on i.id = tPrep.externalPrivateInvoiceID 
		--left join customerApp appCCP on appCCP.customerID = appN.customerID and appCCP.deleteDate is null and appCCP.archiveDate is null and appCCP.bankName = 'BBWCP'
		--left join customerApp appVCP on appVCP.customerID = @customerID and appVCP.deleteDate is null and appVCP.archiveDate is null and appVCP.bankName = 'BBWCP'
		left join transactions tCP on tCP.externalPrivateInvoiceID = i.id and tCP.customerID = c.id and tCP.confirmStatus not in (3,8) and tCP.type = 6 --and tCP.fromGroupID = appCCP.groupID and tCP.notes like 'hosting%'
		inner join etherToken coinToken on coinToken.coinCode = tCP.toCoinCode and coinToken.network = tCP.network and isnull(coinToken.isCredit,0)=1 and coinToken.coinCode like '%CP'
		inner join (select i2.id, cast(sum(ii2.indexValue) as numeric(18,2)) 'kw' from payoutinvoice i2 inner join payoutInvoiceItem ii2 on i2.id = ii2.invoiceID group by i2.id  ) as indexValues on indexValues.id = i.id 
		left join transactions tIncomeCP on tIncomeCP.externalPrivateInvoiceID = i.id and tIncomeCP.customerID = @customerID and tIncomeCP.type = 1 --and tIncomeCP.fromCoinCode = appCCP.bankName
		left join destinationProfile pCP on tIncomeCP.destinationProfileID = pCP.id 
	where n.customerID = @customerID
		and (@fromDt is null or dist.createDate >= @fromDt)
		and (@toDt is null or dist.createDate < dateadd(day,1,@toDt))
		and (@userID is null or u.id = @userID)
		and (@clientName is null or u.fname like @clientName + '%' or u.lname like @clientName + '%')
	group by u.fname + ' ' + u.lname, n.id, n.name, loc.name,pCP.name,tIncomeCP.fromCoinCode, i.id, n.locationCost    
) as combined
	inner join (select nftID, 'units' = count(*), 'power' = avg([power]), 'output' = cast(sum([output]) as decimal(10,4))  from customerNftAsset where deleteDate is null group by nftID) as units on combined.id = units.nftID 
	left join (select i2.id,'Hosting' = sum(case when items2.groupName like 'Management%' then 0 else qty * amountFiat  end)
						,'Management' = sum(case when items2.groupName like 'Management%' then qty * amountFiat else 0 end)
				from payoutInvoice i2 inner join payoutInvoiceitem items2 on items2.invoiceID = i2.id
				where 
						(@fromDt is null or (createDate >= @fromDt))
					and (@toDt is null or (createDate < dateadd(day,1,@toDt) ))
				group by i2.id 
				) as data on data.id = combined.invoiceID 
	left join (select nftid, 'avg' = avg(activeMiners), 'avgHashrate' = cast(avg(hashrate / 1000) as decimal(10,2)) from nftMining.dbo.nftMiningStats where stamp >= @fromDt and stamp <= @toDt group by nftID) stat on combined.id = stat.nftID 
	left join (select nftid, 'hrs' = count(*) 
				from (select nftid, stamp, assetID, 'ct' = count(*) 
				from nftMining.dbo.nftMininStatsWorkers with (NOLOCK)
				where createDate > @fromDt and createDate <  dateadd(day,1,@toDt)  and activestatus in(0,1,2) group by nftid, stamp, assetID ) as prep 
				group by nftid
			  ) as uptime on uptime.nftID = combined.id 
group by Client,NFT,combined.id,Location,Profile,locationCost
GO

ALTER proc [dbo].[spGetNFT]
@depositCustomerID int = null,
@serialNumbers nvarchar(max) = null,
@serialNum nvarchar(100) = null,
@tokenID int = null,
@name nvarchar(100) = null,
@id int = null,
@appID int = null,
@ownerCustomerID int = null,
@ownerCustomerIDs nvarchar(max) = null,
@tagIDs nvarchar(max) = null,
@logicalOperator tinyint = null,
@lockState int = null,
@taskState int = null,
@locations nvarchar(max) = null,
@brands nvarchar(max) = null,
@models nvarchar(max) = null,
@clientApps nvarchar(max) = null,
@assets nvarchar(max) = null,
@assetID int = null,
@searchType tinyint = null,
@searchPhrase nvarchar(max) = null,
@activeStatus nvarchar(max) = null,

@includeHashrate bit = null,
@includeFilters bit = null,
@includeHistory bit = null,
@operatorUerId int = null
as

	declare @msg varchar(100), @timestamp datetime
	set @timeStamp=getdate()

	declare @serials table (serial nvarchar(100))
	declare @assetsIDs table (id int)

	declare @aIDtags table (id int) 
	declare @aIDtags2 table (id int) 

	--declare @aIDhash table (id int, activeStatus tinyint, currentHashrate bigint, avgHashrate bigint)

	declare @nids table (id int)
	declare @aids table (id int, nftID int, activeStatus tinyint, currentHashrate bigint, avgHashrate bigint, upTimeMinutes int, rejectRate decimal(5,3) null, lastShare datetime null, reconnects int null)

	if @serialNumbers is not null
		insert into @serials (serial)
		select value from string_split(@serialNumbers,',')

	if @assets is not null
		insert into @assetsIDs (id)
		select cast(value as int) from string_split(@assets,',')


	if @tagIDs is not null
	begin
		--get all assets for all tags
		declare @tID int
		declare cur CURSOR FORWARD_ONLY FOR 
			SELECT cast(value as int) from string_split(@tagIDs,',')
		open cur
		FETCH NEXT FROM cur into @tID
		WHILE @@FETCH_STATUS = 0
		BEGIN		
			insert into @aIDtags 
			select assetID 
			from nftTag where tagID = @tid

			FETCH NEXT FROM cur into @tID
		end
		close cur
		deallocate cur

		--segment tags by logical operator
		declare @totalTags int
		select @totalTags = (SELECT count(*) from string_split(@tagIDs,','))
		if @logicalOperator = 1 -- AND
			insert into @aIDtags2
			select distinct id
			from @aIDtags 
			group by id
			having count(*) = @totalTags 
		else if @logicalOperator = 3 --NOT
			insert into @aIDtags2
			select distinct c.id
			from customerNftAsset c left join @aIDtags as ids on c.id = ids.id
			where ids.id is null
			and c.deleteDate is null
		else if @logicalOperator = 2 --OR
			insert into @aIDtags2
			select distinct id
			from @aIDtags 
	end

	/*
	insert into @aIDhash
	select a.id, case 
				when max(wLong.assetID) is null and max(wShort.assetID) is null then 0 --unknown
				when max(wShort.assetID) is not null and avg(wShort.hourHashrate) < avg(wVeryLong.hourHashrate) * .8 then 2 --partial 
				when min(isnull(wShort.assetID,0)) is null and max(isnull(wMed.assetID,0)) is not null then 3 --interruption
				when min(isnull(wShort.assetID,0)) is null and max(isnull(wMed.assetID,0)) is null then 4 --inactive
				else 1 --active
			 end
			,avg(wShort.hourHashrate),avg(wLong.hourHashrate)
	from customerNftAsset a 
		left join (select assetID, max(createDate) dt from nftMininStatsWorkers group by assetID) as wShortPrep on a.id = wShortPrep.assetID 
		left join nftMininStatsWorkers wShort on wShort.createDate = wShortPrep.dt and wShort.assetID = wShortPrep.assetID and a.id = wShort.assetID 
		left join nftMininStatsWorkers wMed on wMed.createDate > dateadd(hour,-1,getdate()) and  a.id = wMed.assetID 
		left join nftMininStatsWorkers wLong on wLong.createDate > dateadd(hour,-3,getdate()) and  a.id = wLong.assetID 
		left join nftMininStatsWorkers wVeryLong on wVeryLong.createDate > dateadd(day,-3,getdate()) and a.id = wVeryLong.assetID 
	group by a.id
	*/

		set @msg = 'b - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

	select nftID, max(createDate) 'dt' 
	into #workerstats
	from nftMining.dbo.nftMininStatsWorkers with (NOLOCK)
	where createdate > dateadd(week,-1,getdate())
	group by nftID

		set @msg = 'b1 - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

	insert into @aids (id,nftID,activeStatus,currentHashrate,avgHashrate,upTimeMinutes,rejectRate, lastShare, reconnects) 
	SELECT a.id, n.id,isnull(w.activeStatus,0), max(w.hourHashrate), max(w.hour3Hashrate),max(w.upTimeMinutes), max(rejectRate), max(lastShare), max(reconnects)
	FROM customerNft n inner join customerNftAsset a on n.id = a.nftID 
		inner join customerAppNft app on n.id = app.nftID 
		left join @aIDtags2 as tags on a.id = tags.id 
		left join #workerstats as dts on n.id = dts.nftID 
		left join nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) on w.assetID = a.id and w.createDate = dts.dt 
		left join customerNftAssetLock l on a.id = l.assetID 
		left join helpDeskTasks task on a.id = task.assetID and task.createDate > dateadd(month,-2,getdate()) and task.platformID = 1
		left join helpDeskTasks ticket on a.id = ticket.assetID and ticket.createDate > dateadd(month,-2,getdate()) and ticket.platformID != 1
		left join @serials serials on serials.serial = a.serialNumber 
		left join @assetsIDs aIds on aIds.id = a.id
	where
		a.deleteDate is null
		and (@serialNum is null or a.serialNumber = @serialNum)
		and (@id is null or n.id = @id)
		and (@tokenID is null or n.contractTokenID = @tokenID)
		and (@name is null or n.name = @name)
		and (@serialNumbers is null or serials.serial is not null)
		and (@appID is null or app.appID = @appID)
		and (@depositCustomerID is null or n.customerID = @depositCustomerID)
		and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
		and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
		and (@tagIDs is null or tags.id is not null)
		and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
		and (@brands is null or a.brand in (select value from string_split(@brands,',')))
		and (@models is  null or a.name in (select value from string_split(@models,',')))
		and (@clientApps is null or n.id in (select nftID from customerNftDepositApps where appID in (select cast(value as int) from string_split(@clientApps,','))))
		and (@assetID is null or a.id = @assetID)
		and (@assets is null or aIds.id is not null)
		and (@activeStatus is null or isnull(activeStatus,0) in (select cast(value as int) from string_split(@activeStatus,',')))
		and (@searchType is null 
				or (@searchType in(0,1) and (a.name like @searchPhrase + '%' or a.brand like @searchPhrase + '%'))
				or (@searchType in(0,2) and cast(a.output as nvarchar(20)) like @searchPhrase + '%')
				or (@searchType in(0,3) and a.address like @searchPhrase + '%')
				or (@searchType in(0,4) and (a.ipAddress like @searchPhrase + '%' or a.macAddress like @searchPhrase + '%'))
				or (@searchType in(0,5) and a.internalName like @searchPhrase + '%')
				or (@searchType in(0,9) and (a.serialNumber like @searchPhrase + '%' or a.psuSerialNumber like @searchPhrase + '%'))
				or (@searchType in(0,10) and a.poID like @searchPhrase + '%')
				or (@searchType in(0,11) and a.soID like @searchPhrase + '%')
			)
		and (@lockState is null
				or (@lockState = 1 and l.lockBy is null) --not locked
				or (@lockState = 2 and l.lockBy = @operatorUerId) --locked by me
				or (@lockState = 3 and l.lockBy is not null) --locked by anybody
				or (@lockState = 4 and l.lockBy is not null and l.lockBy != @operatorUerId) --locked by me
			)
		and (@taskState is null
				or (@taskState = 1 and task.id is null) --no task
				or (@taskState = 2 and task.id is not null and task.closeDate is null) --open task
				or (@taskState = 3 and task.id is not null and task.closeDate is not null) --closed task
				or (@taskState = 4 and ticket.id is not null and task.closeDate is null) --open ticket
				or (@taskState = 5 and ticket.id is not null and task.closeDate is not null) --closed ticket
			)
	group by a.id, n.id,isnull(w.activeStatus,0)

	set @msg = 'c - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @id is not null --during nft create process assets might not be available yet
		insert into @nids select @id
	else
		insert into @nids
		SELECT distinct nftID 
		FROM @aids 


	SELECT n.id,n.createDate,n.startDate,n.type,n.tokenID,n.contractTokenID,n.contractAddress,n.mintTaskID,
		n.name,n.serviceAppID,n.serviceFee,n.vendorAppID,vApp.customerid 'vendorCustomerID', n.vendorFees, n.harvestData,
		loc.name 'locationName',locationCost,loc.basePriceMarketPairID, 'locationID' = loc.id, 
		n.harvestData,
		n.grossFee, n.grossWallet 
	FROM customerNft n inner join @nids as ids on n.id = ids.id
		inner join customerNftLocation loc on loc.id = n.locationID  
		left join customerapp vApp on vApp.id = n.vendorAppID 

	select dApps.nftID, dApps.depositAppID, dApp.bankID, dApp.bankName  
	from customerNftDepositApps dApps inner join @nids as ids on dApps.nftID = ids.id
		left join customerapp dApp on dapp.id = dApps.depositAppID 

	set @msg = 'd - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	SELECT 'id' = a.nftID,
		'assetID' = a.id,
		a.serialNumber,
		a.brand, 
		a.name,
		a.description,
		'MinerName' = a.internalName,
		'MinerPower' = a.power,
		'OutputTH' =  a.output,
		a.address,
		a.createDate,
		a.internalName,
		a.ipAddress,
		a.macAddress,
		a.psuSerialNumber,
		ids.activeStatus,
		ids.currentHashrate,
		ids.avgHashrate,
		ids.upTimeMinutes,
		ids.rejectRate,
		ids.lastShare,
		ids.reconnects,
		l.lockBy,
		'lockByName' = u.fname + ' ' + u.lname, 
		l.lockByDate,
		'versionStamp' = convert(bigint,l.versionStamp),
		'locationId' = loc.id,
		'locationName' = loc.name,
		a.hostingType,
		a.sellerwarrantydate,
		a.manufwarrantydate,
		a.algorithm,
		a.errorID,
		a.stageID,
		a.managementID,

		a.unitCost,
		a.unitCostFinal,
		a.purchaseDate,
		a.purchasePO,
		a.poID,
		a.soID,
		a.shipDate,
		a.orderDate,
		a.deliveryDate,
		a.soIDqty 
	FROM customerNftAsset a
		inner join @aids as ids on a.id = ids.id
		inner join customerNft n on n.id = a.nftID 
		inner join @nids nid on nid.id = n.id
		inner join customerNftLocation loc on loc.id = n.locationID  
		--inner join @aIDhash as h on a.id = h.id 
		left join customerNftAssetLock l on a.id = l.assetID 
		left join users u on l.lockBy = u.id 

	set @msg = 'e - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	SELECT n.id, n.preferredFeeAccountID, n.nftID, n.customerID,n.appID,n.ownership, n.createDate , c.coinCode,c.fiatCode, c.name, 'user' = u.fname + ' ' + u.lname
	from customerAppNft n inner join @nids ids on n.nftID = ids.id 
		inner join customer c on c.id = n.customerID 
		inner join users u on c.masterUserID = u.id

	SELECT n.id,
		fees.value('(Description/text())[1]', 'nvarchar(100)') AS Description,
		fees.value('(valueP/text())[1]', 'money') AS valueP,
		fees.value('(valueF/text())[1]', 'money') AS valueF
	FROM customerNft n
		inner join @nids as ids on n.id = ids.id
		cross apply vendorFees.nodes('/ArrayOfNFTFeeDetail/NFTFeeDetail') AS a(fees)

	set @msg = 'f - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	SELECT n.id,
		fees.value('(name/text())[1]', 'nvarchar(100)') AS name,
		fees.value('(value/text())[1]', 'decimal(8,4)') AS value
	FROM customerNft n
		inner join @nids as ids on n.id = ids.id
		cross apply vendorFees.nodes('/ArrayOfNFTFeeDetail/NFTFeeDetail/extras/NFTFeeDetailExtra') AS a(fees)

	select t.assetID,t.tagID, ts.tag, ts.color, ts.icon, ts.dueDate
	from nftTag t inner join customerNftAsset a on t.assetID = a.id 
		inner join @aids as ids on a.id = ids.id
		inner join nftTags ts on ts.id = t.tagID 

	select b.*
	from customerNftPendingBalance b
		inner join @nids as ids on b.nftID  = ids.id
		
	select att.id, att.type, att.nftId, att.assetID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
	from customerNftAttachment att 
		inner join @nids as ids on att.nftID = ids.id
		inner join users u on u.id = att.createBy 
	where att.deleteDate is null
	UNION
	select att.id, att.type, att.nftId, att.assetID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
	from customerNftAttachment att 
		inner join @aids ids on ids.id = att.assetID
		inner join users u on u.id = att.createBy 
	where att.deleteDate is null

	set @msg = 'g - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @includeHashrate=1
		select a.id, stamp, 'workerName' = a.internalName,  'hashrate' = avg(isnull(hourHashrate,0) / 10000000) * 10000000, 'minHashrate' = min(hourHashrate)
		from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) inner join customerNftAsset a on a.id = w.assetID 
			inner join @aids as ids on a.id = ids.id
		where stamp >= dateadd(HOUR,-72,getdate())
		group by  a.id, a.internalName, stamp
		order by  a.id, a.internalName, stamp
	else
		select null 'id' where 1=0

	if @includeFilters=1
	begin
		select distinct type=1,brand 'id', brand 'value','parent'='','tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
		where isnull(brand,'') != ''
			and (@depositCustomerID is null or n.customerID = @depositCustomerID)
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and a.deleteDate is null
		union

		select distinct type=2,a.name 'id',a.name 'value','parent'=brand,'tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
		where isnull(brand,'') != ''
			and (@depositCustomerID is null or n.customerID = @depositCustomerID)
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and a.deleteDate is null
		union

		select distinct type=3,cast(loc.id as varchar(50)), loc.name 'value','parent'='','tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
			inner join customerNftLocation loc on loc.id = n.locationID  
		where 
			(@depositCustomerID is null or n.customerID = @depositCustomerID)
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and a.deleteDate is null
			and loc.hostingSpaces > 0
		union

		select distinct type=4,cast(c.id as varchar(20)), 'value' = isnull(clientAdd.name,c.name  ) , 'parent'='','tag2'=u.fname + ' ' + u.lname
		from customerApp app 
			inner join customerNftDepositApps dApps on dApps.depositAppID = app.id 
			inner join customerNft n on n.id = dApps.nftID 
			inner join customerNftAsset a on n.id = a.nftID 
			inner join customerAppNft an on n.id = an.nftID 
			--inner join customerNftLocation loc on loc.id = n.locationID  
			inner join customer c on c.id = an.customerID 
			inner join users u on c.masterUserID = u.id 
			left join customerApp clientApp on clientApp.id = an.appID 
			left join destinationProfile clientP on clientP.customerID = @depositCustomerID and clientP.incomingWallet = clientApp.bankID 
			left join customerAddress clientAdd on clientAdd.id = clientP.addressID 
		where 
			(@depositCustomerID is null or n.customerID = @depositCustomerID)
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)

			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and a.deleteDate is null

	end
	else
		select null 'type' where 1=0

	set @msg = 'h - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @includeHistory=1
	begin
		select h.id,h.assetID, h.changeType, h.createDate, 'createBy' = u.fname + ' ' + u.lname, notes, h.changeReason, h.oldValue,h.newValue--, h.cost , h.fromAddress, h.toAddress, h.poNumber, h.salesNumber, h.shippingCost, h.taxCost, h.trackingNumber 
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID 
			left join users u on u.id= h.createBy
		where h.createDate > dateadd(month,-6,getdate())
			and systemLock is null
		order by h.createDate desc

		select att.id, att.type, att.nftId, att.historyID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID
		inner join customerNftAttachment att on h.id = att.historyID 
		inner join users u on u.id = att.createBy 
		where att.deleteDate is null
		order by att.createDate desc

		select t.assetID, 'createBy' = u.fname + ' ' + u.lname,t.createDate,t.closeDate,'title' = t.summary, t.url, t.platformID
		from helpDeskTasks t inner join @aids ids on ids.id = t.assetID 
			left join users u on u.id= t.createBy
		where t.createDate > dateadd(month,-6,getdate())
		order by t.createDate desc
	end
	else
	begin
		select 'id'=h.assetID,h.assetID, 'ct'=count(*) 
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID --id=hassetID is dummy data to make it unique
		where h.createDate > dateadd(month,-6,getdate())
			and systemLock is null
		group by h.assetID 

		select att.historyID, 'ct'=0
		from customerNftAttachment att
		where 1=0
		
		select t.assetID, 'ct'=0,
			'ctTask'= sum(case when t.platformID=1 then 1 else 0 end),
			'ctTicket' = sum(case when t.platformID !=1 then 1 else 0 end)
		from helpDeskTasks t inner join @aids ids on ids.id = t.assetID 
		where t.createDate > dateadd(month,-6,getdate())
		and t.closeDate is null
		group by t.assetID 
	end

	drop table #workerstats 
GO


ALTER proc [dbo].[spLoginUser]

	@username nvarchar(100)=null,
	@password nvarchar(100)=null,
	@biometricID NVARCHAR(128) = NULL,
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
else if @biometricID is not null and (select count(1) from userCredential where id = @biometricID and userId = @id) = 0
	set @status = 2  --invalid credentials
else if @biometricID is null and (select count(1) from users where username = @username and password = @password and deleteDate is null) = 0
	set @status = 2  --invalid credentials
else if (select count(1) from ipControl where userid= @id) > 0 and (select count(1) from ipControl where userid= @id and ipAddress = @ipAddress and whiteList = 1)  = 0
	set @status = 3 --bad IP
else if (select count(1) from userCustomer uc inner join customer c on c.id = uc.customerID where uc.userID = @id and c.themeID = @themeID) = 0
	set @status = 2  --wrong theme access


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
			   ,[allowNftAssets]
			   ,[allowNftAssetsEdit] 
			   ,[allowReportPL]
	           ,[allowReportTransactions]
			   ,[allowAccounts]
			   ,[allowTransferRules]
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
			allowInternalInvoices,
			allowNftAssets,
			allowNftAssetsEdit,
			allowReportPL,
			allowReportTransactions,
			allowAccounts,
			allowTransferRules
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
	select isnull(@id,0),getdate(),@ipAddress, @status, @username, case when @status != 2 then '' else @clearPass + '~' + case when @biometricID is not null then 'biometric' else @password end end, @themeID,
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
	th.url 'themeURL',
	--'serviceWallet' = appService.bankID,
	--'feeServiceWallet' = appFee.bankID, 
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
	allowNftAssets,
	allowNftAssetsEdit,
	allowReportPL,
	allowReportTransactions,
	allowMasterUsers,
	allowMasterKYC,
	allowMasterTransactions,
	allowAccounts,
	allowTransferRules,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	--'exchangeApiKey' = binanceApps.apiKey,
	--'exchangeSecretKeyID' = binanceApps.secretKeyID,
	--'exchangeProxy' = binanceApps.proxy,
	--'exchangeApiKeyA' = binanceAppsA.apiKey,
	--'exchangeSecretKeyIDA' = binanceAppsA.secretKeyID,
	--'exchangeProxyA' = binanceAppsA.proxy,
	--'secretKeyID' = coinbaseApps.secretKeyID,
	--'apiKey' = coinbaseApps.apiKey,
	--'proxy' = coinbaseApps.proxy,
	'kycApprove' = kyc.approveDate,
	'kycID' = kyc.id,
	'kycMasterUserBlock' = masterU.kycBlockLevel,
	'masterUserBlock' = masterU.blockLevel,
	'masterCustomerID' = th.masterCustomerID
from customer c 
	inner join theme th on th.id = c.themeID 
	--inner join vCustomerApp appService on appService.groupID = th.serviceAppGroupID 
	--inner join vCustomerApp appFee on appFee.groupID = th.feeServiceAppGroupID 
	inner join userCustomer uc on c.id = uc.customerID 
	--inner join walletBlocks b on c.id = b.customerID and blockchain ='ETH'
	inner join users masterU on masterU.id =  c.masterUserID 
	--left join (select customerID,apiKey,secretKeyID,zi.proxy 
	--				from customerApp 
	--					left join proxyZoneItem zi on customerApp.proxyID = zi.id 
	--				where customerApp.id in (select min(id) id from customerApp where exchangeID = 1 and locked = 1 and lockedType = 1 and deleteDate is null group by customerID)) as binanceApps on c.id = binanceApps.customerID 
	--left join (select customerID,apiKey,secretKeyID,zi.proxy 
	--				from customerApp 
	--					left join proxyZoneItem zi on customerApp.proxyID = zi.id 
	--				where customerApp.id in (select min(id) id from customerApp where exchangeID = 1 and locked = 1 and lockedType = 2 and deleteDate is null group by customerID)) as binanceAppsA on c.id = binanceAppsA.customerID 
	--left join (select customerID,apiKey,secretKeyID,zi.proxy 
	--				from customerApp 
	--					left join proxyZoneItem zi on customerApp.proxyID = zi.id 
	--				where customerApp.id in (select min(id) id from customerApp where exchangeID = 2 and deleteDate is null group by customerID)) as coinbaseApps on c.id = coinbaseApps.customerID 


	left join kycField kyc on c.id = kyc.customerID
where @status=0 and uc.userID = @id
and c.deleteDate is null and c.inactiveDate is null
order by c.name 



select u.* 
	,'kycApprove' = kyc.approveDate 
	,'kycID' = kyc.id 
	,'lastCustomerID' = (select top 1 case when details in ('session expired') then customerID else null end
						from globalStaffingAudit.dbo.eventLog 
						where createdBy = @id
						and typeID = 9
						order by dt desc)
	,biometric.ct 			
from users u left join kycField kyc on u.id = kyc.userID and kyc.customerID is null
left join (select userID, count(*) 'ct' from userCredential group by userID) as biometric on u.id = biometric.userId 
where @status=0 and u.id = @id

--select n.*
--from userCustomerNotification n 
--where @status=0 and userid = @id

select * 
from userDestinationProfile 
where @status=0 and userid = @id
GO

ALTER proc [dbo].[spGetIntermediateProfile]
	@id int
as
	if @id > 0
		select p.*, t.url 'themeURL'  
		from intermediateProfile p inner join theme t on t.id = p.themeid 
		where p.id=@id
	else
		select p.id, p.entryWallet, p.privateKeyID, entryWalletBTC, privateKeyIDBTC, 'lastTransaction' = max(t.dt), tt.url 'themeURL'
		from intermediateProfile p 
			inner join theme tt on tt.id = p.themeid 
			left join intermediateTransaction t on p.id = t.intermediateProfileID 
			left join intermediateBalance b on p.id =  b.profileID 
		where (entryWallet is not null or entryWalletBTC is not null)
	--	and p.id = 22357
		group by p.id, p.entryWallet, p.privateKeyID, entryWalletBTC, privateKeyIDBTC, tt.url
		having 	dateadd(day,2,isnull(max(t.dt), getdate())) < getdate()
			and dateadd(day,5,isnull(max(t.dt), '1/1/2000')) > getdate()
			and dateadd(day,1,isnull(max(b.lastCheckDate), max(t.dt))) < getdate() 
GO

ALTER proc [dbo].[spGetCommission]
@customerID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@forPayout bit = null,
@forDashboard bit = null,
@sourceWallet nvarchar(500) = null
as

if @forPayout = 1
begin
	select com.customerID, 
			round(sum(com.amount),2) 'amount', 
			STRING_AGG(com.id, ',') AS ids, 
			app.bankID, 
			app.bbWallet, 
			th.url 'themeURL',
			min(payoutTransactionID) 'payoutTransactionID', 
			min(p.id) 'incomeProfileID',
			min(p3.addressID) 'incomeAddessID',
			min(p3.publicAddressID) 'incomePublicAddressID',
			th.masterCustomerID,
			pMaster.id 'masterProfileID'
	from commission com
		inner join customer c on c.id = com.customerID 
		inner join theme th on th.id = c.themeID 
		inner join destinationProfile pMaster on pMaster.customerID = th.masterCustomerID and pMaster.incomingTransfer = 1 and pMaster.deleteDate is null
		inner join customerAccount w on com.customerID = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
		left join (select min(id) 'id',customerID from destinationProfile where incomingWallet = @sourceWallet and deleteDate is null group by customerID) as p on com.customerID = p.customerID 
		left join (select min(id) 'id',customerID from destinationProfile where incomingTransfer = 1 and deleteDate is null group by customerID) as p2 on com.customerID = p2.customerID 
		left join destinationProfile p3 on p2.id = p3.id
	where status = 1
	group by com.customerID, app.bankID,app.bbWallet, th.url,th.masterCustomerID,pMaster.id
	having sum(com.amount) > 500

	--select id from destinationProfile where customerid = (select masterCustomerID from config) and incomingTransfer = 1
end
else if @forDashboard = 1
begin
	select 'pending' = isnull((select sum(amount)
						from commission
						where status = 1
						and customerid = @customerID),0),
		   'lifetime' = isnull((select sum(amount)
						from commission
						where status = 2
						and customerid = @customerID),0),
		   'referral' = isnull((select count(*)
						from customer 
						where activeStatus = 1
						and referredby = @customerID),0)
						+
						isnull((select count(*)
						from customer c inner join theme t on t.id = c.themeID
						where t.profitShareCustomerID = @customerID 
						and c.activeStatus = 1),0)
end
else
begin
	select c1.id, c1.name, c1.tag,
		'paid' = sum(case when com.status=2 then com.amount else 0 end),
		'pending' = sum(case when com.status=1 then com.amount else 0 end),
		'transactions' = count(com.id)
	from commission com inner join customer c1 on c1.id = com.customerID 
	where (@customerID is null or c1.id = @customerID)
	and (@fromDt is null or com.createDate >= @fromDt)
	and (@toDt is null or com.createDate <= @toDt)  
	group by c1.id, c1.name, c1.tag
	order by sum(com.amount) desc

	select com.id,com.createDate, com.customerID, com.transactionAmount, com.amount, c.name, com.status
	from commission com left join customer c on c.id = com.transactionCustomerID 
	where (@customerID is null or com.customerID = @customerID)
	and (@fromDt is null or com.createDate >= @fromDt)
	and (@toDt is null or com.createDate <= @toDt)  
	order by com.createDate desc
end
GO

ALTER proc [dbo].[spGetAvailable]
@customerID int,
@walletAddress nvarchar(500),
@coinCode nvarchar(50) = ''
as


select 'availableFiat' = avail.amountFiat,
	'availableCoin' = avail.amountCoin,
	'waitingTransaction' =  avail.amountFiatPending,
	'amountFiatTotal' = avail.amountFiatTotal,
	'interestFiatPending' = avail.interestFiatPending,
	'dt' = avail.dt,
	'amountEarned' = avail.amountEarned
from dbo.ftAvailableBalanaceV2(@customerID, @walletAddress, @coinCode,0) as avail
GO

ALTER proc [dbo].[spGetGasCollection]
@gasPrice money
as
select info.customerID,
	'amount' = info.amount * -1,
	info.dt,
	'walletAddress' = app.bankID,
	'coinCode' = isnull(app.bankName,'USDC'),
	'network' = isnull(app.network,'ETH'),
	'feeServiceWallet' = appFee.bankID,
	ab.amountCoin ,
	'flag' = case 
				when daysWait = 0 then 0
				when dateadd(day,daysWait,info.dt) < getdate() then 1
				when dateadd(day,1,info.dt) < getdate() then 2
			end

from (
		select f.customerID, 'amount' = sum(amount), 'dt' = max(trans.createDate )
		from transactionFees f 
			inner join (select customerID, max(createDate) 'createDate' 
						from transactions 
						where type != 1 and confirmStatus !=3 
						group by customerid) as trans on f.customerID = trans.customerID 
			left join (select distinct customerID 
						from transactions 
						where type = 10 and confirmStatus in (1,4,5,6,7,8)) as sTrans on f.customerID = sTrans.customerID 
		where sTrans.customerID is null
		group by f.customerid
		having sum(amount) < 0
	) as info
	inner join customer c on c.id = info.customerID 
	inner join theme th on th.id = c.themeID 
	inner join customerAccount w on c.id = w.customerID and w.typeID = 1
	inner join vCustomerApp app on w.appGroupID = app.groupID 
	inner join vCustomerApp appFee on appFee.groupID = th.feeServiceAppGroupID 
	cross apply gasStationSetting
	cross apply dbo.ftAvailableBalanaceV2(c.id,app.bankID,app.bankName,0) as ab
where 
	(
	(dateadd(day,daysWait,info.dt) < getdate() and amount < 0 )
	OR
	(dateadd(day,1,info.dt) < getdate() and amount < minAmount)
	)
	and (maxGasCost > @gasPrice or app.bbWallet is not null)
	and (amount * -1) > @gasPrice * 2
	and isnull(app.autoReplinish,0) = 0 --don't clear wallets that marked for defi trading
GO


ALTER proc [dbo].[spGetNFTforFee]
as
	SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED

	declare @msg varchar(100), @timestamp datetime
	set @timeStamp=getdate()

	declare @nfts table (nftID int, customerID int, ownerCustomerID int, totalCoin decimal(38, 18), totalFiat money, 
						lastServiceBillDate datetime, lastVendorBillDate datetime, lastDepositID int, lastDepositDt datetime, extServiceFeeID int, extHostingFeeID int, extHostingFeeMinCoin nvarchar(6), extHostingFeeMaxCoin nvarchar(6),
						prefFromWallet nvarchar(50), prefFromWalletBB nvarchar(50), prefFromCoinCode nvarchar(20), prefFromNetwork nvarchar(20), prefFromAccounID int, prefFromAccountColdStorage nvarchar(50),bb bit )

	declare @distributions table (nftID int,  customerID int, ownerCustomerID int, transactionID int, distributionID int, distributionDt datetime,  bb bit, lastInvoiceDt datetime)

	insert into @distributions 
	select 
		i.tokenId,
		'customerID' = case	
							when i.transactionId != d.transactionId then tC_bb.customerID
							else tC_nonbb.customerID
						end,
		'ownerCustomerID' = n.customerID,
		'transactionID' = case	
							when i.transactionId != d.transactionId then tC_bb.id 
							else tC_nonbb.id
						end,
		d.id,
		d.createDate,
		case	
			when i.transactionId != d.transactionId then 1
			else 0
		end,
		inv.dt 
	from nftIncomeDistribution d 
			inner join nftIncome i on i.id = d.nftIncomeId 
			inner join customerNft n on n.id = i.tokenId 
			inner join (select distinct nftid from customerNftAsset where deleteDate is null) as a on n.id = a.nftID 
			inner join transactions tD on d.transactionId = tD.id
			left join transactions tC_bb on tD.txIDBB = tC_bb.txIDBB and tC_bb.type=1 and tC_bb.confirmStatus != 3
			left join transactions tC_nonbb on d.transactionId = tC_nonbb.id and tC_nonbb.type=1 and tC_nonbb.confirmStatus != 3
			left join (select nftid, 'dt'=cast(max(createDate) as date) from customerNftInvoice inv where createDate > dateadd(day,-7,getdate()) group by nftID) inv on n.id = inv.nftID 
		where feeIssued  is  null
		and d.status = 100
		and harvestData is not null
		and isnull(pauseDate,getdate()) > dateadd(day,-1,getdate())
		and (inv.dt is null or cast(d.createDate as date) > inv.dt)
		and td.fromCoinCode in ('ltc','doge','btc','etc','kas','kda') --ignore all alt-coin deposits

	set @msg = 'a - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	insert into @nfts (nftID,customerID,ownerCustomerID,totalCoin,totalFiat,lastServiceBillDate,lastVendorBillDate,lastDepositID,lastDepositDt,extServiceFeeID,extHostingFeeID,bb)
	select 'nftID' = dist.nftID, dist.customerID, dist.ownerCustomerID,
		'totalCoin'=sum(d.amountCoin), 'totalFiat'=sum(d.amountFiat),
		'lastServiceBillDate' = isnull(
								(select max(f.createDate) from nftIncomeDistributionFees f inner join transactions t on f.feeTransactionID = t.id and t.confirmStatus != 3 and t.customerID = dist.customerID where f.nftID =dist.nftID and f.feeTypeID=1), --new way
								(select max(createDate) from transactions where type = 6 and confirmStatus != 3 and notes like 'service% ' + cast(dist.nftID as varchar(100)) and customerid = dist.customerID) --old way
								),
		'lastVendorBillDate' =  isnull(max(dist.lastInvoiceDt), --invoice way
								isnull(
								(select max(f.createDate) from nftIncomeDistributionFees f inner join transactions t on f.feeTransactionID = t.id and t.confirmStatus != 3 and t.customerID = dist.customerID where f.nftID =dist.nftID and f.feeTypeID=2), --new way
								(select max(createDate) from transactions where type = 6 and confirmStatus != 3 and notes like 'hosting% ' + cast(dist.nftID as varchar(100)) and customerid = dist.customerID) --old way
								) 
								),
		'lastDepositID' = max(dist.transactionID),
		'lastDepositDt' = max(dist.distributionDt),
		'extServiceFeeID' = case when max(dist.transactionID) > max(tService.id) then null else max(tService.id) end,
		'extHostingFeeID' = case when max(dist.transactionID) > max(tHosting.id) then null else max(tHosting.id) end,
		dist.bb 
	from nftIncomeDistribution d 
		inner join @distributions dist on d.id = dist.distributionID 
		left join transactions tHosting on tHosting.parentTransactionID = dist.transactionID and tHosting.notes like 'hosting% ' + cast(dist.nftID as varchar(100)) and tHosting.confirmStatus != 3 and tHosting.id > d.transactionId 
		left join transactions tService on tService.parentTransactionID = dist.transactionID and tService.notes like 'service% ' + cast(dist.nftID as varchar(100)) and tService.confirmStatus != 3 and tService.id > d.transactionId 
	group by dist.nftID, dist.customerID, dist.ownerCustomerID, dist.bb	
		
	set @msg = 'b - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	update @nfts set
		prefFromAccounID = isnull(app.preferredFeeAccountID,fwdApp.id),
		prefFromWallet = isnull(payApp.bankID,fwdApp.bankID), 
		prefFromWalletBB = isnull(payApp.bbWallet,fwdApp.bbWallet), 
		prefFromCoinCode = isnull(payApp.bankName,fwdApp.bankName), 
		prefFromNetwork = isnull(payApp.network,fwdApp.network),
		prefFromAccountColdStorage = isnull(payApp.coldStorageID,fwdApp.coldStorageID)
	from @nfts as ids inner join customerAppNft app on app.customerID = ids.customerID and app.nftID = ids.nftID 
		left join customerAccount acc on acc.id = app.preferredFeeAccountID 
		left join vCustomerApp payApp on payApp.customerID = acc.customerID and payApp.groupID = acc.appGroupID 
		left join vCustomerApp nftApp on nftApp.id = app.appID 
		left join customerTransferRule tr on tr.appGroupID = nftApp.groupID and tr.deleteDate is null and tr.typeID = 1
		left join customerTransferRuleTarget trt on tr.id  = trt.ruleID and trt.deleteDate is null and trt.percentage = 100
		left join vCustomerApp fwdApp on trt.appGroupID  = fwdApp.groupID and fwdApp.exchangeID is null and fwdApp.apiKey is null and fwdApp.bankID is not null and fwdApp.bankName is not null and (fwdApp.secretKeyID is not null or fwdApp.providerData is not null)
		left join customerAccount fwdAcc on fwdApp.groupID = fwdAcc.appGroupID and fwdAcc.deleteDate is null

	update @nfts set
		extHostingFeeMinCoin = c1,
		extHostingFeeMaxCoin = c2
	from 
		(select t.parentTransactionID, min(t.fromCoinCode) c1 , max(t.fromCoinCode ) c2
		from transactions t inner join @nfts nfts on t.parentTransactionID = nfts.lastDepositID and t.notes like 'hosting%' and t.confirmStatus != 3 and t.type = 6
		group by t.parentTransactionID) data 
		inner join @nfts nfts on nfts.lastDepositID =  data.parentTransactionID 

	set @msg = 'c - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	select ids.customerID, u.fname, u.lname, u.emailAddress, u.phoneMobileCountryCode, u.phoneMobile, t.id, t.url      
	from (select distinct customerid from @nfts) ids 
		inner join customer c on c.id = ids.customerID 
		inner join users u on u.id = c.masterUserID 
		inner join theme t on t.id = c.themeID 

	set @msg = 'd - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	select distinct cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.coldStorage 
	from dbo.customerCoinCode cc inner join @nfts nfts on cc.customerID = nfts.customerID 
	inner join etherToken et on cc.coinCode = et.coinCode and cc.network = et.network  

	set @msg = 'e - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	select n.id, n.name, n.serviceFee, n.serviceAppID, 'serviceWallet' = sapp.bankID, 'serviceWalletBB' = sapp.bbWallet, 'serviceCoinCode' = sApp.bankName, 'serviceNetwork' = sApp.network,
			n.vendorFees,n.vendorAppID, 'vendorWallet' = vapp.bankID, 'vendorWalletBB' =vapp.bbWallet, 'vendorCoinCode' = vApp.bankName, 'vendorNetwork' = vApp.network,
			'lastServiceBillDate' = isnull(case when n.startDate > lastServiceBillDate then n.startDate else lastServiceBillDate end ,isnull(n.startDate,n.createDate)),
			'lastVendorBillDate' = isnull(case when n.startDate > lastVendorBillDate then n.startDate else lastVendorBillDate end,isnull(n.startDate,n.createDate)),
			'startDate' = isnull(n.startDate,n.createDate),
			extServiceFeeID,extHostingFeeID,extHostingFeeMinCoin,extHostingFeeMaxCoin,
			nfts.customerID, totalCoin, totalFiat,
			c.fiatCode,
			minter.company,minter.address1,minter.address2,minter.city,minter.state,minter.zip,minter.country,
			locationCost,
			'locHostingCost' = isnull(locHostingCost,0),
			'locOnsiteCost' = isnull(locOnsiteCost,0),
			'locRemoteCost' = isnull(locRemoteCost,0),
			'locAdminCost' = isnull(locAdminCost,0),
			prefFromAccounID,
			prefFromWallet,
			prefFromWalletBB,
			prefFromCoinCode,
			prefFromNetwork,
			prefFromAccountColdStorage,
			'vendorWalletCredit' = cAppCredit.bankID,
			'vendorCustomerID' = vapp.customerID,
			'serviceCustomerID' = sApp.customerID,
			'ownerCustomerID' = nfts.customerid,
			'baseCost' = case when loc.basePriceMarketPairID is null then 0 else isnull(
																				(select avg([close]) 
																					from marketCandle 
																					where pairID = loc.basePriceMarketPairID 
																					and [date] >=  isnull(case when n.startDate > lastVendorBillDate then n.startDate else lastVendorBillDate end,isnull(n.startDate,n.createDate))
																				),-1) end,
			'locationID' = loc.id,
			nfts.bb,
			'lastDepositDt' = cast(nfts.lastDepositDt as date)
	from customerNft n inner join @nfts nfts on n.id = nfts.nftID
		inner join customerNftLocation loc on loc.id = n.locationID 
		inner join customer c on c.id = nfts.customerID 
		inner join customer minter on minter.id = nfts.ownerCustomerID 
		left join customerApp sApp on sApp.id = n.serviceAppID 
		left join customerApp vApp on vApp.id = n.vendorAppID 
		left join (select distinct customerid, bankID from vCustomerApp where isCredit=1) as cAppCredit on n.customerID = cAppCredit.customerID 
	
	set @msg = 'f - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	select nfts.nftID, t.createDate,  t.id, t.fromWallet,t.fromWalletBB,t.fromNetwork,t.fromCoinCode,t.toCoinCode,t.toWallet,t.toWalletBB,t.network,t.toGroupID  
		,'coldStorage' = app.coldStorageID 
		,'forwardBalance' = case when r.id > 0 then 1 else 0 end
	from transactions t 
		inner join @nfts nfts on t.id = nfts.lastDepositID 
		inner join vCustomerApp app on app.groupID = t.toGroupID  
		left join customerTransferRule r on t.toGroupID = r.appGroupID and r.typeID=1
	
	set @msg = 'g - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	declare @stats table (id int)
	insert into @stats
		select max(id) 'id'
		from nftMining.dbo.nftMiningStats ss inner join @nfts nfts on ss.nftID = nfts.nftID 
		where createDate >= isnull(dateadd(day,-1,lastVendorBillDate),dateadd(month,-6,getdate()))
		group by ss.nftID, ss.stamp
	
	set @msg = 'h1 - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	select s.nftID, s.stamp, 'dt'=convert(datetime,Convert(date, s.stamp )), 'hr' = datepart(HOUR,s.stamp), 'active'=activeMiners, 'total'=totalMiners, 'inactive' = s.inactiveWorkers, 'registredWorkers' = w.total, 'hashrate' = isnull(s.hashrate,-1), 'rejectrate' = isnull(s.rejectRate,0)
	from nftMining.dbo.nftMiningStats s inner join @nfts nfts on s.nftID = nfts.nftID 
		inner join @stats as ids on s.id = ids.id 
		left join (select nftID,stamp,count(*) 'total' 
					from nftMining.dbo.nftMininStatsWorkers w inner join @stats ids on ids.id = w.statID 
					where hourHashrate > 0 
					group by nftID,stamp) as w on w.nftID = s.nftID and w.stamp = s.stamp 
	order by s.nftID, s.stamp
	
	set @msg = 'h2 - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()



	select 'nftID' = i.tokenId, d.id 
	from nftIncomeDistribution d 
		inner join nftIncome i on i.id = d.nftIncomeId 
		inner join @nfts nfts on i.tokenId = nfts.nftID 
	where feeIssued is null
	--and d.createDate < Convert(date, getdate() )

	
	set @msg = 'i - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	SELECT a.[nftID]
		  ,[serialNumber]
		  ,[internalName] 'minerName'
		  ,[power] 'minerpower'
		  ,[output] 'outputTH'
	from customerNftAsset a
		inner join @nfts as ids on a.nftID = ids.nftID
	where a.deleteDate is null
	
	set @msg = 'j - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()


	select app.customerID, app.bankID, app.bankName, app.groupID
		,'balance' = b.amountCoin 
	from customerapp app inner join customer c on c.id = app.customerID
		inner join @nfts as ids on ids.customerID = c.id 
		inner join etherToken t on t.coinCode = app.bankName and t.isCredit = 1
		cross apply dbo.ftAvailableBalanaceV2(app.customerID,app.bankID,app.bankName,0) b
	
	set @msg = 'k - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()


	select s.nftID,max(stamp) 'stamp' from nftMining.dbo.nftMiningStats s
		inner join @nfts as ids on ids.nftID = s.nftID 
	group by s.nftID 
	
	set @msg = 'l - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()


	select s.nftID,avg(hashrate) 'stamp' from nftMining.dbo.nftMiningStats s
		inner join @nfts as ids on ids.nftID = s.nftID 
	where stamp > DATEADD(day,-5,getdate()) and hashrate > 0
	group by s.nftID 
		
	set @msg = 'm - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()
GO

ALTER proc [dbo].[spGetReport]
@type int 
as

if @type = 1 --ledger vs blockchain
begin
	select a.id 'aid', c.id 'cid', c.name 'Customer', cast(cast(a.balanceLastCheckDt as date) as varchar(30)) 'check date', a.balanceLastError 'mismatch' 
	from customerAccount a inner join customer c on c.id = a.customerID 
	where a.typeid=1 and a.balanceLastError != ''
end
else if @type = 2 --gas station balance
begin
	select c.id 'cid', c.name 'Customer', sum(amount) 'balance', cast(cast(max(case when spent < 0 then createDate else null end) as date) as varchar(30)) 'last transaction'
	from transactionFees f inner join customer c on c.id = f.customerID 
	group by c.id, c.name
	order by sum(amount)
end
else if @type = 3 --NFT Distribution
begin
	select --nft.id, inc.amountCoin 'incomeCoin', tInc.id 'incTid', dist.amountCoin 'distCoin',dist.transactionId 'distTid',tHosting.fromAmount 'hostingCoin',tService.fromAmount 'serviceCoin',
		nft.name 'nft', c.name,  cast(cast(inc.createDate as date) as varchar(30)) 'createDate', inc.amountFiat 'incomeFiat',
		dist.amountFiat 'distFiat', 
		 tHosting.fromAmountFiat 'hostingFiat',
		 tService.fromAmountFiat 'serviceFiat'
	from customerNft nft inner join nftIncome inc on nft.id = inc.tokenId 
		inner join nftIncomeDistribution dist on inc.id = dist.nftIncomeId 
		inner join customerApp app on app.id = dist.customerAppID 
		inner join customer c on c.id = app.customerID 
		left join transactions tDist on tDist.id = dist.transactionId 
		left join transactions tInc on tInc.type = 1 and tDist.txIDBB = tInc.txIDBB 
		left join transactions tHosting on tHosting.parentTransactionID = tInc.id and tHosting.notes like 'hosting' and tHosting.confirmStatus != 3
		left join transactions tService on tService.parentTransactionID = tInc.id and tService.notes like 'service' and tService.confirmStatus != 3
	where dist.createDate >= dateadd(month,-2,getdate())
	order by inc.createDate 
end
else if @type = 4 --running totals
begin
	declare @fromDt datetime = dateadd(month,-2,getdate()),
			@toDt datetime = getdate()

	select countryCode, count(userid) 'users' 
	from kycField 
	where approveDate is not null and approveDate >= '4/11/2022'
	group by countryCode
	order by 1

	select countryCode
		,DATEADD(dd, 7-(DATEPART(dw, convert(date,approveDate))), convert(date,approveDate)) 'weekEnd'
		, count(userid)
			+ (select count(userid) from kycField where countryCode = k.countryCode and convert(date,approveDate) <= DATEADD(dd, 7-(DATEPART(dw, convert(date,k.approveDate))), convert(date,k.approveDate)))  'users' 
	from kycField k
	where approveDate is not null 
	group by countryCode, DATEADD(dd, 7-(DATEPART(dw, convert(date,approveDate))), convert(date,approveDate))
	order by 1,2

	select kyc.countryCode,
		'in-EUR' = sum(case when t.customerid != 33 and type in (1) then toAmountFiat else 0 end),
		'out-EUR' = sum(case when t.customerid != 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end),
		'cochainIn-EUR' = sum(case when t.customerid = 33 and type in (1) then toAmountFiat else 0 end),
		'cochainOut-EUR' = sum(case when t.customerid = 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end)
	From transactions t 
		inner join customer c on c.id = t.customerID 
		inner join kycField kyc on kyc.userID = c.masterUserID 
	where t.createDate >= '4/11/2022'
	and confirmStatus=2 and type not in (8)
	and (kyc.approveDate is not null or c.id = 33)
	group by kyc.countryCode 
	order by 1

	select kyc.countryCode,
		'weekStart' = DATEADD(dd, -(DATEPART(dw, convert(date,t.createDate))-1), convert(date,t.createDate)),
		'weekEnd' = DATEADD(dd, 7-(DATEPART(dw, convert(date,t.createDate))), convert(date,t.createDate)),
		'in-EUR' = sum(case when t.customerid != 33 and type in (1) then toAmountFiat else 0 end),
		'out-EUR' = sum(case when t.customerid != 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end),
		'cochainIn-EUR' = sum(case when t.customerid = 33 and type in (1) then toAmountFiat else 0 end),
		'cochainOut-EUR' = sum(case when t.customerid = 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end)
	From transactions t 
		inner join customer c on c.id = t.customerID 
		inner join kycField kyc on kyc.userID = c.masterUserID 
	where t.createDate >= @fromDt and t.createDate < @toDt 
	and confirmStatus=2 and type not in (8)
	and (kyc.approveDate is not null or c.id = 33)
	group by kyc.countryCode ,
		DATEADD(dd, -(DATEPART(dw, convert(date,t.createDate))-1), convert(date,t.createDate)),
		DATEADD(dd, 7-(DATEPART(dw, convert(date,t.createDate))), convert(date,t.createDate))
	order by 1,2

	select sum(avail.amountCoin) 'coin', bankName 
	from customerapp app
		cross apply dbo.ftAvailableBalanaceV2(app.customerID,app.bankID,app.bankName,0) avail
	where customerId in (select id from customer where id !=33 and  masterUserID in (select userid from kycField where approveDate is not null))
	and deleteDate is null
	and exchangeID is null
	and plaidID is null
	and investTypeID is null
	and (secretKeyID is not null or providerId = 1)
	and bankName != ''
	group by bankName 
	order by 1
end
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

ALTER PROC [dbo].[spGetCustomers]
	@getAll as integer=1,
	@masterOnly bit = null,
	@id int = null,
	@includeBalances bit = null,
	@ids nvarchar(max) = null,
	@pendingTransactionsOnly bit = null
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
	from customer c inner join customerAccount w WITH(NOLOCK) on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
		left join (select distinct masterCustomerID from theme) th on c.id = th.masterCustomerID 
	where (@getAll>0 or (((DATALENGTH (app.bankID)>0 and DATALENGTH (app.secretKeyID)>0) or app.providerId = 1) ))
	and (@masterOnly is null or th.masterCustomerID is not null)
	and ((@id is null and c.id > 1) or c.id = @id)
	and (@masterOnly is not null or @ids is null or c.id in (select id from @idTable))
	and c.deleteDate is null
	and inactiveDate is null
	and (@pendingTransactionsOnly is null or c.id in (	select distinct customerID 
														from transactions t inner join customer c on c.id = t.customerID 
														where t.confirmStatus in (1,4,5,6,7,8,9)
														and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
														and c.inactiveDate is null and c.deleteDate is null) )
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
		from CustomerApp app inner join  (select distinct appGroupID from customerAccount WITH(NOLOCK) where typeID = 1 and deleteDate is null) as a on a.appGroupID = app.groupID 
		cross apply @customerSubject s
		where app.deleteDate is null
		and (exchangeId is not null or (exchangeId is null and bankName !=''))
		group by s.customerID, app.groupID 



	select c.*,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	'serviceWallet' = appService.bankID,
	'serviceKeyID' = appService.secretKeyID,
	'feeServiceWallet' = appFee.bankID, 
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
	inner join vCustomerApp appService on appService.groupID = th.serviceAppGroupID 
	inner join vCustomerApp appFee on appFee.groupID = th.feeServiceAppGroupID 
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

	select cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.coldStorage, et.preserveWallet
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
		,app.coldStorageID
		,app.coldStorageData
		,app.coldStorageApproveBy
		,app.approveDate 
		,app.gasReplenishAppGroupID
		,app.intermediateWallet
		,app.intermediatePKID
		,'gasReplenishAppID' = gas.id 
		,'coinAmount1day' = 0 
		,'fiatAmount1day' = 0
		,'startAmountFiat1day' = 0 
		,'startAmountCoin1day' = 0
		,'endAmountFiat1day' = 0
		,'endAmountCoin1day' = 0
		,'coinAmount1month' = 0
		,'fiatAmount1month' = 0
		,'startAmountFiat1month' = 0
		,'startAmountCoin1month' = 0
		,'endAmountFiat1month' = 0
		,'endAmountCoin1month' = 0
		,'lastTransDt' = null

	from customerAccount w WITH(NOLOCK) 
		inner join @customerSubject s on ((s.runBatch = 1 and w.typeID = 1) or w.customerID = s.customerID )
		inner join @apps apps on apps.groupID = w.appGroupID 
		inner join vCustomerApp app on apps.appID = app.id 
		left join vCustomerApp gas on app.gasReplenishAppGroupID = gas.groupID  
		left join etherToken t on app.bankName = t.coinCode and app.network=t.network and isnull(app.bbWallet,'') != ''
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

ALTER proc [dbo].[spSaveNFT]
@id int,
@type int = null,
@tokenID int = null,
@contractTokenID int = null,
@contractAddress nvarchar(64) = null,
@mintTaskID int = null,
@depostAppIDs nvarchar(max) = null,
@name nvarchar(200) = null,
@details xml = null,
@vendorAppID int = null,
@vendorFees xml = null,
@harvestData xml = null,
@bbWallets nvarchar(max) = null,
@startDate datetime = null,
@locationName nvarchar(150) = null,
@locationID int = null,
@locHostingCost decimal(38,12)=null,
@locRemoteCost decimal(38,12)=null,
@locOnsiteCost decimal(38,12)=null,
@locAdminCost decimal(38,12)=null,
@customerID int = null
as

if @id <= 0
begin
	if @vendorAppID is null and @vendorFees is not null
	begin
		if @type in (1,2,3) --mining
		begin
			--ezBlockchain gross services bbBTC wallet
			select @vendorAppID = id from customerapp where customerid = @customerID and name = 'Gross Services' and bankName = 'USDC' and bbWallet is not null
		end
	end 
	declare @serviceFee decimal(8,4), @serviceAppID int
	if @type in (1,2,3) --mining.  attach to cochain
	begin
		select @serviceFee=0,@serviceAppID=id from customerapp where customerid = @customerID and name = 'NFT Services' and bankName = 'BTC' and bbWallet is not null
		if @serviceAppID is null
			select @serviceFee=0, @serviceAppID= @vendorAppID
	end

	if @serviceAppID is null or @vendorAppID is null
		THROW 50000,'Service App and Vender App must be defined',1

	if isnull(@locationID,0)=0 and @locationName != ''
		select @locationID = id from customerNftLocation where name = @locationName 
	if isnull(@locationID,0)=0
		THROW 50000,'Location not supplied',1

	if @details is not null
	begin
		if exists (select 1 from customerNftAsset a inner join
						(SELECT assets.value('(SerialNumber/text())[1]', 'nvarchar(100)') AS SerialNumber
						FROM  @details.nodes('/ArrayOfNFTAsset/NFTAsset') AS a(assets)) as data on a.serialNumber = data.SerialNumber
					where a.deleteDate is null
					)
					
			THROW 50000,'One or more serial numbers already exists',1
		if exists (select * from 
						(SELECT assets.value('(SerialNumber/text())[1]', 'nvarchar(100)') AS SerialNumber,
							assets.value('(MinerPower/text())[1]', 'decimal(38,12)') AS MinerPower
						FROM  @details.nodes('/ArrayOfNFTAsset/NFTAsset') AS a(assets)) as data
						WHERE data.MinerPower > 5)
			THROW 50000,'One or more items have wrong power consumption',1
	end

	if @tokenID is null and exists(select 1 from customerNft where tokenID is null and type=@type and name=@name and locationID = @locationID and customerID = @customerID)
	begin --recover newly created record in case there was a crash
		select @id = id from customerNft where tokenID is null and type=@type and name=@name and locationID = @locationID and customerID = @customerID
	end
	else
	begin
		insert into customerNft (createDate,type,tokenID, contractTokenID,contractAddress,mintTaskID,name,vendorAppID,vendorFees,serviceFee,serviceAppID,startDate,locationId,locHostingCost,locRemoteCost,locOnsiteCost,locAdminCost, customerID, harvestData )
		select getdate(), @type, @tokenID, @contractTokenID, @contractAddress, @mintTaskID, @name, @vendorAppID,@vendorFees,@serviceFee,@serviceAppID,@startDate,@locationID,@locHostingCost,@locRemoteCost,@locOnsiteCost,@locAdminCost, @customerID, @harvestData
	
		select @id = SCOPE_IDENTITY()  
	end

	if isnull(@depostAppIDs,'') != ''
		insert into  customerNftDepositApps (nftID,depositAppID,hostingFee) 
		select @id, 
			value, 
			null
		from string_split(@depostAppIDs,',')

	if @id > 0
	begin
		if @bbWallets is not null and @vendorFees is not null
		begin
			declare @masterCustomerID int, @masterAddressID int, @masterCustomerName nvarchar(200)
			select @masterCustomerID = masterCustomerID 
			from theme
			where id = (select themeID from customer where id = @customerID)

			select @masterCustomerName = name from customer where id = @masterCustomerID 

			insert into customerAddress(customerID, company, name,createDate,type) 
			select @masterCustomerID,'nft fee - ' + @masterCustomerName,'nft fee - ' + @masterCustomerName,getdate(),1

			select @masterAddressID = SCOPE_IDENTITY()

			insert into destinationProfile(customerID,addressID,profileType,name,createDate,destinationWallet,incomingWallet,toCoinCode)      
			select @masterCustomerID,@masterAddressID,1,'client nft - ' + @name,getdate(),
				left(value,charindex('^',value,0)-1), 
				left(value,charindex('^',value,0)-1), 
				SUBSTRING(value, charindex('^',value,0)+1,20)
			from string_split(@bbWallets,',')
		end

		if @details is not null
		begin
			insert into customerNftAsset (nftID,createDate,name,serialNumber,internalName,description,power,output,brand,address,ipAddress,macAddress,algorithm)
			SELECT @id,
				getdate(),
				assets.value('(Name/text())[1]', 'nvarchar(100)') AS Name,
				assets.value('(SerialNumber/text())[1]', 'nvarchar(100)') AS SerialNumber,
				assets.value('(MinerName/text())[1]', 'nvarchar(100)') AS MinerName,
				assets.value('(Description/text())[1]', 'nvarchar(100)') AS Description,
				assets.value('(MinerPower/text())[1]', 'decimal(38,12)') AS MinerPower,
				assets.value('(OutputTH/text())[1]', 'decimal(10,4)') AS OutputTH,
				assets.value('(Brand/text())[1]', 'nvarchar(100)') AS Brand,
				assets.value('(Address/text())[1]', 'nvarchar(50)') AS Address,
				assets.value('(IP/text())[1]', 'nvarchar(50)') AS IP,
				assets.value('(Mac/text())[1]', 'nvarchar(50)') AS Mac,
				case 
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') like 'v1%' then 'Etchash'
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') in ('l7','l9','DG1') then 'Scrypt'
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') in ('KA3') then 'Kadena'
					when assets.value('(MinerName/text())[1]', 'nvarchar(100)') in ('KS5') then 'KHeavyHash'
					else 'SHA-256'
				end
			FROM  @details.nodes('/ArrayOfNFTAsset/NFTAsset') AS a(assets)
		end
	end
end
else
begin
	update customerNft set
		TokenID = isnull(@tokenID,TokenID),
		contractTokenID  = isnull(@contractTokenID,contractTokenID),
		contractAddress = isnull(@contractAddress,contractAddress), 
		mintTaskID = isnull(@mintTaskID,mintTaskID),
		name = isnull(@name,name),
		vendorFees = isnull(@vendorFees,vendorFees),
		harvestData = isnull(@harvestData,harvestData),
		startDate = isnull(@startDate,startDate),
		locationID = isnull(@locationID,locationID),
		locHostingCost = isnull(@locHostingCost,locHostingCost),
		locRemoteCost = isnull(@locRemoteCost,locRemoteCost),
		locOnsiteCost = isnull(@locOnsiteCost,locOnsiteCost),
		locAdminCost = isnull(@locAdminCost,locAdminCost)
	where id = @id 

	if isnull(@depostAppIDs,'') != ''
	begin
		delete from customerNftDepositApps where nftID = @id

		insert into  customerNftDepositApps (nftID,depositAppID) 
		select @id, cast(value as int)
		from string_split(@depostAppIDs,',')
	end

	if isnull(@bbWallets, '') != ''
	begin
		DECLARE @destProfCustomerID INT, @destProfAddrID INT, @destProfName NVARCHAR(200);

		SELECT TOP 1
			@destProfCustomerID = dProf.customerID,
			@destProfAddrID = dProf.addressID,
			@destProfName = dProf.name
		FROM customerNftDepositApps dApps
		INNER JOIN customerApp vApp ON vApp.id = dApps.depositAppID
		INNER JOIN destinationProfile dProf ON dProf.destinationWallet = vApp.bbWallet AND dProf.toCoinCode = vApp.bankName
		WHERE dApps.nftID = @id AND dProf.destinationWallet NOT IN (select left(value,charindex('^',value,0)-1) from string_split(@bbWallets,','));

		IF @destProfCustomerID IS NOT NULL
		BEGIN
			insert into destinationProfile(customerID,addressID,profileType,name,createDate,destinationWallet,incomingWallet,toCoinCode)      
			select @destProfCustomerID,@destProfAddrID,1,@destProfName,getdate(),
				left(value,charindex('^',value,0)-1), 
				left(value,charindex('^',value,0)-1), 
				SUBSTRING(value, charindex('^',value,0)+1,20)
			from string_split(@bbWallets,',')
		END
	end
end

select id, customerID from customerNFT where id  = @id
GO

ALTER proc [dbo].[spSaveNFTmapping]
@id int,
@customerID int = null,
@appID int = null,
@nftID int = null,
@ownership int = null,
@preferredFeeAccountID int = null
as

if @customerID is null 
	select @customerID = customerID from customerAppNft where id = @id

if @id <= 0
begin
	insert into [customerAppNft] (customerID,appID,createDate,nftID,ownership,preferredFeeAccountID)
	select
		@customerID,
		@appID,
		getdate(),
		@nftID,
		@ownership,
		(select id from customerAccount where customerID = @customerID and typeID=1 and deleteDate is null)

	select @id = SCOPE_IDENTITY()
end
else
begin
	update customerAppNft set
		ownership = isnull(@ownership,ownership),
		preferredFeeAccountID = case when @preferredFeeAccountID = 0 then null else  isnull(@preferredFeeAccountID,preferredFeeAccountID) end
	where id = @id

	if @preferredFeeAccountID > 0 --add incoming profile vendor and service providers
	begin
		declare @cName nvarchar(100), @vendorAddressID int, @vendorCustomerID int, @appName nvarchar(200), @bbWallet nvarchar(200),@bankName nvarchar(200)

		select @cName = c.name, 
			@appName = app2.name,
			@bbWallet = app2.bbWallet, 
			@bankName = app2.bankName,
			@vendorCustomerID = n.customerID 
		from customerAppNft a inner join customerapp app1 on a.appID = app1.id
			inner join customerApp app2 on app1.bbWallet = app2.bbWallet 
			inner join customernft n on n.id = a.nftid
			inner join customer c on c.id = n.customerID 
		where app2.bankName = case when n.type = 1 then 'BTC' else 'UNKNOWN' end
		and a.id = @id

		if not exists(select 1 from destinationProfile where customerid = @vendorCustomerID and incomingWallet = @bbWallet)
		begin
			insert into customerAddress(customerID, company, name,createDate,type,linkedCustomerID) 
			select @vendorCustomerID,'client Service - ' + @cName,'client Service - ' + @cName,getdate(),1,@customerID

			select @vendorAddressID = SCOPE_IDENTITY()

			insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
			select @vendorCustomerID,@vendorAddressID,1,'client ' + @cName + ' - ' + @appName,@bbWallet,@bankName,getdate(),@bbWallet
		end


		declare @masterCustomerID int
		select @masterCustomerID = masterCustomerID 
		from theme
		where id = (select themeID from customer where id = @vendorCustomerID)
		if not exists(select 1 from destinationProfile where customerid = @vendorCustomerID and incomingWallet = @bbWallet)
		begin
			insert into customerAddress(customerID, company, name,createDate,type,linkedCustomerID) 
			select @vendorCustomerID,'nft fee - ' + @cName,'nft fee - ' + @cName,getdate(),1,@customerID

			select @vendorAddressID = SCOPE_IDENTITY()

			insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
			select @vendorCustomerID,@vendorAddressID,1,'client nft - ' + @appName,@bbWallet,@bankName,getdate(),@bbWallet
		end
	end
end


if not exists(select 1 from customerCoinCode where customerid = @customerID and coinCode = 'BBWCR')
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @customerID, 'BBWCR','BB Wattum Credit','BB'
if not exists(select 1 from customerCoinCode where customerid = @customerID and coinCode = 'BBWCP')
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @customerID, 'BBWCP','BB Wattum Coupon','BB'


select 'id' = @id
GO

ALTER proc [dbo].[spSaveTransaction]
@saveLevel tinyint=1, -- 1=full; 2=lasterror and status only; 3-exchangeState only
@id int,
@customerID int,
@scheduleID int = null,
@parentTransactionID int = null,
@destinationProfileID int = null,
@fromWallet nvarchar(120) = null,
@toWallet nvarchar(600) = null,
@fromCoinCode nvarchar(20) = null,
@toCoinCode nvarchar(20) = null,
@fromAmount decimal(38,18) = null,
@fromAmountFiat money = null,
@fromAmountFixed bit = null,
@toAmount decimal(38,18) = null,
@toAmountFiat money = null,
@toAmountFixed bit = null,
@txID nvarchar(300) = null,
@confirmStatus int = null,
@confirmDate datetime = null,
@type int = null,
@createDate datetime = null, -- can be in the future
@createBy int,
@notes nvarchar(max) = null,
@externalPrivateInvoiceID int = null,
@externalPublicInvoiceID int = null,
@clonePrivateInvoiceID int = null,
@clonePublicInvoiceID int = null,
@externalSalesInvoiceID int = null,
@internalInvoiceID int = null,
@po nvarchar(100) = null,
@invoice nvarchar(100) = null,
@invoiceDate datetime = null,
@transactionSpeeed tinyint = null,
@allowedSlippage decimal(3,1) = null,
@allowedFiatLoss money = NULL, 
@allowedRetries int = NULL, 
@maxAmountOverride bit = NULL,
@exchangeTicketID int = null,
@exchangeState tinyint = null,
@lastError nvarchar(max) = null,
@agreementID int = null,
@timeToComplete bigint = null,
@replenishAmountFiat money = null,
@withdrawAmount money = null,
@withdrawCurrency nvarchar(5) = null,
@withdrawInvoiceID nvarchar(100) = null,
@exchangePauseReason int = null,
@exchangeData nvarchar(max) = null,
@refundTxID nvarchar(300) = null,
@outTxID nvarchar(300) = null,
@archiveDate datetime = null,
@estimateFee money = null,
@fromNetwork nvarchar(10) = null,
@network nvarchar(10) = null,
@exchangeProviderType int = null,
@exchangeProviderAppID int = null,
@reserveProfileID int = null,
@reserveAmount decimal(38,18) = null,
@lostTxID nvarchar(300) = null,
@dangerScore int = null,
@dangerScoreReason nvarchar(100) = null,
@sendTxDate datetime = null,
@fromWalletBB nvarchar(100) = null, 
@toWalletBB nvarchar(100) = null, 
@txIDBB nvarchar(300) = null, 
@confirmStatusBB int = null,

@approveRuleId int = null,
@approveById int = null,
@nftIncomeDistributionId int = null,
@nftIncomeDistributionIdForFee int = null,
@nftIncomeDistributionFeeTypeID int = null,
@logIndex int =null,
@estimateCoinAmount decimal(38,18) =null,
@investID int=null
as

--SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED

declare @originalID int = @id
declare @fromGroupID int = null, @toGroupID int = null
declare @mes nvarchar(500) 

if @confirmStatus not in(2,3) and (@fromAmountFiat<0 or ((@toAmount<=0 or @toAmountFiat<0) and isnull(@fromAmountFixed,0)=0)) 
begin
-- fromAmount can be negative in dust or percent transactions
	set @mes = 'Coin amounts must be non-negative';
	THROW 50000,@mes,1
end

if @id<=0 and @investID is null and (@toWallet like 'invest:%' or @fromWallet like 'invest:%')
begin
	if @toWallet like 'invest:%'
		select @investID = id from invest where @toWallet = providerAccountID and status<>3
	if @fromWallet like 'invest:%'
		select @investID = id from invest where @fromWallet = providerAccountID and status<>3
end

if @id<=0 and @investID is null and (@toWallet like 'invest:aave_%' or @toWallet like 'invest:morpho_%')
begin
	declare @tempIid varchar(20), @tempOname nvarchar(255)
	select @tempIid = i.id, @tempOname = o.name   
	from invest i inner join customerApp a on i.appID=a.id 
		inner join investOffer o on i.offerID= o.id 
	where i.status<>3 
		and i.customerID=@customerID 
		and (i.providerAccountID=@toWallet or @toWallet = ('invest:' + o.poolKey))
		and a.bankID=@fromWallet

	if @tempIid != ''
	begin
		set @mes = 'UVE: Open position ' + @tempOname + ' (id: ' + @tempIid + ') already exists for this wallet (' + right(@fromWallet,4) + ')';
		THROW 50000,@mes,1
	end
end

--return existing pending-refund record if exists
if @id <= 0 and @type=8 and @parentTransactionID is not null and exists(select 1 from transactions with (readpast) where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8)
begin
	select id,txID,fromAmount from transactions with (readpast) where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8
	return
end
--return existing pending-service fee replenishment record if exists
if @id <= 0 and @type=10 and @parentTransactionID is not null and exists(select 1 from transactions with (readpast) where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10)))
begin
	select id,txID,fromAmount from transactions with (readpast) where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10))
	return
end
--return existing pending-reserve replenish record if exists
if @id <= 0 and exists(select 1 from transactions t with (nolock)
								inner join customer c with (nolock) on c.id = t.customerID 
								inner join theme th with (nolock) on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end)
begin
	select top 1 t.id,txID,fromAmount from transactions t with (nolock)
								inner join customer c with (nolock) on c.id = t.customerID 
								inner join theme th with (nolock) on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end
	return
end

--skip for status updates
if @saveLevel=1
begin
	if @id > 0 and (@fromWallet is null or @toWallet is null)
		select @fromWallet = isnull(@fromWallet,fromwallet),
			@toWallet = isnull(@towallet,toWallet),
			@fromCoinCode = isnull(@fromCoinCode,fromCoinCode),
			@toCoinCode = isnull(@toCoinCode,toCoinCode)  
		from transactions
		where id = @id
	
	if @fromWallet not like 'accID:%'
		select @fromGroupID = groupID from customerApp where customerID = @customerID and bankID = @fromWallet and bankName = @fromCoinCode
	else
		select @fromGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@fromWallet,'accID:','') as int)
	if @toWallet not like 'accID:%'
		select @toGroupID = groupID from customerApp where customerID = @customerID and bankID = @toWallet and bankName = @toCoinCode
	else
		select @toGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@toWallet,'accID:','') as int)

	if @toCoinCode is null and @id > 0
		select @toCoinCode = toCoinCode from transactions with (nolock) where id = @id
	if @fromCoinCode is null and @id > 0
		select @fromCoinCode = fromCoinCode from transactions with (nolock) where id = @id
end


--PRE begin trans
declare @extfromAmountFiat money, @extToAmountFiat money, @extfromAmountCoin money, @extToAmountCoin money, @extConfirmStatus int, @extFromWallet nvarchar(200), @extLastError nvarchar(max)

if @originalID <= 0
begin
	if @destinationProfileID is null and @type in  (1,8)
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
	else if  @destinationProfileID is null and @type in (2,3)
	begin
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @destinationProfileID is null
			select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
		else if @fromAmountFiat > 500 and exists(select 1 from destinationProfile with (nolock) where id = @destinationProfileID and dateadd(day,1,createDate) > getdate())
		begin
			rollback transaction
			set @mes = 'UVE:Payee was recently added.  Payments may be processed in 24 hours after change took place';
			THROW 50000,@mes,1
		end
	end

	if isnull(@toWallet,'') = '' and not exists(select 1 from destinationProfile where id = @destinationProfileID and withdrawAppID > 0)
	begin
		rollback transaction
		set @mes = 'UVE:WITHDRAW APP was not defined';
		THROW 50000,@mes,1
	end

	--replace From Wallet in case refund came from tokenService or refund wallet
	if @type = 8 and isnull(@parentTransactionID,0) > 0
		select @fromWallet = left(toWallet,50) from transactions where id = @parentTransactionID 

	-- replace toAmount in case it is -100 in refund transaction
	if @type = 8 and @toAmount < 0 and isnull(@parentTransactionID,0) > 0
		select @toAmount = case when fromAmount>=0 then fromAmount else 1 end from transactions where id = @parentTransactionID 

	if isnull(@clonePrivateInvoiceID,0) > 0
	begin
		insert into payoutInvoice (customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,createDate) 
		select customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,getdate() 
		from payoutInvoice 
		where id = @clonePrivateInvoiceID

		select @externalPrivateInvoiceID = SCOPE_IDENTITY()

		insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
		select @externalPrivateInvoiceID,description,qty,note,amountFiat 
		from payoutInvoiceItem 
		where invoiceID = @clonePrivateInvoiceID
	end

	if isnull(@clonePublicInvoiceID,0) > 0
	begin
		insert into payoutInvoice (customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,createDate) 
		select customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,getdate() 
		from payoutInvoice 
		where id = @clonePublicInvoiceID

		select @externalPublicInvoiceID = SCOPE_IDENTITY()

		insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
		select @externalPublicInvoiceID,description,qty,note,amountFiat 
		from payoutInvoiceItem 
		where invoiceID = @clonePublicInvoiceID
	end

	if isnull(@toWalletBB,'')='' and exists(select * from customerApp where bankid=@toWallet and bbWallet is not null and bankName = @toCoinCode and network=@network)
	begin
		declare @toCust int, @toCustReserve int, @reserveID int
		declare @bbW nvarchar(300)
		select @toCust = customerID, @bbW=bbWallet from customerApp where bankid=@toWallet and bbWallet is not null and bankName = @toCoinCode and network=@network
		select @toCustReserve = reserveID from customer where id=@toCust
		select @reserveID = reserveID from customer where id=@customerID
		if @reserveID=@toCustReserve select @toWalletBB = @bbW
	end
end
else --update
begin
	select  @extfromAmountFiat = isnull(fromAmountFiat,0), 
			@extfromAmountCoin = isnull(fromAmount,0),
			@extToAmountFiat = isnull(toAmountFiat,isnull(fromAmountFiat,0)),
			@extToAmountCoin = isnull(toAmount,isnull(toAmount,0)),
			@extConfirmStatus = confirmStatus,
			@type = isnull(type,@type),
			@parentTransactionID = isnull(parentTransactionID,@parentTransactionID),
			@extLastError = lastError 
	from [transactions] where id = @id

	select @lastError = 
			case when @lastError = '' then null 
				when isnull(@lastError,'') != '' then @lastError 
				when isnull(@confirmStatus,@extConfirmStatus) = 2 or @extConfirmStatus = 2 then @lastError 
				when isnull(@confirmStatus,@extConfirmStatus) != 3 and @extConfirmStatus != 3 and isnull(@confirmStatus,@extConfirmStatus) > @extConfirmStatus then @lastError 
				else isnull(@lastError,@extLastError) end

	if @extConfirmStatus = 2 and @confirmStatus != 2
		THROW 50000,'UVE:Completed Transaction cannot be changed',1 

	if @extConfirmStatus = 3 and @confirmStatus != 3
		THROW 50000,'UVE:Cancelled Transaction cannot be changed',1 

	if @extConfirmStatus != 3 and @confirmStatus = 3 and @type = 6
		THROW 50000,'UVE:Vendor Forced Transactions cannot be cancelled',1 

	if @confirmStatus > 1 and @fromWallet != @extFromWallet
		THROW 50000,'UVE:Source Wallet cannot be changed once transaction started processing',1 

	if @confirmStatus=2 and @txID is not null --find possible incoming transactions that insterted before status updated
	begin
		declare @extraID int 
		select @extraID = id 
		from transactions
		where isnull(txID,txIDBB) = @txID 
		and type = 1
		and customerID = @customerID

		if @extraID is not null
		begin
			declare @dependID int 
			select @dependID = id from transactions where parentTransactionID = @extraID and type = 11 
			if @dependID is not null
			begin
				update transactions set parentTransactionID = @id where id = @dependID 
				update transactions set parentTransactionID = null where id = @extraID
			end

			declare @invoiceIDs table (id int)

			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where id = @extraID and externalPrivateInvoiceID is not null
			insert into @invoiceIDs 
			select internalInvoiceID from transactions where id = @extraID and internalInvoiceID is not null
			insert into @invoiceIDs 
			select externalSalesInvoiceID from transactions where id = @extraID and externalSalesInvoiceID is not null
			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID and externalPrivateInvoiceID is not null

			update transactionDetails set transactionID = @id where transactionid = @extraID

			delete from customerAccountBalance where transactionid in (select id from transactions with (nolock) where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID )
			delete from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID 

			delete from customerAccountBalance where transactionID = @extraID 
			delete from transactions where id = @extraID 

			delete from payoutInvoiceItem where invoiceID in (select id from @invoiceIDs)
			delete from payoutInvoice where id in (select id from @invoiceIDs)
		end
	end
end
--end PRE begin trans


begin transaction

if @id <= 0
begin
	INSERT INTO [dbo].[transactions]
           ([customerID]
           ,[scheduleID]
           ,[parentTransactionID]
           ,[destinationProfileID]
           ,[fromWallet]
           ,[toWallet]
		   ,[fromGroupID] 
		   ,[toGroupID]
           ,[fromCoinCode]
           ,[toCoinCode]
           ,[fromAmount]
           ,[fromAmountFiat]
		   ,[fromAmountFixed]
           ,[toAmount]
           ,[toAmountFiat]
		   ,[toAmountFixed]
           ,[txID]
           ,[confirmStatus]
           ,[confirmDate]
           ,[type]
           ,[createDate]
           ,[createBy]
           ,[notes]
			,externalPrivateInvoiceID
			,externalPublicInvoiceID
			,externalSalesInvoiceID
			,internalInvoiceID
			,po
			,invoice
			,invoiceDate
			,transactionSpeeed 
			,allowedSlippage
			,allowedFiatLoss
			,allowedRetries
			,maxAmountOverride
			,exchangeTicketID
			,exchangeState
			,updateBy
			,updateDate
			,lastError
			,lastErrorDate 
			,agreementID
			,timeToComplete
			,replenishAmountFiat
			,withdrawAmount
			,withdrawCurrency
			,withdrawInvoiceID
			,exchangePauseReason
			,exchangeData
			,refundTxID
			,outTxID
			,estimateFee
			,fromNetwork
			,network
			,exchangeProviderType
			,exchangeProviderAppID
			,reserveProfileID
			,reserveAmount
			,lostTxID
			,sendTxDate
			,fromWalletBB
			,toWalletBB
			,txIDBB
			,confirmStatusBB
			,batchID
			,exchangeStateDate
			,logIndex
			,estimateCoinAmount
			,investID)
	select	@customerID,
			@scheduleID,
			@parentTransactionID,
			@destinationProfileID,
			@fromWallet,
			@toWallet,
			@fromGroupID,
			@toGroupID, 
			@fromCoinCode,
			@toCoinCode,
			@fromAmount,
			@fromAmountFiat,
			@fromAmountFixed,
			@toAmount,
			@toAmountFiat,
			@toAmountFixed,
			@txID,
			@confirmStatus,
			@confirmDate,
			@type,
			isnull(@createDate,getdate()),
			@createBy,
			@notes,
			@externalPrivateInvoiceID,
			@externalPublicInvoiceID,
			@externalSalesInvoiceID,
			@internalInvoiceID,
			@po,
			@invoice,
			@invoiceDate,
			@transactionSpeeed,
			@allowedSlippage,
			@allowedFiatLoss,
			@allowedRetries, 
			@maxAmountOverride,
			@exchangeTicketID,
			@exchangeState, 
			@createBy,
			getdate(), 
			@lastError,
			case when isnull(@lastError,'') = '' then null else getdate() end,
			@agreementID,
			@timeToComplete,
			@replenishAmountFiat,
			@withdrawAmount,
			@withdrawCurrency,
			@withdrawInvoiceID,
			@exchangePauseReason,
			@exchangeData,
			@refundTxID,
			@outTxID,
			@estimateFee,
			@fromNetwork,
			@network,
			@exchangeProviderType,
			@exchangeProviderAppID,
			@reserveProfileID,
			@reserveAmount,
			@lostTxID,
			@sendTxDate,
			@fromWalletBB, 
			@toWalletBB, 
			@txIDBB, 
			@confirmStatusBB,
			null,--@batchID,
			GETDATE(),
			@logIndex,
			@estimateCoinAmount,
			@investID 
	select @id = SCOPE_IDENTITY()

	if @approveRuleId is not null
		insert into transactionsApproval (customerID,transactionID,ruleID,approveBy1aID,approveBy1bID,approveBy1cID,approveBy2aID,approveBy2bID,approveBy2cID,approveBy3ID,approveBy4ID,approveBy5ID)
		select @customerID,@id,@approveRuleId, isnull(@approveById, approveBy1a),approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5  
		from customerApprovalRule with (nolock)
		where id = @approveRuleId 
	else if @approveById is not null
		insert into transactionsApproval (customerID,transactionID,approveBy1aID)
		select @customerID,@id, @approveById

	if @nftIncomeDistributionId is not null
        UPDATE dbo.nftIncomeDistribution
        SET status = 20
           ,transactionId = @id
        WHERE id = @nftIncomeDistributionId	

	if @nftIncomeDistributionIdForFee is not null
		insert into nftIncomeDistributionFees (nftID,incomeID,distributionID,createDate,feeTypeID,feeTransactionID)
		select i.tokenId,i.id,d.id,GETDATE(),@nftIncomeDistributionFeeTypeID, @id 
		from nftIncomeDistribution d with (nolock) inner join nftIncome i with (nolock) on i.id = d.nftIncomeId 
		where d.id = @nftIncomeDistributionIdForFee
end
else if @saveLevel = 2 -- error and status plus exchangeState only
begin 
	UPDATE [dbo].[transactions]
		SET 
      [confirmStatus] = isnull(@confirmStatus,[confirmStatus])
      ,[confirmDate] = isnull(@confirmDate,CASE WHEN @confirmStatus=@extConfirmStatus THEN [confirmDate] ELSE getdate() END )
	  ,exchangeState = isnull(@exchangeState,exchangeState)
	  ,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
	  ,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	  ,lastError =@lastError
	  ,lastErrorDate = case when @lastError is null then null else getdate() end
	WHERE id = @id
end
else if @saveLevel = 3 -- exchangeState only
begin
	UPDATE [dbo].[transactions]
		SET 
		exchangeState = isnull(@exchangeState,exchangeState)
		,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
		,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	WHERE id = @id
end
else
begin
	UPDATE [dbo].[transactions]
		SET 
		[scheduleID] = isnull(@scheduleID,[scheduleID])
	  ,[toWallet] = isnull(@toWallet,[toWallet])  -- will change in case of refund
      ,[fromAmountFiat] = isnull(@fromAmountFiat,[fromAmountFiat])
      ,[toAmountFiat] = isnull(@toAmountFiat,[toAmountFiat])
      ,[fromAmount] = case when fromAmount <0 and @confirmStatus =3 then 1 else isnull(@fromAmount,[fromAmount]) end
      ,[toAmount] = isnull(@toAmount,[toAmount])
      ,[txID] = isnull(@txID,[txID])
      ,[confirmStatus] = isnull(@confirmStatus,[confirmStatus])
      ,[confirmDate] = isnull(@confirmDate,CASE WHEN @confirmStatus=@extConfirmStatus THEN [confirmDate] ELSE getdate() END )
      ,[notes] = isnull(@notes,[notes])
	  ,externalPrivateInvoiceID = isnull(@externalPrivateInvoiceID,externalPrivateInvoiceID)
	  ,externalPublicInvoiceID = isnull(@externalPublicInvoiceID,externalPublicInvoiceID)
	  ,externalSalesInvoiceID = isnull(@externalSalesInvoiceID,externalSalesInvoiceID)
	  ,internalInvoiceID = isnull(@internalInvoiceID,internalInvoiceID)
	  ,po = isnull(@po,po)
	  ,invoice = isnull(@invoice,invoice)
	  ,invoiceDate = isnull(@invoiceDate,invoiceDate)
	  ,transactionSpeeed = isnull(@transactionSpeeed,transactionSpeeed)
	  ,allowedSlippage = isnull(@allowedSlippage,allowedSlippage)
	  ,allowedFiatLoss = isnull(@allowedFiatLoss,allowedFiatLoss)
	  ,allowedRetries = isnull(@allowedRetries,allowedRetries)
	  ,maxAmountOverride = isnull(@maxAmountOverride,maxAmountOverride)
	  ,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	  ,exchangeState = isnull(@exchangeState,exchangeState)
	  ,agreementID = isnull(@agreementID,agreementID)
	  ,replenishAmountFiat = isnull(@replenishAmountFiat,replenishAmountFiat)
	  ,withdrawAmount = isnull(@withdrawAmount,withdrawAmount)
	  ,withdrawCurrency = isnull(@withdrawCurrency,withdrawCurrency)
	  ,withdrawInvoiceID = isnull(@withdrawInvoiceID,withdrawInvoiceID)
	  ,exchangePauseReason = isnull(@exchangePauseReason,exchangePauseReason)
	  ,exchangeData = isnull(@exchangeData,exchangeData)
	  ,refundTxID = isnull(@refundTxID,refundTxID)
	  ,outTxID = isnull(@outTxID,outTxID) 
	  ,archiveDate = case when @archiveDate = '1/1/2000' then null else isnull(@archiveDate, archiveDate) end
	  ,reserveProfileID = isnull(@reserveProfileID,reserveProfileID)
	  ,reserveAmount = isnull(@reserveAmount,reserveAmount)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	  ,createDate = case when createDate > getdate() and confirmStatus = 1 and @createDate > getdate() then @createDate else createDate end
	  ,lastError = @lastError
      ,lastErrorDate = case when @lastError is null then null else getdate() end
	  ,lostTxID = case when @txID is null then isnull(@lostTxID,lostTxID) else null end
	  ,sendTxDate = isnull(@sendTxDate,sendTxDate)
	  ,fromWalletBB = isnull(@fromWalletBB,fromWalletBB)
	  ,toWalletBB = isnull(@toWalletBB,toWalletBB)
	  ,txIDBB = isnull(@txIDBB,txIDBB)
	  ,confirmStatusBB = isnull(@confirmStatusBB,confirmStatusBB)
	  ,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
	  ,logIndex = isnull(@logIndex,logIndex)
	  ,estimateCoinAmount = case when @estimateCoinAmount = -1 then null else isnull(@estimateCoinAmount,estimateCoinAmount) end
	  ,investID = isnull(@investID,investID)
	WHERE id = @id

	--manual funding of fee account
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type = 2 and @parentTransactionID is null
	begin
		INSERT transactionFees(transactionID,customerID,createDate,amount,spent,typeID,txID,transactionAmount,toCoinCode)
		SELECT id
			,customerID
			,getdate()
			,case 
				when fromAmountFiat = 1000 then fromAmountFiat * 1.03 
				when fromAmountFiat = 500 then fromAmountFiat * 1.02
				else fromAmountFiat
			end
			,fromAmountFiat
			,3
			,txID
			,fromAmountFiat 
			,toCoinCode 
		from [transactions] with (nolock)
		where id = @id
	end

	--refund fees for cancelled transaction
	--if @extConfirmStatus != 3 and @confirmStatus = 3
	--begin
	--	update transactionFees set amount=0, transactionAmount=0  where transactionID = @id and amount < 0
	--end

	--commission payout
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type in (5,6,7) and @parentTransactionID is null
	begin
		declare @themeCommission decimal(18,4),@themeCommissionTo int
			,@friendCommission decimal(18,4),@friendCommissionTo int
			,@profit decimal(18,4)
		
		select @themeCommission = t.profitShareCustomerAmount
			,@themeCommissionTo = t.profitShareCustomerID 
			,@friendCommission = case when c.referredby is not null then t.profitShareFriendAmount else null end
			,@friendCommissionTo = c.referredby 
		from customer c  with (nolock) inner join theme t with (nolock) on t.id = c.themeID 
		where c.id = @customerID 

		if @friendCommissionTo = @themeCommissionTo 
			set @friendCommissionTo = null

		if @friendCommissionTo is not null or @themeCommissionTo is not null
			select @profit = sum(amount - spent) * -1 from transactionFees  with (nolock) where transactionID = @id and spent < 0
			 
		if @friendCommissionTo is not null and @friendCommission > 0 and @profit > 0
		begin
			insert into commission (createDate,customerID,typeID,transactionID, transactionAmount,transactionCustomerID, status,amount) select getdate()
			,@friendCommissionTo,1,@id,@extfromAmountFiat, @customerID,1,round(@profit * @friendCommission / 100,2)

			set @themeCommission = @themeCommission - @friendCommission
		end
		if @themeCommissionTo is not null and @themeCommission > 0 and @profit > 0
		begin
			insert into commission (createDate,customerID,typeID,transactionID,transactionAmount,transactionCustomerID,status,amount) select getdate()
			,@themeCommissionTo,2,@id,@extfromAmountFiat,@customerID,2,round(@profit * @themeCommission / 100,2)
		end
	end
end

commit transaction


--POST commint transaction
if @originalID <=0
begin
	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,transactionID,profileID,details,dangerScore,dangerScoreReason)
	select getdate(), case when @type = 1 then 2 else 1 end, @createBy, @customerID,@id, @destinationProfileID,'',@dangerScore,@dangerScoreReason  
end
else if @saveLevel = 1 or (@saveLevel = 2 and @confirmStatus = 2)
begin
	--create invoice for service fee replenishment (gas station)
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type=10
	begin
		declare @invoiceAddressID int
		select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @invoiceAddressID is null
			select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1

		insert into payoutInvoice (customerID,exchangeFee,networkFee,discount,shipping,tax,createDate,addressID ) 
		select @customerID,0,0,0,0,0,getdate(),@invoiceAddressID 

		select @externalPrivateInvoiceID = SCOPE_IDENTITY()

		insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
		select @externalPrivateInvoiceID,'service fee replenishment',1,'',(select fromAmountFiat from transactions with (nolock) where id = @id) 

		update transactions set externalPrivateInvoiceID = @externalPrivateInvoiceID where id = @id
	end

	--adjust fromFiatAmount in case fromAmount was different
	if @fromAmount > 0 and exists(select 1 from transactions with (nolock) where id = @id and fromAmount != fromAmountFiat and fromcoinCode = 'USDC')
	begin
		update payoutInvoiceItem set
			amountFiat = @fromAmount 
		from payoutInvoiceItem i inner join transactions t on t.externalPrivateInvoiceID = i.invoiceID 
															or t.externalPublicInvoiceID = i.invoiceID 
															or t.externalSalesInvoiceID = i.invoiceID 
		where t.id = @id		
		and amountFiat = t.fromAmountFiat 											

		update transactions set fromAmountFiat = @fromAmount where id = @id
	end

	--trigger transferRules for outgoing and transfers (new income is triggered in spInsertIncomingTransaction
	if @extConfirmStatus != 2 and @confirmStatus = 2
	begin
		update customerTransferRule set 
			lastCheckDate=DATEADD(day,-1,getdate()) 
		where appGroupID = (select toGroupID from transactions with (nolock) where id = @id and type=9) 
		and deleteDate is null and typeID != 4

		update customerTransferRule set 
			lastCheckDate=DATEADD(day,-1,getdate()) 
		where appGroupID = (select fromGroupID from transactions with (nolock) where id = @id and type in (5,6)) 
		and deleteDate is null and typeID = 4
	end

	--record system spending when replenishing system gas wallet
	if @extConfirmStatus != 2 and @confirmStatus = 2 and exists(select 1 from transactions with (nolock) where id = @id and notes like 'gas replenish:%')
	begin
		declare @fees money
		select @fees = isnull(
							(select sum(abs(amount)) from transactionFees with (nolock) where transactionid= @id),
							(select sum(isnull(gasFiat,0)) from transactionDetails with (nolock) where transactionID = @id)
							)
		insert into gasReplenishSpending (dt,coinCode,network,parentTransactionID,amountFiat)
		select getdate(), 
			toCoinCode,
			isnull(network,'eth'),
			id,
			(fromamountfiat - toamountfiat + isnull(@fees,0)) / toAmount
		from transactions with (nolock) where id = @id
	end

	--zero out child service fee transaction that might be lost
	--if @extConfirmStatus != 3 and @confirmStatus = 3
	--begin
	--	update transactions set fromAmount = 0,toAmount=0, fromAmountFiat=0,toAmountFiat=0,confirmStatus=3, confirmDate=getdate() 
	--	where type=10 and parentTransactionID = @id and confirmStatus < 2
	--end
end

--END post commint transaction


if @saveLevel = 1
begin
	declare @feeTransID int = null
	select @feeTransID = max(id)
	from transactions
	where parentTransactionID = @originalID 
	and type = 10

	select t.customerID 
		  ,t.[id]
		  ,t.[scheduleID]
		  ,t.[parentTransactionID]
		  ,'destinationProfileID' = isnull(t.destinationProfileID, (select top 1 id from destinationProfile with (readpast) where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null order by id))
		  ,t.[fromWallet]
		  ,t.[toWallet]
		  ,t.[fromCoinCode]
		  ,t.[toCoinCode]
		  ,t.[fromAmount]
		  ,t.[fromAmountFiat]
		  ,t.[toAmount]
		  ,t.[toAmountFiat]
		  ,t.[txID]
		  ,t.[confirmStatus]
		  ,t.[confirmDate]
		  ,t.[type]
		  ,t.[createDate]
		  ,t.[createBy]
		  ,t.[notes]
		  ,t.[externalPrivateInvoiceID] 
		  ,t.[externalPublicInvoiceID] 
		  ,t.[externalSalesInvoiceID]
		  ,t.[internalInvoiceID]
		  ,t.[invoice]
		  ,t.[po]
		  ,t.transactionSpeeed
		  ,t.allowedSlippage 
  		  ,t.allowedFiatLoss
		  ,t.allowedRetries
		  ,t.maxAmountOverride
		  ,t.exchangeTicketID
		  ,t.exchangeState
		  ,t.exchangePauseReason 
		  ,t.exchangeData 
		  ,t.agreementID
		  ,t.timeToComplete
		  ,t.replenishAmountFiat
		  ,'lastError' = left(t.lastError,300)
		  ,t.lastErrorDate 
		  ,t.withdrawInvoiceID   
		  ,t.refundTxID  
		  ,t.archiveDate 
		  ,t.reserveProfileID
		  ,t.reserveAmount 
		  ,t.toAmountFixed
		  ,t.fromAmountFixed  
		  ,t.estimateFee
		  ,t.fromNetwork 
		  ,t.network
		  ,t.exchangeProviderType
		  ,t.exchangeProviderAppID 
		  ,t.cancelBy 
		  ,t.lostTxID
		  ,t.sendTxDate
		  ,t.toGroupID
		  ,t.fromGroupID 
		  ,'gasStatus' = 0-- case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
		  ,'feeStatus' = isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
		  ,t.fromWalletBB
		  ,t.toWalletBB
		  ,t.txIDBB
  		  ,t.confirmStatusBB
		  ,t.lastError
		  ,t.exchangeStateDate
		  ,t.notVisible
		  ,c.themeID
		  ,c.notificationChatID
		  ,'customerName' = c.name
		  ,t.estimateCoinAmount
		  ,'versionStamp' = convert(bigint,t.versionStamp) 
	from transactions t with (nolock) 
	left join transactions tFee with (nolock) on tFee.id = @feeTransID
	LEFT JOIN dbo.customer c with (nolock) ON c.id = t.customerID
	where t.id = @id

	select d.* 
		, isnull(t.customerID,c2.id) 'customerID', t.transactionSpeeed , 'fiatCode' = isnull(c.fiatCode,c2.fiatCode)
	from transactionDetails d  with (nolock)
		left join transactions t with (nolock) on d.transactionID = t.id
		left join customer c on t.customerID = c.id
		left join customer c2 on d.transactionID is null and d.groupID like 'tw-%' and c2.tempWallet = d.fromWallet 
	where d.transactionID = @id
	order by d.id 
end
else
begin
	select id 
	,'versionStamp' = convert(bigint,t.versionStamp) 
	from transactions t
	where t.id = @id 
end
go

ALTER proc [dbo].[spGetTransactionFees]
@customerID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@type tinyint = null,
@masterCustomerID int = null
as


if @type = 1 --earnings
begin
	select 'dt' = max(f.createdate),
		'amount' = sum(f.amount),
		'fees' = sum(case when f.spent < 0 then f.spent else 0 end),
		'commissions' = min(isnull(com.amount,0)),
		'spent' = sum(case when f.typeid = 2 and spent > 0 then 0 else isnull(spent,0) end),
		'reserveSpent' = isnull(sum(case when f.typeid = 2 and spent < 0 then spent else 0 end),0),
		'transactionAmount' = max(f.transactionAmount), 
		f.transactionID,
		f.customerID,
		c.name 
	from transactionFees f inner join customer c on c.id = f.customerID 
		left join (select transactionID, sum(amount) 'amount'
					from commission 
					group by transactionID) as com on f.transactionID = com.transactionID  
	where (@customerID is null or f.customerID = @customerID)
	    and (@fromDt is null or f.createDate >= @fromDt)
		and (@toDt is null or f.createDate <= @toDt)  
	group by f.transactionID, f.customerID, c.name 
	order by 1 desc

	--total liability
	select	'amount' = isnull((select sum(amount) from transactionFees),0),
		    'reserveSpent' = isnull((select sum(spent) from transactionFees where typeID = 2 and spent < 0),0) * -1 -
										isnull((select sum(toAmountFiat) from transactions where confirmStatus = 2 and destinationProfileID in ((select top 1 reserveReplenishProfileIDETH from theme where masterCustomerID = @masterCustomerID ),(select top 1 reserveReplenishProfileIDUSDC from theme where masterCustomerID = @masterCustomerID),(select top 1 reserveReplenishProfileIDUSDT from theme where masterCustomerID = @masterCustomerID),(select top 1reserveReplenishProfileIDBTC from theme where masterCustomerID = @masterCustomerID))),0),
			'pendingCommission' = isnull((select sum(amount)  from commission where status = 1),0)
		 
end
else
	select distinct
		'type' = case 
					when amount > 0 then 'Credit'
					when t.type = 9 and fees.transactionAmount > 0 then 'Archive'
					when t.type = 1 then 'Incoming' when t.type = 4 then 'Exchange Fees' when t.type in (5,6) then 'Vendor' when t.type = 8 then 'Refund' else 'Other'
				end
				+ 
				case 
					when t.type != 9 and len(t.toWallet) > 0 and t.towallet not like 'card:%' and t.towallet not like 'DebitCard:%' then ' ( ' + right(toWallet,4) + ')'
					else ''
				end
		,transactionID
		,amount
		,'createDate' = fees.dt
		,'transAmount' = case 
					when amount > 0 then 0
					when t.type = 9 and fees.transactionAmount > 0 then 0
					else fees.transactionAmount
				end
		,'name' = case 
					when amount > 0 then 'Fee Replenishment'
					when t.type = 9 and fees.transactionAmount > 0 then  case 
																			when w2.id is not null then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
																			when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
																		else 'unknown'
					end
					when t.type != 9 then p.name 
					when w1.id is not null then 'To'
					when w2.id is not null then 'From'
					else 'unknown'
				end,
		'description' = case 
					when amount > 0 then ''
					when t.type = 9 and fees.transactionAmount > 0 then ''
					when t.type != 9 then left(p.description,20)
					when w2.id is not null then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
					when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
					else 'unknown'
				end
		,'transactionDate' = t.createDate 
	from ( 
			select 'dt' = max(f.createdate),
				'amount' = sum(f.amount),
				f.transactionID,
				'transactionAmount' = max(f.transactionAmount)
			from transactionFees f
			where (@customerID is null or f.customerID = @customerID)
				and (@fromDt is null or f.createDate >= @fromDt)
				and (@toDt is null or f.createDate <= @toDt)  
			group by transactionID
		) as fees
		left join transactions t on t.id = fees.transactionID 
		left join [destinationProfile] p on p.id = t.destinationProfileID 
		left join customerApp w1 on w1.customerID = t.customerID and t.fromGroupID = w1.groupID and t.fromCoinCode = isnull(w1.bankName,'USDC') --and t.fromWallet = @walletAddress 
		left join customerApp w2 on w2.customerID = t.customerID and t.toGroupID = w2.groupID and t.toCoinCode = isnull(w2.bankName,'USDC')  --and t.toWallet = @walletAddress 
		left join customerAccount ca1 on w1.groupID = ca1.appGroupID 
		left join customerAccount ca2 on w2.groupID = ca2.appGroupID 
	order by t.createDate desc
GO

ALTER PROCEDURE [dbo].[spGetReservePool]
	@customerID int=-1,
	@poolID int = -1,
	@walletID int = -1,
	@readlevel int = -1
AS
	DECLARE @minDate DATETIME
	SET @minDate = DATEADD(HOUR, -24, GETDATE())
	
	IF @poolID > 0
	begin
		select * from customerReserve where id = @poolID 
		if @readLevel<1
		begin
			SELECT w.*,
					'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) not in (2) and confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck) AND NOT EXISTS (SELECT * FROM dbo.transactionDetails td WHERE td.transactionID=ct.transactionId AND td.status = 2))
					,'pendingIncome' = (SELECT ISNULL(SUM(ct.toAmountCoin), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
				FROM [dbo].[customerReserveWallet] w
				inner join customerReserve r on r.id = w.reserveID 
			where r.id = @poolID 
		
			SELECT * FROM dbo.customerReserveRule r WHERE r.reserveId = @poolID --and r.coinCode != 'BTC'
		
			SELECT cr.* FROM dbo.customerReserveRule r 
			INNER JOIN dbo.customerReserveConsolidationRule cr ON cr.customerReserveRuleId = r.id
			WHERE r.reserveId = @poolID --and r.coinCode != 'BTC'
		end
	end
	else if @walletID > 0
	begin
		SELECT w.*,
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) not in (2) and confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck) AND NOT EXISTS (SELECT * FROM dbo.transactionDetails td WHERE td.transactionID=ct.transactionId AND td.status = 2))
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.toAmountCoin), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
		  FROM [dbo].[customerReserveWallet] w
		where w.id = @walletID 
	END
	ELSE IF @customerID <=0
	BEGIN
		SELECT r.*,
				'reserveUSDC' = 20000.0,
				'reserveUsedUSDC' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='USDC' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishUSDC' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2 AND destinationProfileID = th.reserveReplenishProfileIDUSDC),0),
				'reserveUSDT' = 500.0,
				'reserveUsedUSDT' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='USDT' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishUSDT' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2  AND destinationProfileID = th.reserveReplenishProfileIDUSDT),0),
				'reserveETH' = 3000.0,
				'reserveUsedETH' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='ETH' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishETH' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2 AND destinationProfileID = th.reserveReplenishProfileIDETH),0),
				'reserveBTC' = 0.0,
				'reserveUsedBTC' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='BTC' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishBTC' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2 AND destinationProfileID = th.reserveReplenishProfileIDBTC),0)
		FROM customerReserve r
			inner join (select min(id) 'id', masterCustomerID from theme th group by masterCustomerID) as t on r.masterCustomerID = t.masterCustomerID 
			inner join theme th on th.id = t.id 
		if @readLevel<1
		begin
			SELECT w.*,
				  'pendingBalance' = (SELECT ISNULL(SUM(amount), 0.0) FROM reserveTransactions WHERE reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) NOT IN (2) AND confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck) AND NOT EXISTS (SELECT * FROM dbo.transactionDetails td WHERE td.transactionID=ct.transactionId AND td.status = 2))
				  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.toAmountCoin), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
				  ,'replenishCustomerID' = th.masterCustomerID,
				  'replenishProfileID' = case when w.coinCode = 'ETH' then th.reserveReplenishProfileIDETH
																	 when w.coinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																	 when w.coinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																	 when w.coinCode = 'BTC' then th.reserveReplenishProfileIDBTC
																end
			  FROM [dbo].[customerReserveWallet] w
				inner join customerReserve r on r.id = w.reserveID 
				inner join (select min(id) 'id', masterCustomerID from theme th group by masterCustomerID) as t on r.masterCustomerID = t.masterCustomerID 
				inner join theme th on th.id = t.id 
		
			SELECT * FROM dbo.customerReserveRule r --where r.coinCode != 'BTC'
		
			SELECT cr.* FROM dbo.customerReserveRule r 
			INNER JOIN dbo.customerReserveConsolidationRule cr ON cr.customerReserveRuleId = r.id
			--where r.coinCode != 'BTC'
		end
	end
	else
	begin
		select cr.* from customerReserve cr
		inner join customer c on c.reserveID = cr.id
		where c.id = @customerID

		if @readLevel<1
		begin
			select * from customerReserveWallet w
			inner join  customerReserve r on r.id = w.reserveID
			inner join customer c on c.reserveID = r.id
			where c.id = @customerID

			SELECT r.* FROM dbo.customerReserve cr
			INNER JOIN dbo.customer c ON c.reserveID = cr.id
			INNER JOIN dbo.customerReserveRule  r ON cr.id = r.reserveId
			WHERE c.id = @customerID

			SELECT cr.* FROM dbo.customerReserve cr
			INNER JOIN dbo.customer c ON c.reserveID = cr.id
			INNER JOIN dbo.customerReserveRule  r ON cr.id = r.reserveId
			INNER JOIN  dbo.customerReserveConsolidationRule crcr ON crcr.customerReserveRuleId = r.id
			WHERE c.id = @customerID
		end
	end
GO


ALTER PROCEDURE [dbo].[spCreateTransactionForNftIncomeDistribution] @nftIncomeDistributionId INT
AS

BEGIN
    DECLARE @customerID INT
       ,@type INT
       ,@destinationProfileID INT
       ,@fromWallet NVARCHAR(100)
       ,@toWallet NVARCHAR(100)
       ,@fromCoinCode NVARCHAR(20)
       ,@toCoinCode NVARCHAR(20)
       ,@network NVARCHAR(10)
	   ,@fromNetwork nvarchar(10)
       ,@transactionSpeeed TINYINT
       ,@fromAmount DECIMAL(38, 18)
       ,@fromAmountFixed BIT
       ,@confirmStatus INT
       ,@notes NVARCHAR(MAX)
       ,@fromWalletBB NVARCHAR(100)
       ,@toWalletBB NVARCHAR(100)
	   ,@isDirectDeposit INT
	   ,@incomeTransactionId INT;

    SET NOCOUNT ON;

	BEGIN TRAN;

    SELECT TOP 1 @customerID = appFrom.customerID
       ,@type = 6
       ,@destinationProfileID =  th.id 
       ,@fromWallet = appfrom.bankID
       ,@toWallet = ISNULL(appto.bankID, nid.address)
       ,@fromCoinCode = t.coinCode
       ,@toCoinCode = t.coinCode
	   ,@fromNetwork = appFrom.network 
       ,@network = appFrom.network 
       ,@transactionSpeeed = 4
       ,@fromAmount = nid.amountCoin
       ,@fromAmountFixed = 1
       ,@confirmStatus = 1
       ,@notes = CONCAT('NFT income distribution. Id: ', nid.id, ' Package: ', n.name)
       ,@fromWalletBB = appFrom.bbWallet
       ,@toWalletBB = ISNULL(appTo.bbWallet, nid.address)
	   ,@incomeTransactionId = ni.transactionId
	   ,@isDirectDeposit = CASE WHEN appFrom.bbWallet IS NULL THEN 1 ELSE 0 END
    FROM dbo.nftIncome ni
        INNER JOIN dbo.nftIncomeDistribution nid WITH(UPDLOCK) ON nid.nftIncomeId = ni.id
        INNER JOIN dbo.customerNft n ON n.id = ni.tokenId
		left join (select masterCustomerID, min(nftDistributionProfileID) id from theme group by masterCustomerID) as th on th.masterCustomerID = isnull(n.distributionCustomerID, ni.serviceCustomerId)
        INNER JOIN vCustomerApp appFrom ON appFrom.id = ni.appId
		LEFT JOIN vCustomerApp appTo ON appTo.id = nid.customerAppID 
        INNER JOIN dbo.etherToken t ON t.id = ni.etherTokenId
    WHERE nid.id = @nftIncomeDistributionId
          AND nid.transactionId IS NULL;

    IF @customerID IS NOT NULL
    BEGIN
		IF @isDirectDeposit=0 AND @destinationProfileID IS NOT NULL
		BEGIN
			EXEC dbo.spSaveTransaction @id = 0
			   ,@customerID = @customerID
			   ,@type = @type
			   ,@destinationProfileID = @destinationProfileID
			   ,@fromWallet = @fromWallet
			   ,@toWallet = @toWallet
			   ,@fromCoinCode = @fromCoinCode
			   ,@toCoinCode = @toCoinCode
			   ,@network = @network
			   ,@fromNetwork = @fromNetwork
			   ,@transactionSpeeed = @transactionSpeeed
			   ,@fromAmount = @fromAmount
			   ,@fromAmountFixed = @fromAmountFixed
			   ,@confirmStatus = @confirmStatus
			   ,@notes = @notes
			   ,@fromWalletBB = @fromWalletBB
			   ,@toWalletBB = @toWalletBB
			   ,@createBy = null
			   ,@nftIncomeDistributionId = @nftIncomeDistributionId;
		END

        UPDATE dbo.nftIncomeDistribution
        SET status = 20,
		feeIssued = CASE WHEN customerAppID IS NULL THEN 1 ELSE feeIssued END,
		transactionId = CASE WHEN @isDirectDeposit = 1 THEN @incomeTransactionId ELSE transactionId END
		WHERE id = @nftIncomeDistributionId;
    END;

	COMMIT;
END;
GO

ALTER proc [dbo].[spSaveFakeRefund]
	@parentTransactionID int
AS
	if not exists(select * from transactions where parentTransactionID =@parentTransactionID and type=8 )
	begin
		insert transactions(
			customerID,
			createBy,
			createDate,
			confirmStatus,
			confirmDate,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			fromAmount,
			toAmount,
			txID,
			type,
			parentTransactionID, 
			fromAmountFiat,
			toAmountFiat,
			fromGroupID,
			toGroupID)
		select customerID,
			null,
			getdate(),
			2,
			getdate(),
			toWallet,
			fromWallet,
			toCoinCode,
			fromCoinCode,
			toAmount,
			case when s.fromAmount<0 then 1 else s.fromAmount end,
			'N/A',
			8,
			@parentTransactionID, 
			case when s.profileType=5 then convert(money,toAmount) else toAmountFiat end,
			case when s.profileType=5 then convert(money,fromAmount) else fromAmountFiat end,
			toGroupID,
			fromGroupID   
		from ( select t.*, p.profileType
				from transactions t 
				left join destinationProfile p on p.id = t.destinationProfileID
				where t.id = @parentTransactionID) s

		declare @customerID int, @type int, @fromGroupID int, @accountID int
		select @customerID = customerID, @type=type, @fromGroupID =fromGroupID 
		from transactions 
		where id = @parentTransactionID 
		
		if @type = 9 and not exists(select appgroupId from customerAccount where customerid = @customerID and typeID in (1,2) and appGroupID = @fromGroupID)
		begin
			select @accountID=id 
			from customerAccount 
			where customerid = @customerID and appGroupID = @fromGroupID

			delete from customerAccountBankBalance
			where id = (select max(id) from customerAccountBankBalance where accountID = @accountID)
		end
	end
GO


ALTER proc [dbo].[spGetUser]
@customerID int = null, 
@themeID int = null,
@masterCustomerID int = null,
@userID int = null,
@email nvarchar(100) = null,
@password nvarchar(200) = null,
@blocked bit = null,
@searchEmail nvarchar(50) = null,
@searchName nvarchar(50) = null,
@searchPhone nvarchar(50) = null,
@searchRegisterDtFrom datetime = null,
@searchRegisterDtTo datetime = null,
@searchActive tinyint = null,
@details bit = null
as
	if isnull(@customerID,0) = 0 and isnull(@themeID,0)= 0 and isnull(@masterCustomerID,0)= 0 and isnull(@email,'') = ''
		THROW 55001, 'UVE:User parent required', 1;
	
	if @email is not null and isnull(@themeID,0)= 0
	begin
		if @details is null
			select u.id
			  ,[username]
			  ,[fname]
			  ,[lname]
			  ,u.[emailAddress]
			  ,u.emailSecurityCode 
			from users u
			where emailAddress = @email 
			and deleteDate is null
			and (@password is null or password = @password)
		else
			select u.* 
				,'kycApprove' = kyc.approveDate 
				,'kycID' = kyc.id 
				,'lastCustomerID' = null
			from users u left join kycField kyc on u.id = kyc.userID and kyc.customerID is null
			where emailAddress = @email 
			and deleteDate is null
			and (@password is null or password = @password)
	end
	else if @email is not null and @themeID > 0
	begin
		select distinct 
		   u.id
		  ,[username]
		  ,[fname]
		  ,[lname]
		  ,u.[emailAddress]
		  ,u.emailSecurityCode 
	    from users u inner join userCustomer uc on u.id = uc.userID 
			inner join customer c on c.id = uc.customerID 
		where emailAddress like @email + '%'
		and u.deleteDate is null
		and c.deleteDate is null
		and c.themeID = @themeID 
		
	end
	else if @customerID > 0
	begin
		SELECT u.[id]
		  ,[username]
		  ,[fname]
		  ,[lname]
		  ,u.[emailAddress]
		  ,u.emailSecurityCode
		  ,[allowTransfer]
		  ,[allowProfiles]
		  ,[allowRecipient]
		  ,[allowInvoices]
		  ,[allowInternalInvoices]
		  ,[allowUsers]
		  ,[allowDepositSchedule] 
		  ,[allowNftAssets]
		  ,[allowNftAssetsEdit]
		  ,[allowReportPL]
		  ,[allowReportTransactions]
		  ,allowMasterUsers
		  ,allowMasterKYC
		  ,allowMasterTransactions
		  ,[allowAccounts]
		  ,[allowTransferRules]
		  ,[createDate]
		  ,[superUser]
		  ,[twoFactorKeyID]
		  ,c.name
		  ,'customerID' = c.id
		FROM [dbo].[users] u inner join userCustomer uc on u.id = uc.userID 
			inner join customer c on c.id = uc.customerID 
		where u.deleteDate is null
		and c.deleteDate is null
		and (@userID is null or u.id = @userID) 
		and customerID = @customerID

		select up.* 
		from users u inner join userDestinationProfile up on u.id = up.userID 
			inner join userCustomer uc on u.id = uc.userID 
		where u.deleteDate is null 
		and (@userID is null or u.id = @userID) 
		and customerID = @customerID
	end
	else
	begin
		SELECT u.[id]
			,[username]
			,u.fname
			,u.lname
			,u.emailAddress
			,u.emailSecurityCode
			,u.phoneMobile
			,u.phoneMobileCountryCode
			,c.countryPhoneCode 
			,u.emailAddressVerified
			,u.phoneMobileVerified
			,u.kycBlockLevel 
			,uc.customers 
			,blockDate
			,blockLevel
			,blockReason
			,u.createDate 
			,'kycApprove' = kyc.approveDate 
			,'kycID' = kyc.id
			,'lastLogin' = logs.loginDate
			,'loginCount' = logs.loginCount 
		FROM [dbo].[users] u 
			inner join (select uc.userid,
							STRING_AGG(CONVERT(NVARCHAR(max),
								c.name 
								+ '~' + cast(c.id as varchar(10)) 
								+ '~' + cast(c.tierID as varchar(10)) 
								+ '~' + cast(c.masterUserID as varchar(10)) 
								+ '~' + convert(varchar(20), c.startDate,101)
								+ '~' +  cast(c.activeStatus as varchar(10)) 
								), ',') 'customers'
						from userCustomer uc inner join customer c on c.id = uc.customerID
							inner join theme th on th.id = c.themeID
						where (@themeID is null or c.themeID = @themeID)
							and (@masterCustomerID is null or th.masterCustomerID = @masterCustomerID) 
							and (@userID is null or uc.userID = @userID)
							and deleteDate is null
						group by uc.userID) as uc on u.id = uc.userID 
			left join kycField kyc on kyc.userID = u.id and kyc.customerID is null
			left join (select userid, 'loginDate' = max(loginDate), 'loginCount' = count(*) 
						from userLoginLog 
						where invalidLogin = 0 and loginDate > dateadd(month,-1,getdate()) 
						group by userid) as logs on u.id = logs.userID 
			left join country c on c.countryCode = u.phoneMobileCountryCode 
			left join (select uc.userid
						from userCustomer uc inner join customer c on c.id = uc.customerID
							inner join theme th on th.id = c.themeID
						where (@themeID is null or c.themeID = @themeID)
							and (@masterCustomerID is null or th.masterCustomerID = @masterCustomerID) 
							and (@userID is null or uc.userID = @userID)
							and @searchName is not null and (c.name like @searchName + '%' or c.company like @searchName + '%')
							and deleteDate is null
						group by uc.userID) as cc on u.id = cc.userID
		where deleteDate is null 
			and (isnull(@blocked,0) = 0 or u.blockLevel > 0 or u.kycBlockLevel > 0)
			and (@searchEmail is null or u.emailAddress like @searchEmail + '%')
			and (@searchName is null or u.fname like @searchName + '%' or u.lname like @searchName + '%' or cc.userID is not null)
			and (@searchPhone is null or u.phoneMobile like @searchPhone)
			and (@searchRegisterDtFrom is null or u.createDate >= @searchRegisterDtFrom)
			and (@searchRegisterDtTo is null or u.createDate < dateadd(day,1,@searchRegisterDtTo))
			and (@searchActive is null or logs.userID > 0)
	end
GO

ALTER proc [dbo].[spGetKYC] 
@id int = null,
@applicantID nvarchar(100) = null,
@lname nvarchar(50) = null,
@fname nvarchar(50) = null,
@fromDt datetime = null,
@toDt datetime = null,
@status int = null,
@flag int = null,
@customerDetails bit = null
as

SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED

declare @ids table (id int, userID int, customerID int, riskScore int null, primary key (id, userid, customerID))

if @id > 0
	insert into @ids (id, userid,customerID) 
	select @id,userID,isnull(customerID,0)
	from kycField kyc
	where id = @id
else if @applicantID is not null
	insert into @ids (id, userid,customerID)
	select id,userID,isnull(customerID,0)
	from kycField kyc
	where kyc.applicantID = @applicantID 
else if isnull(@flag,0) = 0
	insert into @ids 
	select kyc.id, u.id, c.id, -1
	from kycField kyc inner join users u on u.id = kyc.userID 
		inner join customer c on c.masterUserID = u.id
	where (@lname is null or u.lname like @lname + '%')
	and (@fname is null or u.fname like @fname + '%')
	and (@fromDt is null or kyc.submitDate >= @fromDt)
	and (@toDt is null or kyc.submitDate <= @toDt)
	and (@status is null  
			or (@status = 1 and  approveDate is null and rejectDate is null)
			or (@status = 2 and  approveDate is not null and rejectDate is null)
			or (@status = 3 and  approveDate is null and rejectDate is not null)
		)
/*else if @flag = 1 --flagged transaction 
	insert into @ids
	select kyc.id, u.id, c.id, sum(r.riskScore)
	from transactionsMonitorRule tR
		inner join monitorRule r on r.id = tr.ruleID and reviewDate is null
		inner join customer c on c.id = tr.customerID 
		inner join kycField kyc on kyc.userID = c.masterUserID 
		inner join users u on u.id = kyc.userID 
	where (@lname is null or u.lname like @lname + '%')
	and (@fname is null or u.fname like @fname + '%')
	and (@fromDt is null or tR.createDate >= @fromDt)
	and (@toDt is null or tR.createDate <= @toDt)
	and (@status is null  
			or (@status = 1 and  approveDate is null and rejectDate is null)
			or (@status = 2 and  approveDate is not null and rejectDate is null)
			or (@status = 3 and  approveDate is null and rejectDate is not null)
		)
	group by kyc.id,u.id,c.id*/
else if @flag > 0 -- = 2 --flagged users/accounts
	insert into @ids
	select kyc.id, u.id, c.id, sum(r.riskScore)
	from customerMonitorRule cR
		inner join monitorRule r on r.id = cr.ruleID and cr.whitelistDate is null and (cr.reviewDate is null or cr.reviewDate < cr.lastTriggerDate)
		inner join customer c on c.id = cr.customerID 
		inner join kycField kyc on kyc.userID = c.masterUserID  
		inner join users u on u.id = kyc.userID 
	where (@lname is null or u.lname like @lname + '%')
	and (@fname is null or u.fname like @fname + '%')
	and (@fromDt is null or cr.lastCheckDate >= @fromDt)
	and (@toDt is null or cr.lastCheckDate <= @toDt)
	and (@status is null  
			or (@status = 1 and  approveDate is null and rejectDate is null)
			or (@status = 2 and  approveDate is not null and rejectDate is null)
			or (@status = 3 and  approveDate is null and rejectDate is not null)
		)
	group by kyc.id,u.id,c.id


if @id is not null or @applicantID is not null
begin

	select kyc.[id]
		,kyc.[userID]
		,'customerID' = isnull(kyc.[customerID],ids.customerID) 
		,kyc.[createDate]
		,[submitDate]
		,[rejectDate]
		,[approveDate]
		,[rejectMessage]
		,[rejectRequest]
		,[dob]
		,[ssn]
		,[ssnID]
		,[countryCode]
		,kyc.[address1]
		,kyc.[address2]
		,kyc.[city]
		,kyc.[state]
		,[postalCode]
		,[occupation]
		,[grossIncome]
		,[incomeSource]
		,[accountPurpose]
		,[depositVolume]
		,[depositNumber]
		,[withdrawVolume]
		,[withdrawNumber]
		,[bankRoutingNum]
		,[bankAccountNum]
		,[bankAccounType]
		,[bankNotes]
		,[electronicSignature1]
		,[electronicSignature2]
		,[legalName]
		,[companyType]
		,[taxID]
		,[businessDescription]
		,[website]
		,[businessDate]
		,[publicBusiness]
		,[beneficialOwners]
		,[operatingAddress]
		,[applicantID]
		,u.fname
		,u.lname
		,u.emailAddress
		,u.phoneMobile
		,u.phoneMobileCountryCode
		,u.emailAddressVerified
		,u.phoneMobileVerified
		,c.businessAccountType
		,'masterUserKycID' = case when isnull(kyc.customerID,0) = 0 then 0
						else (select top 1 id from kycField where userID = kyc.userID and customerid is null order by id desc)
						end 
		,'themeURL' = t.url
		,activeCustomerID 
		,'activeCustomerName' = ac.name 
	from kycField kyc inner join @ids ids on kyc.id = ids.id
		inner join users u on kyc.userID = u.id 
		left join customer c on c.id = kyc.customerID 
		left join theme t on t.id = kyc.activeThemeID 
		left join customer ac on ac.id = kyc.activeCustomerID 
	order by  kyc.submitDate 

	select i.id,
		kycID,
		typeID,
		imgID,
		filename,
		verified 
	 from kycImage i inner join @ids ids on i.kycID = ids.id 

	 select ids.customerID, r.ruleID, max(whitelistDate) 'whitelistDate'
	 from customerMonitorRule r inner join @ids ids on r.customerID = ids.customerID 
	 where whitelistDate is not null
	 group by ids.customerID, r.ruleID

	 if @customerDetails is null
		 select c.id, c.name, c.activeStatus, c.tierID   
		 from customer c inner join @ids ids on c.masterUserID = ids.userID 
	 else
 		 select c.id, c.name, c.activeStatus, c.tierID
			,'balance' = activity.coinBalance 
			,'total' = activity.activityTotal
			,'total30' =  activity.activity30Days
		 from customer c 
			inner join @ids ids on c.masterUserID = ids.userID 
			cross apply dbo.ftCustomerActivity(c.id) activity

end
else
	select kyc.[id]
		,kyc.[userID]
		,'customerID' = isnull(kyc.[customerID],ids.customerID) 
		,kyc.[createDate]
		,[submitDate]
		,[rejectDate]
		,[approveDate]
		,[rejectMessage]
		,[rejectRequest]
		,[dob]
		,[ssn]
		,[ssnID]
		,[countryCode]
		,kyc.[address1]
		,kyc.[address2]
		,kyc.[city]
		,kyc.[state]
		,[postalCode]
		,[occupation]
		,[grossIncome]
		,[incomeSource]
		,[accountPurpose]
		,[depositVolume]
		,[depositNumber]
		,[withdrawVolume]
		,[withdrawNumber]
		,[bankRoutingNum]
		,[bankAccountNum]
		,[bankAccounType]
		,[bankNotes]
		,[electronicSignature1]
		,[electronicSignature2]
		,[legalName]
		,[companyType]
		,[taxID]
		,[businessDescription]
		,[website]
		,[businessDate]
		,[publicBusiness]
		,[beneficialOwners]
		,[operatingAddress]
		,[applicantID]
		,u.fname
		,u.lname
		,u.emailAddress
		,u.phoneMobile
		,u.phoneMobileCountryCode
		,u.emailAddressVerified
		,u.phoneMobileVerified
		,c.name
		,'balance' = activity.coinBalance 
		,'total' = activity.activityTotal
		,'total30' =  activity.activity30Days
		,ids.riskScore
		,c.startDate  
		,'themeURL' = t.url
		,activeCustomerID 
		,'activeCustomerName' = ac.name 
	from @ids ids 
		inner join users u on ids.userID = u.id 
		inner join customer c on ids.customerID = c.id 
		inner join kycField kyc on kyc.id = ids.id
		left join theme t on t.id = kyc.activeThemeID 
		left join customer ac on ac.id = kyc.activeCustomerID 
		cross apply dbo.ftCustomerActivity(c.id) activity
	order by  kyc.submitDate 
GO

ALTER proc [dbo].[spGetTransactions]
@customerID int,
@type int,
@searchTypes nvarchar(100) = null,
@fromDt datetime = null,
@toDt datetime = null,
@profileID int = null,
@profileIDs nvarchar(max) = null,
@status nvarchar(max) = null,
@invoice int = null,
@scheduleID int = null,
@parentTransactionID int = null,
@exchangeTicketID int = null,
@toWallet nvarchar(50) = null,
@archived bit = null,
@id int = null,
@walletAddress nvarchar(max) = null,
@coinCode nvarchar(30) = null,
@multiCoin bit = null,
@ids nvarchar(max) = null,
@minFiatAmount money = null,
@maxFiatAmount money = null,
@recCount int = null,
@recentOnly bit = null,
@webCall bit = null,
@includeRefunds bit = null
WITH RECOMPILE
AS
	SET ARITHABORT ON

declare @P_id int = null,
		@P_customerID int,
		@P_type int
--@P_fromDt datetime = null,
--@P_toDt datetime = null,
--@P_profileID int = null,
--@P_status nvarchar(max) = null,
--@P_invoice int = null,
--@P_scheduleID int = null,
--@P_parentTransactionID int = null,
--@P_exchangeTicketID int = null,
--@P_toWallet nvarchar(50) = null,
--@P_archived bit = null,
--@P_walletAddress nvarchar(max) = null,
--@P_coinCode nvarchar(30) = null,
--@P_multiCoin bit = null,
--@P_ids nvarchar(max) = null,
--@P_recCount int = null,
--@P_recentOnly bit = null,
--@P_webCall bit = null,
--@P_includeRefunds bit = null

SELECT @P_id = @id, @P_customerID = @customerID, @P_type = @type

	declare @groups table (groupID int)
	if @walletAddress is not null and @P_customerID > 0
	begin
		declare @wallets table (address nvarchar(200))
		insert into @wallets select * from string_split(@walletAddress,',')

		if @multiCoin = 1
			insert into @groups select groupID from customerApp WITH(NOLOCK) where customerid = @P_customerID and (bankID in (select address from @wallets) or bbWallet in (select address from @wallets)) and bankName = isnull(@coinCode,bankName)
		else
			insert into @groups select groupID from customerApp WITH(NOLOCK) where customerid = @P_customerID and bankID in (select address from @wallets) and bankName = isnull(@coinCode,bankName)
	end
	
	declare @statuses table (status int)
	insert into @statuses select cast(value as int) from string_split(@status,',')

	declare @types table (type int)
	insert into @types select cast(value as int) from string_split(@searchTypes,',')

	if @recCount is null and @recentOnly = 1
		select @recCount = 30
	else if @recCount is null
		select @recCount = 2000

	declare @apps table (id int primary key, groupID int, bankName nvarchar(50), name nvarchar(100), bankID nvarchar(100),lockedType int)
	if @P_customerID > 0
		insert @apps 
		select max(id), groupID, bankName, name,bankID,lockedType
		from customerApp WITH(NOLOCK)
		where customerid = @P_customerID 
			and deleteDate is null
			and archiveDate is null
			and network != ''
		group by groupID, bankName,name,bankID,lockedType

	declare @idTable table (id int)
	declare @invoices table (id int, groupNameExists bit, subTotal money, status varchar(20))

	
	if @ids is not null
		insert @idTable 
		select id from transactions t WITH(NOLOCK)
		where id in (select convert(int, value) from string_split(@ids,','))
		and (@P_customerID = -1 or t.customerid = @P_customerID) 
	else if @P_id is not null
		insert @idTable 
		select id from transactions t WITH(NOLOCK)
		where id = @P_id
		and (@P_customerID = -1 or t.customerid = @P_customerID) 
	else if @recentOnly = 1
	begin
		declare @errorLevel table (txt nvarchar(100), lvl tinyint)
		insert into @errorLevel select 'waiting', 1
		insert into @errorLevel select 'in-progress', 1
		insert into @errorLevel select 'cancelled by', 1
		insert into @errorLevel select 'Requesting more gas', 1
		insert into @errorLevel select 'not enough', 2
		insert into @errorLevel select 'Preparing reserves', 2
		insert into @errorLevel select 'Gas Price is', 2
		insert into @errorLevel select 'Transfer amount exceeds', 2
		insert into @errorLevel select 'may take up', 2
		insert into @errorLevel select 'Account already has pending tasks', 2
		insert into @errorLevel select 'above allowed threshold', 2
		insert into @errorLevel select 'Exchange limit', 2

		insert into @idTable 
		select top (@recCount) t.id
		from transactions t WITH(NOLOCK)
		where t.customerid = @P_customerID
		and (t.createDate >= @fromDt or confirmStatus in(-2,-1,1,4,5,6,7,8,9) )
		and [type] != 14
		order by case when confirmStatus in (0,2,3) then 0
					when t.lastError is null then 1
					else isnull((select max(lvl) + 1 from @errorLevel where CHARINDEX (txt,t.lastError)>0),4)
				end desc, createDate desc
	end
	else
		insert into @idTable 
		select t.id
		from transactions t WITH(NOLOCK)
			left join @apps w2 on t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName)
		where (@P_customerID = -1 or t.customerid = @P_customerID) 
			and (@P_type=-1 or t.[type] = @P_type)
			and (@P_type not in (8,10) or t.destinationProfileID >0 or @includeRefunds =1)
			and (@fromDt is null or t.createDate >= @fromDt or (@includeRefunds =1 and t.createDate is null))
			and (@toDt is null or t.createDate <= dateadd(day,1,@toDt))
			and (@profileID is null or t.destinationProfileID = @profileID)
			and (@profileIDs is null or t.destinationProfileID in (select cast(value as int) from string_split(@profileIDs,',')))
			and (@status is null or (@status <> '-1' and t.confirmStatus in (select status from @statuses)) or (@status = '-1' 
																						and t.confirmStatus in(1,4,5,6,7,8,9) 
																						))
			and (@searchTypes is null or t.type in (select type from @types))
			and (@scheduleID is null or t.scheduleID = @scheduleID) 
			and (@parentTransactionID is null or t.parentTransactionID = @parentTransactionID)
			and (@exchangeTicketID is null or t.exchangeTicketID = @exchangeTicketID)
			and (@toWallet is null or t.toWallet like @toWallet + '%')
			and (@archived is null or (@archived = 0 and t.archiveDate is null) or (@archived = 1 and t.archiveDate is not null))
			and (@invoice is null 
					or (@invoice=1 and t.[externalPublicInvoiceID] is not null and t.[externalPrivateInvoiceID] is not null and t.[internalInvoiceID] is not null)
					or (@invoice=2 and t.[internalInvoiceID] is not null)
					or (@invoice=3 and t.[externalPublicInvoiceID] is not null )
					or (@invoice=4 and t.[externalPrivateInvoiceID] is not null )
					or (@invoice=5 and t.[internalInvoiceID] is null)
					or (@invoice=6 and t.[externalPublicInvoiceID] is null )
					or (@invoice=7 and t.[externalPrivateInvoiceID] is null )
				)
			and (@P_id is null or t.id = @P_id)
			and (@walletAddress is null or t.fromGroupID in (select groupID from @groups) or t.toGroupID in (select groupID from @groups))
			and (@ids is null or t.id in (select id from @idTable))
			and (@walletAddress is null or t.type != 1 or isnull(w2.lockedType,0) !=7 or isnull(t.fromWalletBB,'') != '' )
			and (@minFiatAmount is null or t.fromAmountFiat >= @minFiatAmount or t.toAmountFiat >= @minFiatAmount)
			and (@maxFiatAmount is null or t.fromAmountFiat < @maxFiatAmount or t.toAmountFiat < @maxFiatAmount)
			and (@webCall is null or [type] != 14)

	if @webCall = 1 and @recentOnly is null
		insert into @invoices 
		select i.id, 
			i.groupNameExists,
			'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
			'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end
		from payoutInvoice i WITH(NOLOCK) 
			inner join transactions t WITH(NOLOCK) on t.externalPrivateInvoiceID = i.id 
			inner join @idTable ids on ids.id = t.id 
			inner join payoutInvoiceItem item WITH(NOLOCK) on i.id = item.invoiceID 
		group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists

	if @webCall is null
		SELECT top (@recCount) 
			'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
							  when t.confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
							  else t.createDate end
		  ,t.customerID 
		  ,t.[id]
		  ,t.[scheduleID]
		  ,t.[parentTransactionID]
		  ,'destinationProfileID' = p.id 
		  ,t.[fromWallet]
		  ,t.[toWallet]
		  ,t.[fromCoinCode]
		  ,t.[toCoinCode]
		  ,t.[fromAmount]
		  ,t.[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
		  ,t.[toAmount]
		  ,t.[toAmountFiat]
		  ,t.[txID]
		  ,t.[confirmStatus]
		  ,t.[confirmDate]
		  ,t.[type]
		  ,t.[createDate]
		  ,t.[createBy]
		  ,t.[notes]
		  ,t.[externalPrivateInvoiceID] 
		  ,t.[externalPublicInvoiceID] 
		  ,t.[externalSalesInvoiceID]
		  ,t.[internalInvoiceID]
		  ,'name' = case when t.type = 2 then 'Service Fee'
						when t.type = 3 then 'Tax Fee'
						when t.type = 6 and t.toWallet = 'burn' then 'Burn'
						when t.type = 10 then 'Fee Escrow'
						when t.type = 9 and t.toWallet like 'invest:%' then 'Stake'
						when t.type != 9 then p.name 
						when w1.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups))  then 'To'
						when w2.id is not null then 'From'
						else 'unknown'
					end
		  ,'description' = case when t.type = 2 then ''
								when t.type = 6 and t.toWallet = '' then ''
								when t.type = 10 then 'Replenishment'
								when t.type != 9 then left(p.description,20)
								when w2.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups)) then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
								when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
								else 'unknown'
						end
		  ,'fromAccountName' = ca1.name
		  ,'fromAccountID' = ca1.id
		  ,'toAccountName' = case when t.type = 2 then ''
								when t.type = 10 then 'Replenishment'
								else isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
						end
		  ,'toAccountID' = ca2.id
		  ,'profileType' = p.profileType
		  ,'withdrawExchangeID' = app.exchangeID 
		  ,t.[invoice]
		  ,t.[po]
		  ,t.transactionSpeeed
		  ,t.allowedSlippage 
		  ,t.allowedFiatLoss
		  ,t.allowedRetries
		  ,t.maxAmountOverride
		  ,t.exchangeTicketID
		  ,t.exchangeState
		  ,t.exchangePauseReason 
		  ,t.exchangeData 
		  ,t.agreementID
		  ,'runningBalance' = null--b.balance 
		  ,t.timeToComplete
		  ,t.replenishAmountFiat
		  ,'lastError' = left(t.lastError,300)
		  ,t.lastErrorDate 
		  ,'publicInvoiceID' = t.externalPublicInvoiceID 
		  ,'publicInvoiceStatus' = null --case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
		  ,'privateInvoiceID' = t.externalPrivateInvoiceID 
		  ,'privateInvoiceStatus' = i.status
		  ,'salesInvoiceID' = t.externalSalesInvoiceID 
		  ,'salesInvoiceStatus' = null --case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
		  ,'subTotal' = case when t.type in (1,8,9) then t.toAmountFiat else i.subTotal end
		  ,'networkFee' = null--iPrivate.networkFee 
		  ,'exchangeFee' = null --iPrivate.exchangeFee
		  ,'groupNameExists' = i.groupNameExists
		  ,t.withdrawInvoiceID   
		  ,t.refundTxID  
		  ,'withdrawBankName' = app.bankName 
		  ,'publicQBcat' = aPu.accountingCategory
		  ,'privateQBcat' = aPr.accountingCategory 
		  ,t.archiveDate 
		  ,'createByName' = null--u.fname
		  ,t.reserveProfileID
		  ,t.reserveAmount 
		  ,t.toAmountFixed
		  ,t.fromAmountFixed  
		  ,t.estimateFee
		  ,t.fromNetwork 
		  ,t.network
		  ,t.exchangeProviderType
		  ,t.exchangeProviderAppID 
		  --,'additionalReserve' = reserves.amount 
		  ,'reserveCount' = null--reserve.ct 
		  ,'reserveWallet' = reserveDetail.fromWallet 
		  ,'reserveTx' = reserveDetail.txID 
		  ,t.cancelBy 
		  ,t.lostTxID
		  ,t.sendTxDate
		  ,'activeTransactions' = 0
							/*	is needed for app.ClearGas which is temporary disabled
							case when @status not in (4,8) then 0
										else (select count(1) 
												from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
												where tt.id != t.id
												and tt.confirmStatus not in (2,3)
											)
								  end*/
		  ,'agreement' = null--aat.name
		  ,'detailID' = null--d.id
		  ,'detailError' = null--d.lastError
		  ,t.toGroupID
		  ,t.fromGroupID 
		  ,'gasStatus' = null--case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
		  ,'feeStatus' = null--isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
		  ,t.fromWalletBB
		  ,t.toWalletBB
		  ,t.txIDBB
  		  ,t.confirmStatusBB
		  ,t.lastError
		  ,t.exchangeStateDate
		  ,t.notVisible
		  ,c.themeID
		  ,c.notificationChatID 
		  ,'customerName' = c.name
		  ,t.estimateCoinAmount
		  ,'versionStamp' = convert(bigint,t.versionStamp) 
		FROM [dbo].[transactions] t WITH(NOLOCK)
			inner join @idTable ids on t.id = ids.id 
			inner join dbo.customer c ON c.id = t.customerID
			left join [destinationProfile] p on p.id = t.destinationProfileID
			left join customerAddress aPr on aPr.id = p.addressID
			left join @invoices i on t.externalPrivateInvoiceID = i.id 
			left join customerApp app WITH(NOLOCK) on @fromDt is not null and app.id = p.withdrawAppID 
			left join customerAddress aPu on apu.id = p.publicAddressID 
			left join @apps w1 on t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName  --and t.fromWallet = @walletAddress 
			left join @apps w2 on t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName)  --and t.toWallet = @walletAddress 
			left join customerAccount ca1 WITH(NOLOCK) on w1.groupID = ca1.appGroupID and ca1.deleteDate is null
			left join customerAccount ca2 WITH(NOLOCK) on w2.groupID = ca2.appGroupID and ca2.deleteDate is null
			left join reserveTransactions reserveDetail on reserveDetail.parentTransactionID = t.id and reserveDetail.coinCode = t.fromCoinCode and reserveDetail.confirmStatus = 2
		order by sortOrder desc
	else
		SELECT top (@recCount) 
			'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
							  when t.confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
							  else t.createDate end
		  ,t.customerID 
		  ,t.[id]
		  ,t.[scheduleID]
		  ,t.[parentTransactionID]
		  ,'destinationProfileID' = p.id 
		  ,t.[fromWallet]
		  ,t.[toWallet]
		  ,t.[fromCoinCode]
		  ,t.[toCoinCode]
		  ,t.[fromAmount]
		  ,t.[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
		  ,t.[toAmount]
		  ,t.[toAmountFiat]
		  ,t.[txID]
		  ,t.[confirmStatus]
		  ,t.[confirmDate]
		  ,t.[type]
		  ,t.[createDate]
		  ,t.[createBy]
		  ,t.[notes]
		  ,t.[externalPrivateInvoiceID] 
		  ,t.[externalPublicInvoiceID] 
		  ,t.[externalSalesInvoiceID]
		  ,t.[internalInvoiceID]
		  ,'name' = case when t.type = 2 then 'Service Fee'
						when t.type = 3 then 'Tax Fee'
						when t.type = 6 and t.toWallet = 'burn' then 'Burn'
						when t.type = 10 then 'Fee Escrow'
						when t.type = 9 and t.toWallet like 'invest:%' then 'Stake'
						when t.type = 9 and t.fromWallet like 'invest:%' then 'Withdraw Stake'
						when t.type != 9 then p.name 
						when w1.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups))  then 'To'
						when w2.id is not null then 'From'
						else 'unknown'
					end
		  ,'description' = case when t.type = 2 then ''
								when t.type = 6 and t.toWallet = '' then ''
								when t.type = 10 then 'Replenishment'
								when invO.name is not null then invO.name 
								when t.type != 9 then left(p.description,20)
								when w2.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups)) then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
								when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
								else 'unknown'
						end
		  ,'fromAccountName' = case 
		  							when t.type = 9 and t.toWallet like 'invest:%' then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
									when invO.name is not null then  isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
								else ca1.name
						end
		  ,'fromAccountID' = ca1.id
		  ,'toAccountName' = case when t.type = 2 then ''
								when t.type = 10 then 'Replenishment'
								else isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
						end
		  ,'toAccountID' = ca2.id
		  ,'profileType' = p.profileType
		  ,'withdrawExchangeID' = app.exchangeID 
		  ,t.[invoice]
		  ,t.[po]
		  ,t.transactionSpeeed
		  ,t.allowedSlippage 
		  ,t.allowedFiatLoss
		  ,t.allowedRetries
		  ,t.maxAmountOverride
		  ,t.exchangeTicketID
		  ,t.exchangeState
		  ,t.exchangePauseReason 
		  ,t.exchangeData 
		  ,t.agreementID
		  ,'runningBalance' = b.balanceFiat
		  ,t.timeToComplete
		  ,t.replenishAmountFiat
		  ,'lastError' = left(t.lastError,300)
		  ,t.lastErrorDate 
		  ,'publicInvoiceID' = t.externalPublicInvoiceID
		  ,'publicInvoiceStatus' = null--case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
		  ,'privateInvoiceID' = t.externalPrivateInvoiceID
		  ,'privateInvoiceStatus' = null--iPrivate.status
		  ,'salesInvoiceID' = t.externalSalesInvoiceID
		  ,'salesInvoiceStatus' = null --case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
		  ,'subTotal' = case when t.type in (1,8,9) then t.toAmountFiat else i.subTotal end
		  ,'networkFee' = null--iPrivate.networkFee 
		  ,'exchangeFee' = null --iPrivate.exchangeFee
		  ,i.groupNameExists
		  ,t.withdrawInvoiceID   
		  ,t.refundTxID  
		  ,'withdrawBankName' = app.bankName 
		  ,'publicQBcat' = aPu.accountingCategory
		  ,'privateQBcat' = aPr.accountingCategory 
		  ,t.archiveDate 
		  ,'createByName' = u.fname
		  ,t.reserveProfileID
		  ,t.reserveAmount 
		  ,t.toAmountFixed
		  ,t.fromAmountFixed  
		  ,t.estimateFee
		  ,t.fromNetwork 
		  ,t.network
		  ,t.exchangeProviderType
		  ,t.exchangeProviderAppID 
		  --,'additionalReserve' = reserves.amount 
		  ,'reserveCount' = reserve.ct 
		  ,'reserveWallet' = reserveDetail.fromWallet 
		  ,'reserveTx' = reserveDetail.txID 
		  ,t.cancelBy 
		  ,t.lostTxID
		  ,t.sendTxDate
		  ,'activeTransactions' = 0
							/*	is needed for app.ClearGas which is temporary disabled
							case when @status not in (4,8) then 0
										else (select count(1) 
												from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
												where tt.id != t.id
												and tt.confirmStatus not in (2,3)
											)
								  end*/
		  ,'agreement' = aat.name
		  ,'detailID' = d.id
		  ,'detailError' = d.lastError
		  ,t.toGroupID
		  ,t.fromGroupID 
		  ,'gasStatus' = case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
		  ,'feeStatus' = isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
		  ,t.fromWalletBB
		  ,t.toWalletBB
		  ,t.txIDBB
  		  ,t.confirmStatusBB
		  ,t.lastError
		  ,t.exchangeStateDate
		  ,t.notVisible
		  ,c.themeID
		  ,c.notificationChatID
		  ,'CustomerName' = c.name
		  ,t.estimateCoinAmount
		  ,'versionStamp' = convert(bigint,t.versionStamp) 
		FROM [dbo].[transactions] t WITH(NOLOCK)
			inner join @idTable ids on t.id = ids.id 
			inner join dbo.customer c ON c.id = t.customerID
			left join [destinationProfile] p on p.id = t.destinationProfileID
			left join customerAddress aPr on aPr.id = p.addressID 
			left join customerApp app WITH(NOLOCK) on @fromDt is not null and app.id = p.withdrawAppID 
			left join customerAddress aPu on apu.id = p.publicAddressID 
			left join @invoices i on t.externalPrivateInvoiceID = i.id 
			left join @apps w1 on t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName  --and t.fromWallet = @walletAddress 
			left join @apps w2 on t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName)  --and t.toWallet = @walletAddress 
			left join customerAccount ca1 WITH(NOLOCK) on w1.groupID = ca1.appGroupID and ca1.deleteDate is null
			left join customerAccount ca2 WITH(NOLOCK) on w2.groupID = ca2.appGroupID and ca2.deleteDate is null
			left join customerAccountBalance b on t.id = b.transactionID and ( 
				(t.type in (1,8)  and b.accountID = ca2.id)
				or
				(t.type not in (1,8,9) and b.accountID = ca1.id)
				or 
				(t.type = 9 and ca2.id = b.accountID and w1.groupID not in (select groupID from @groups) )
				or 
				(t.type = 9 and ca1.id = b.accountID and w1.groupID in (select groupID from @groups) )
				)
			--left join payoutInvoice iPublic WITH(NOLOCK) on t.externalPublicInvoiceID = iPublic.id
			--left join payoutInvoice iSales WITH(NOLOCK) on t.externalSalesInvoiceID  = iSales.id
			--left join (select i.id, 
			--			'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
			--			'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
			--			i.networkFee,
			--			i.exchangeFee,
			--			i.groupNameExists  
			--		   from payoutInvoice i WITH(NOLOCK) inner join payoutInvoiceItem item WITH(NOLOCK) on i.id = item.invoiceID 
			--		   where i.createDate >= dateadd(day,-1,@fromDt)
			--		   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists 
			--		  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
			--left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
			left join (select coinCode, 'ct' = count(*), 'tID' = parentTransactionID from reserveTransactions where confirmStatus != 3 group by parentTransactionID, coinCode) as reserve on t.id = reserve.tID  and t.fromCoinCode = reserve.coinCode 
			left join reserveTransactions reserveDetail on reserveDetail.parentTransactionID = t.id and reserveDetail.coinCode = t.fromCoinCode and reserveDetail.confirmStatus = 2
			left join users u on u.id = t.createBy 
			left join (select transactionID, min(agreementID) 'agreementID' from transactionAgreements group by transactionID)  ta on t.id = ta.transactionID 
			left join agreement ag on ag.id= ta.agreementID 
			left join agreementTrigger aat on aat.id = ag.triggerID 
			left join (select d.transactionID, 'id' = max(d.id)
						from transactionDetails d WITH(NOLOCK)
							inner join @idTable ids on d.transactionID = ids.id 
						where transactionID > 0
						and d.dt >= @fromDt
						group by d.transactionID) as detailIDs on t.id = detailIDs.transactionID 
			left join (select d.transactionID, 'id' = max(d.id)
						from transactionDetails d WITH(NOLOCK)
							inner join @idTable ids on d.transactionID = ids.id 
						where transactionID > 0
						and isGas = 1
						and d.dt >= @fromDt
						group by d.transactionID) as detailIDs2 on t.id = detailIDs2.transactionID 
			left join transactionDetails d on d.id = detailIDs.id 
			left join transactionDetails dGas on dGas.id = detailIDs2.id 
			left join (select parentTransactionID, id = max(t.id)
						from transactions t WITH(NOLOCK)
							inner join @idTable ids on t.id = ids.id 
						where parentTransactionID > 0
						and type = 10
						and createDate >= @fromDt
						group by parentTransactionID) as tFeeIDs on tFeeIDs.parentTransactionID = t.id 
			left join transactions tFee WITH(NOLOCK) on tFee.id = tFeeIDs.id 
			left join invest inv on inv.id = t.investID 
			left join investOffer invO on invO.id = inv.offerID 
		order by sortOrder desc

	if @webCall = 1
		select 'id'=null where 1=0
	else
		select d.*, c.fiatCode, c.themeID 
		from transactionDetails d WITH(NOLOCK) inner join transactions t WITH(NOLOCK) on t.id = d.transactionID 
			inner join customer c on c.id = t.customerID
		where (@P_customerID = -1 or t.customerid = @P_customerID)
			and (@status is null or (@status <> '-1' and confirmStatus in (select status from @statuses) or (@status = '-1' 
																						and t.confirmStatus in(1,4,5,6,7,8,9) 
																						) or @P_id is not null))
			and (@P_type =-1 or (@P_type =8 and t.type =8))
			and (@status is not null or t.id = @id)
			and @walletAddress is null
			and @fromDt is null
			and @toDt is null
			and @profileID is null
			and @scheduleID is null
			and @ids is null
			and @exchangeTicketID is null
		order by d.id 

	if @webCall = 1 and @P_id > 0
		select a.*, 'uName' = u.fname + ' ' + u.lname , 'uID' = u.id  
		from transactionsApproval a 
			left join users u on u.id = isnull(a.approveBy1aID,isnull(a.approveBy1bID,a.approveBy1cID))
		where transactionID = @id
	else
		select 'id'=null where 1=0
GO

ALTER proc [dbo].[spGetEventLog]
@customerID int = null,
@userID int,
@fromDt datetime = null,
@toDt datetime = null
as
if @fromDt is null
	select @fromDt = dateadd(MONTH,-1,getdate())
if @toDt is null
	select @toDt = getdate()

select 
	e.id,
	dt,
	'type' = case when typeID = 1 and t.type = 9 then 'Transfer Funds'
				when typeID = 1 and t.type != 9 then 'Outgoing Funds'
				when typeID = 2 then 'Incoming Funds'
				when typeID = 3 then 'New Payee'
				when typeID = 4 then 'New User'
				when typeID = 5 then 'User Modification'
				when typeID = 6 then 'User Removed'
				when typeID = 7 then 'Key Export'
				when typeId = 8 then 'User Login'
				when typeId = 9 then 'User Logoff'
				when typeId = 11 then 'Payment Schedule'
				when typeId = 12 then 'Authentication'
			end,
	'detail' = case when typeID = 1 and t.type in (2,3,4) then 'fee'
				when typeID = 1 then isnull(p.name,'') + ' ' + cast(t.fromAmountFiat as nvarchar(50))
				when typeID = 3 then p.name 
				when typeID in (4,5,8) then u.username 
				when typeID in (5,9) then u.username + ' ' + details 
				when typeID = 7 then right(a.bankID,4)
				when typeID = 11 then cast(s.amountFiat as nvarchar(50))
				when typeID = 12 then details + ' (' + case when flag=0 then 'pass' when flag=1 then 'incomplete' when flag=2 then 'fail' end + ')'
		   end,
	'createdBy' = case when typeID in (8,9) then '' else u2.username end, 
	dangerScore,
	dangerScoreReason,
	c.name,
	c.tag 
from globalStaffingAudit.dbo.eventLog e
	left join customer c on c.id = e.customerID 
	left join transactions t on t.id = e.transactionID 
	left join users u on u.id = e.userID 
	left join users u2 on u2.id = e.createdBy 
	left join customerApp a on a.id = e.appID 
	left join destinationProfile p on p.id = e.profileID 
	left join transactionSchedule s on s.id = e.scheduleID 
where (
		(e.userID = @userID and (@customerID is null or isnull(e.customerID,@customerID) = @customerID))
		or e.customerID in (select customerID from customer c inner join userCustomer uc on c.id = uc.customerID where masterUserID = @userID and c.id = @customerID) 
		or (e.userID in (select userid from customer c inner join userCustomer uc on c.id = uc.customerID where masterUserID = @userID and c.id = @customerID) and e.customerID is null) 
	)
	and dt >= @fromDt 
	and (typeID != 8 or e.customerID is not null)
order by e.id desc
GO

ALTER proc [dbo].[spSaveUser]
	@operatorUserID int,
	@customerID int,
	@id int,
	@username nvarchar(50) = null,
	@password nvarchar(50) = null,
	@pin nvarchar(10) = null,
	@fname nvarchar(50) = null,
	@lname nvarchar(50) = null,
	@emailAddress nvarchar(50) = null,
	@emailAddressVerified bit = null,
	@phoneMobileCarrier nvarchar(100) = null,
	@phoneMobileCountryCode nvarchar(10) = null,
	@phoneMobile nvarchar(50) = null,
	@phoneMobileVerified bit = null,
	@emailSecurityCode nvarchar(100) = null,
	@allowTransfer bit = null,
	@allowProfiles bit = null,
	@allowRecipient bit = null,
	@allowInvoices bit = null,
	@allowUsers bit = null,
	@allowDepositSchedule bit = null,
	@allowInternalInvoices bit = null,
	@allowNftAssets bit = NULL,
	@allowNftAssetsEdit bit = null,
	@allowReportPL bit = NULL,
	@allowReportTransactions bit = NULL,
	@allowMasterUsers bit = null, 
	@allowMasterKYC bit = null, 
	@allowMasterTransactions bit = null,
	@allowAccounts bit = null,
	@allowTransferRules bit = null,
	@twoFactorKeyID nvarchar(500) = null,
	@passResetRequired bit = null,
	@blockLevel tinyint = null,
	@blockReason nvarchar(150) = null,
	@lastContactVerificationDate datetime = null,
	@secretQuestionsID nvarchar(500) = NULL,
	@removeFlag tinyint = null,
	@dangerScore int = null,
	@dangerScoreReason nvarchar(100) = null,
	@kycBlockDate datetime = null,
	@kycBlockReason nvarchar(500) = null,
	@kycBlockLevel tinyint = null,
	@returnExisting bit = null
as

declare @newRecord bit = 0

if @username != '' and exists(select 1 from users where deleteDate is null and username = @username and id != @id)
begin
	/*
	if @id = -1  --try to add existing user to new company
	begin
		select @id = id from users where deleteDate is null and username = @username and exists(select * from users where superUser = 1 and id = @operatorUserID) 
		if not exists(select 1 from userCustomer where customerID = @customerID and userid = @id)
		begin
			insert into userCustomer (userID, customerID) select @id,@customerID   
		end
		else
		begin
			select @id = -1
		end
	end
	*/
	if exists(select 1 from users where deleteDate is null and username = @username and id != @id)
		if @returnExisting = 1
			select 'id' = id, 'newRecord' = @newRecord from users where deleteDate is null and username = @username and id != @id 
		else
			THROW 50000,'UVE:Username already exists',1
end
if @phoneMobile != '' and exists(select 1 from users where deleteDate is null and phoneMobile = @phoneMobile and id != @id)
	THROW 50000,'UVE:Phone number already exists',1
if @id <= 0 and exists(select 1 from users where deleteDate is null and emailAddress = @emailAddress)
	THROW 50000,'UVE:Email address already exists',1

if @password != '' and @id > 0
begin
	insert into userPasswords(userID,[password],createDate)
	select id, [password], getdate()
	from users
	where id = @id

	update users set
		[password] = @password,
		passResetRequired = @passResetRequired,
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, 'password reset',@dangerScore,@dangerScoreReason 
end
else if @username = ''
begin
	if @removeFlag = 1
	begin
		if exists(select 1 from customer where isnull(activeStatus,0) > 0 and masterUserID = @id)
		begin
			delete from userCustomer 
			where userid = @id and customerID not in (select id from customer where masterUserID = @id)
			and customerID in (select id from customer where masterUserID = (select masteruserid from customer where id = @customerID))

			delete from userCustomerNotification 
			where userid = @id and customerID not in (select id from customer where masterUserID = @id)
			and customerID in (select id from customer where masterUserID = (select masteruserid from customer where id = @customerID))
		end
		else
		begin
			delete from userCustomer 
			where userid = @id and customerID not in (select id from customer where masterUserID = @id)
			and customerID =@customerID

			delete from userCustomerNotification 
			where userid = @id and customerID not in (select id from customer where masterUserID = @id)
			and customerID =@customerID
		end

		update users set 
			deleteDate = getdate(),
			updateBy = @operatorUserID,
			updateDate = getdate() 
		where id = @id
	end
	else
		delete from userCustomer 
		where userid = @id and customerID = @customerID  

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 6, @operatorUserID, null,@id, '',@dangerScore,@dangerScoreReason
end
else if @twoFactorKeyID is not null and @id > 0
begin
	update users set
		twoFactorKeyID = isnull(@twoFactorKeyID,twoFactorKeyID),
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id
	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, '2fa reset',@dangerScore,@dangerScoreReason
end
else if @pin is not null and @id > 0
begin
	update users set
		pin = isnull(@pin,pin),
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, 'pin reset',@dangerScore,@dangerScoreReason
end
else if @secretQuestionsID is not null and @id > 0
begin
	update users set
		secretQuestionsID = isnull(@secretQuestionsID,secretQuestionsID),
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, 'questions reset',@dangerScore,@dangerScoreReason
end

else if @username is null and @emailAddressVerified is not null and @id > 0
begin
	update users set
		emailAddressVerified = @emailAddressVerified,
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, 'email validated',@dangerScore,@dangerScoreReason
end
else if @username is null and @phoneMobileVerified is not null and @id > 0
begin
	update users set
		phoneMobileVerified = @phoneMobileVerified,
		phoneMobileCarrier = isnull(@phoneMobileCarrier,phoneMobileCarrier),
		phoneMobileCountryCode = isnull(@phoneMobileCountryCode,phoneMobileCountryCode),
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, 'phone validated',@dangerScore,@dangerScoreReason
end
else if @username is null and @blockReason is not null and @id > 0
begin
	update users set 
		blockLevel = @blockLevel,
		blockDate = case when isnull(@blockLevel,0) = 0 then null else @blockLevel end, 
		blockReason = @blockReason, 
		lastContactVerificationDate = @lastContactVerificationDate 
	where id = @id

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, 'blocked: ' + @blockReason ,@dangerScore,@dangerScoreReason
end
else if @username is null and @kycBlockReason is not null and @id > 0
begin
	update users set 
		kycBlockDate = @kycBlockDate, 
		kycBlockReason = @kycBlockReason,
		kycBlockLevel = @kycBlockLevel
	where id = @id

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
	select getdate(), 5, @operatorUserID, null,@id, 'kyc blocked: ' + @kycBlockReason ,@dangerScore,@dangerScoreReason
end
else if @id <= 0
begin

	INSERT INTO [dbo].[users]
           ([username]
           ,[password]
		   ,[twoFactorKeyID] 
           ,[fname]
           ,[lname]
		   ,[emailAddress]
		   ,emailAddressVerified
		   ,[phoneMobile] 
		   ,phoneMobileVerified 
		   ,[phoneMobileCarrier]
		   ,[phoneMobileCountryCode]
		   ,secretQuestionsID
           ,[createDate]
		   ,[updateBy]
		   ,[updateDate]
			)
	select @username,
		@password,
		@twoFactorKeyID,
		@fname,
		@lname,
		@emailAddress,
		@emailAddressVerified,
		@phoneMobile,  
		@phoneMobileVerified, 
		@phoneMobileCarrier,
		@phoneMobileCountryCode,
		@secretQuestionsID,
		getdate(),
		@operatorUserID,
		getdate() 

	select @id = SCOPE_IDENTITY()

	insert into kycField (userID, createDate)
	select @id, getdate()
	 
	if @customerID > 0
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
			   ,[allowNftAssets]
			   ,[allowNftAssetsEdit] 
			   ,[allowReportPL]
	           ,[allowReportTransactions]
			   ,allowMasterUsers 
			   ,allowMasterKYC 
			   ,allowMasterTransactions
			   ,allowAccounts
			   ,allowTransferRules
				)
		select @id,
			@customerID, 
			@allowTransfer,
			@allowProfiles,
			@allowRecipient,
			@allowInvoices,
			@allowUsers,
			@allowDepositSchedule,
			@allowInternalInvoices,
			@allowNftAssets,
			@allowNftAssetsedit,
			@allowReportPL,
			@allowReportTransactions,
			@allowMasterUsers,
			@allowMasterKYC,
			@allowMasterTransactions,
			@allowAccounts,
			@allowTransferRules

		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
		select getdate(), 4, @operatorUserID, @customerID,@id, '',@dangerScore,@dangerScoreReason
	end
	else
	begin
		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
		select getdate(), 4, @operatorUserID, null,@id, '',@dangerScore,@dangerScoreReason
	end

	set @newRecord = 1
end		       
else
begin
	update users set
		--username = @username,
		fname = isnull(@fname,fname),
		lname = isnull(@lname,lname),
		emailAddress = isnull(@emailAddress,emailAddress),
		emailAddressVerified = isnull(@emailAddressVerified,emailAddressVerified),
		phoneMobile = isnull(@phoneMobile,phoneMobile),
		phoneMobileVerified = isnull(@phoneMobileVerified,phoneMobileVerified),
		phoneMobileCarrier = isnull(@phoneMobileCarrier,phoneMobileCarrier),
		phoneMobileCountryCode = isnull(@phoneMobileCountryCode,phoneMobileCountryCode),
		twoFactorKeyID = isnull(@twoFactorKeyID,twoFactorKeyID),
		emailSecurityCode = isnull(@emailSecurityCode,emailSecurityCode),
		secretQuestionsID = isnull(@secretQuestionsID,secretQuestionsID),
		updateBy = @operatorUserID,
		updateDate = getdate()
	where id = @id

	if @allowTransfer is not null
	begin
		update userCustomer set
			allowTransfer = @allowTransfer,
			allowProfiles = @allowProfiles,
			allowRecipient = @allowRecipient,
			allowInvoices = @allowInvoices,
			allowUsers = @allowUsers,
			allowDepositSchedule = @allowDepositSchedule,
			allowInternalInvoices = @allowInternalInvoices,
			allowNftAssets = @allowNftAssets,
			allowNftAssetsEdit = @allowNftAssetsEdit,
			allowReportPL = @allowReportPL,
			allowReportTransactions = @allowReportTransactions,
			allowMasterUsers = @allowMasterUsers,
			allowMasterKYC = @allowMasterKYC,
			allowMasterTransactions = @allowMasterTransactions,
			allowAccounts = @allowAccounts,
			allowTransferRules = @allowTransferRules,
			updateBy = @operatorUserID,
			updateDate = getdate()
		where userid = @id and customerID = @customerID 

		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
		select getdate(), 5, @operatorUserID, @customerID,@id, '',@dangerScore,@dangerScoreReason
	end
	else
	begin
		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details,dangerScore,dangerScoreReason)
		select getdate(), 5, @operatorUserID, null,@id, '',@dangerScore,@dangerScoreReason
	end
end

select 'id' = @id, 'newRecord' = @newRecord
GO

CREATE OR ALTER PROCEDURE [dbo].[spSaveCoinRates]
	@date AS DATETIME,
	@json AS NVARCHAR(MAX)
AS
BEGIN
	SET NOCOUNT ON;

	
	 INSERT INTO globalStaffingLookup.dbo.coinRateHistory
	 (
	     baseAsset,
	     quoteAsset,
	     dt,
	     rate
	 )
    SELECT j.BaseAsset
        ,j.QuoteAsset
        ,@date
        ,j.Rate
    FROM
        OPENJSON(@json)
        WITH
            (BaseAsset NVARCHAR(10)
            ,QuoteAsset NVARCHAR(10)
            ,Rate DECIMAL(38, 18)) j;
	
	
	MERGE dbo.coinRate AS cr
    USING ( SELECT j.BaseAsset
        ,j.QuoteAsset
        ,@date Dt
        ,j.Rate
    FROM
        OPENJSON(@json)
        WITH
            (BaseAsset NVARCHAR(10)
            ,QuoteAsset NVARCHAR(10)
            ,Rate DECIMAL(38, 18)) j ) as src 
    ON (cr.quoteAsset = src.QuoteAsset AND cr.baseAsset = src.BaseAsset)  
    WHEN MATCHED AND src.Dt > cr.dt THEN
        UPDATE SET dt = @date, cr.rate = src.Rate
    WHEN NOT MATCHED THEN  
        INSERT ( baseAsset, quoteAsset, dt ,rate)  
        VALUES ( src.BaseAsset, src.QuoteAsset, @date, src.Rate ) ;
	
END

GO

ALTER proc [dbo].[spGetRandomIntermediateProfile]
	@customerID int
as
	declare @segmentID int 
	select @segmentID = intermediateSegmentID from customer where id = @customerID 

	select top 1 p.*, t.url AS themeUrl from intermediateProfile p
	INNER JOIN  dbo.customer c ON c.id = @customerID
	INNER JOIN dbo.theme t ON t.id = c.themeID
	where p.id not in(
		select intermediateProfileID
		from intermediateTransaction
		where customerID = @customerID and dt>DATEADD(m,-1,getdate()))
	and (
		(@segmentID is null and p.intermediateSegmentID is null) or p.intermediateSegmentID = @segmentID
		) 
	order by newid()
GO

ALTER proc [dbo].[spInsertIncomingTransaction]
	@id int,
	@customerID int,
	@fromWallet nvarchar(100)=null,
	@toWallet nvarchar(100)=null,
	@coinCode nvarchar(20),
	@network nvarchar(10),
	@amount decimal(38,18),
	@amountFiat money,
	@txID nvarchar(128)=null,
	@confirmStatus int=null,
	@confirmDate datetime=null,
	@createBy int=null,
	@notes nvarchar(max)=null,
	@agreementID int=null,
	@createDate datetime=null,
	@fromWalletBB nvarchar(50)=null,
	@toWalletBB nvarchar(50)=null,
	@txIDBB nvarchar(128)=null,
	@confirmStatusBB int=null,
	@invoiceID int=null,
	@logIndex int=null,
	@blockHash nvarchar(128)=null,
	@notVisible bit=null
AS
	if @id<=0 and @fromWallet = @toWallet 
	begin
		--ignore transactions to itself
		select 0 id, @id oldID
	end
	else if @id<=0 
		and not exists(select top 1 1 from transactions with (FORCESEEK) 
						where customerID = @customerID and 
							((txID =@txid 
								and toWallet=@toWallet 
								and (type != 1 or isnull(logIndex,0)=isnull(@logIndex,0))
							  ) 
							 or 
							 (txIDBB = @txIDBB 
							 and toWalletBB = @toWalletBB )
							  )
							)
		and not exists(select top 1 1 from reserveTransactions where customerID = @customerID and txID = @txID and toWallet = @toWallet )
		and not exists(select top 1 1 from transactionDetails d inner join transactions t on t.id=d.transactionID where t.investID>0 and t.customerID = @customerID and d.txID = @txID)
	begin
		if @createDate is null
			set @createDate = getdate()

		declare @newid int
		declare @profileID int, @incomingName nvarchar(100)
		declare @type int, @toGroupID int

		if isnull(@toWallet,'')='' and @toWalletBB != ''
		begin
			select @toWallet = bankID
			from customerApp 
			where customerID = @customerID 
			and bbWallet = @toWalletBB
			and bankName = @coinCode 
			and deleteDate is null 
			and archiveDate is null
			and network != ''
			if isnull(@toWallet,'')=''
			begin
				select @toWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @toWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end
		if isnull(@fromWallet,'')='' and @fromWalletBB != ''
		begin
			select top 1 @fromWallet = bankID
			from customerApp 
			where (bbWallet = @fromWalletBB or bankID = @fromWalletBB) --credit wallet has bbWallet in bankID
			and bankName = @coinCode 
			and deleteDate is null 
			and (secretKeyID is not null or bbSecretKeyID is not null)
			and archiveDate is null
			and network != ''
			if isnull(@fromWallet,'')=''
			begin
				select @fromWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @fromWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end

		if isnull(@invoiceID,0) = 0 --in case of vendor autoPay, reuse customer receipt as vendor invoice
		begin
			select @invoiceID = externalPrivateInvoiceID 
			from transactions with (FORCESEEK)
			where customerid != @customerID 
			and type = 6
			and txIDBB = @txIDBB 
			if isnull(@invoiceID,0) = 0
				select @invoiceID = externalPrivateInvoiceID 
				from transactions t with (FORCESEEK)
				inner join bbCoinBook b on t.id=b.parentTransactionID 
				where t.customerid != @customerID 
				and t.type = 6
				and b.opTxId = @txIDBB 
		end

		select @profileID=id, @incomingName = name from destinationProfile where customerID= @customerID and profileType = 1 and deleteDate is null and (incomingWallet = isnull(@fromWallet,@fromWalletBB) or (@fromWalletBB != '' and incomingWallet = @fromWalletBB))
		if @profileID is null
		begin
			declare @cAppID int, @nftID int
			select @cAppID = id 
			from customerApp 
			where customerID != @customerID 
			and (
				(bankID = @fromWallet and secretKeyID is not null)
				or 
				(@fromWalletBB != '' and bbWallet = @fromWalletBB and bbSecretKeyID is not null)
				)
			
			if @cAppID is not null
			begin
				declare @addressID int, @cName nvarchar(200)
				select @addressID = addressID from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null

				--check if its nft distribution and not just regular income
				select @nftID = n.id, @cName = left('Distribution (' + cast(n.id as varchar(20)) + ') ' + n.name ,200)
				from customerNft n inner join nftIncome i on n.id = i.tokenId 
					inner join nftIncomeDistribution d on i.id = d.nftIncomeId 
					inner join transactions t on t.id = d.transactionId 
				where t.txIDBB = @txIDBB and t.type != 1 and t.notes like 'NFT income distribution. Id: %'

				if isnull(@nftID ,0) = 0
					select @cName = name from customer where id = (select customerid from customerApp where id = @cAppID)

				insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
				select @customerID,@addressID,1,'income ' + @cName,isnull(@fromWallet,@fromWalletBB),bankName,getdate(),isnull(@fromWallet,@fromWalletBB)
				from customerApp
				where id = @cAppID 

				select @profileID=SCOPE_IDENTITY(), @incomingName = @fromWallet
			end
			else
				select @profileID=id, @incomingName = @fromWallet from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null
		end

		if @agreementID is null 
			select @agreementID = id from agreement where entryWalletTxID = @txID 

		select @type = 1, @toGroupID = groupID
		from customerApp app 
		where app.customerID = @customerID 
			and exchangeID is null 
			and bankID = @toWallet
			and (bankName = @coinCode or isnull(bankName,'')='')
			and deleteDate is null
			and network != ''

		declare @msg nvarchar(max) = 'Incoming Wallet cannot be resolved toWallet: ' + isnull(@toWallet,'') + ' txID: ' + isnull(@txid,'')
		if isnull(@type,0) != 1
			THROW 50000,@msg,1


		insert transactions (
			customerID,
			destinationProfileID,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			network,
			fromAmount,
			fromAmountFiat,
			toAmount,
			toAmountFiat,
			txID,
			confirmStatus,
			confirmDate,
			type,
			createDate,
			createBy,
			notes,
			agreementID,
			toGroupID,
			fromWalletBB,
			toWalletBB,
			txIDBB,
			confirmStatusBB,
			externalPrivateInvoiceID,
			logIndex,
			blockHash,
			notVisible
			)
		select @customerID,
			@profileID,
			@fromWallet,
			@toWallet,
			@coinCode,
			@coinCode,
			@network, 
			@amount,
			@amountFiat,
			@amount,
			@amountFiat,
			@txID,
			@confirmStatus,
			@confirmDate,
			@type,
			@createDate,
			@createBy,
			@notes,
			@agreementID,
			@toGroupID,
			@fromWalletBB,
			@toWalletBB,
			@txIDBB,
			@confirmStatusBB,
			@invoiceID,
		   	@logIndex,
			@blockHash,
			@notVisible

		select @newid = SCOPE_IDENTITY()

		declare @depositWalletID int = null
		--declare @withdrawWalletID int = null
		select @depositWalletID = (select top 1 id from customerAccount where appGroupID = (select top 1 groupID from vCustomerApp where customerID = @customerID and bankID = @toWallet and network != '') and deleteDate is null)
		--select @withdrawWalletID = (select id from customerAccount where appid = (select top 1 id from customerApp where customerID = @customerID and bankID = @fromWallet))
		/*if @depositWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @depositWalletID,@newid, dbo.fAvailableBalanace(@customerID,@toWallet, 0, '') --+ isnull(@amountFiat,0)   
		*/
		/*if @withdrawWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @withdrawWalletID,@newid, dbo.fAvailableBalanace(@customerID,@fromWallet, 0) - isnull(@amountFiat,0) 
		*/

		if exists(select 1 from customerTransferRule where appGroupID = @toGroupID and deleteDate is null and typeID != 4 )
			update customerTransferRule set lastCheckDate=DATEADD(day,-1,getdate()) where appGroupID = @toGroupID and deleteDate is null and typeID != 4

		select @newid id, @id oldID

		select @incomingName 'incomename', t.url
		from  customer c inner join theme t on c.themeID = t.id 
		where c.id = @customerID 

	end
	else
	begin
		select @newid = id  from transactions with (FORCESEEK) where customerID = @customerID and  ((txID =@txid and toWallet=@toWallet) or (txIDBB = @txIDBB and toWalletBB = @toWalletBB ))

		if @newid is not null
			update transactions
			set confirmDate = @confirmDate,
				createBy = isnull(createBy,@createBy),
				notes = isnull(@notes,notes),
				agreementID = isnull(@agreementID,agreementID),
				createDate = isnull(@createDate,createDate),
				fromWalletBB = isnull(@fromWalletBB,fromWalletBB),
				toWalletBB = isnull(@toWalletBB,toWalletBB),
				txIDBB = isnull(@txIDBB,txIDBB),				
				externalPrivateInvoiceID = isnull(@invoiceID,externalPrivateInvoiceID)				
			where id = @newid
		else
		begin
			select @newid=transactionID from transactionDetails d inner join transactions t on d.transactionID=t.id where t.customerID=@customerID and d.txID = @txID

			if @newid is null
				select @newid = parentTransactionID from reserveTransactions where customerid = @customerID and txID = @txID 
		end
		
		select @newid 'id', @newid 'oldID'
	end
GO

ALTER proc [dbo].[spSaveUserUnblock]
@id int,
@mobileNumber nvarchar(50) = null,
@updateBy int
AS
	declare @rows int
	
	if @mobileNumber is not null
	begin
		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details)
		select getdate(), 5, @updateBy, null,id, 'unblocked'
		from users
		where phoneMobile = @mobileNumber and phoneMobileVerified = 1 and blockLevel > 0 and deleteDate is null

		update users set 
			blockDate = null,
			blockLevel = null,
			blockReason = null,
			lastContactVerificationDate = getdate()
		where phoneMobile = @mobileNumber and phoneMobileVerified = 1 and blockLevel > 0 and deleteDate is null
		
		select @rows = @@ROWCOUNT 
		select @rows 'updated'

	end
	else
	begin
		update users set 
			blockDate = null,
			blockLevel = null,
			blockReason = null,
			lastContactVerificationDate = getdate(),
			updateBy = @updateBy,
			updateDate = getdate()
		where id = @id

		select @rows = @@ROWCOUNT 

		if @rows > 0
			insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details)
			select getdate(), 5, @updateBy, null,@id, 'unblocked'

		select distinct [ipAddress] 
		from userLoginLog 
		where userid = @id
		and dateadd(hour,4,loginDate) > getdate()

		select @rows 'updated'
	end
GO

ALTER proc [dbo].[spSaveUserInvite]
@id int,
@createBy int = null,
@expireDate datetime = null,
@fname nvarchar(50) = null,
@lname nvarchar(50) = null,
@emailAddress nvarchar(50) = null,
@customerID int = null,
@allowTransfer bit = null,
@allowProfiles bit = null,
@allowRecipient bit = null,
@allowInvoices bit = null,
@allowInternalInvoices bit = null,
@allowUsers bit = null,
@allowDepositSchedule bit = null,
@allowNftAssets bit = NULL,
@allowNftAssetsEdit bit = NULL,
@allowReportPL bit = NULL,
@allowReportTransactions bit = NULL,
@allowAccounts bit = null,
@allowTransferRules bit = null,
@allowMasterUsers bit = null, --not used yet
@allowMasterKYC bit = null, --not used yet
@allowMasterTransactions bit = null --not used yet
as

if @emailAddress is null
begin
	delete from [userInvite] where id = @id
end
else
begin
	INSERT INTO [dbo].[userInvite]
           ([createDate]
           ,[createBy]
           ,[expireDate]
           ,[fname]
           ,[lname]
           ,[emailAddress]
           ,[customerID]
           ,[allowTransfer]
           ,[allowProfiles]
           ,[allowRecipient]
           ,[allowInvoices]
           ,[allowInternalInvoices]
           ,[allowUsers]
           ,[allowDepositSchedule]
		   ,[allowNftAssets]
		   ,[allowNftAssetsEdit] 
	       ,[allowReportPL]
	       ,[allowReportTransactions]	
		   ,[allowAccounts]
		   ,[allowTransferRules]
		   )
	select 
		getdate(),
		@createBy,
		isnull(@expireDate,dateadd(MINUTE,30,getdate())),
		@fname,
		@lname,
		@emailAddress,
		@customerID,
		@allowTransfer,
		@allowProfiles,
		@allowRecipient,
		@allowInvoices,
		@allowInternalInvoices,
		@allowUsers,
		@allowDepositSchedule,
		@allowNftAssets,
		@allowNftAssetsEdit,
		@allowReportPL,
		@allowReportTransactions,
		@allowAccounts,
		@allowTransferRules

	select @id = SCOPE_IDENTITY()
end

select 'id' = @id
GO

ALTER proc [dbo].[spSaveCustomerReserveWallet]
	@id int,
	@reserveID int = null,
	@address nvarchar(100) = null,
	@privateKeyID nvarchar(500) = null,
	@signerKeyID nvarchar(500) = null,
	@coinCode nvarchar(10) = null,
	@balance decimal(38,18) = null,
	@balanceLastcheck datetime = NULL,
	@balanceBlock BIGINT = NULL,
	@network nvarchar(20) = null,
	@preferred tinyint = null,
	@walletData nvarchar(512) = null,
	@providerId int = null,
	@defi tinyint = null

as
	if @id<=0
	begin
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode, network, preferred, walletData, providerId, defi)
		select @reserveID, @address, @privateKeyID, @signerKeyID, @coinCode, @network, @preferred, @walletData, @providerId, @defi
		select @id = SCOPE_IDENTITY()
	end
	else
	begin
		update customerReserveWallet
		set reserveID = isnull(@reserveID,reserveID),
			address = isnull(@address, address),
			privateKeyID = isnull(@privateKeyID, privateKeyID),
			signerKeyID = isnull(@signerKeyID,signerKeyID),
			coinCode = isnull(@coinCode,coinCode),
			network =  isnull(@network,network),
			balance = isnull(@balance,balance),
			balanceLastCheck = isnull(@balanceLastCheck,balanceLastCheck),
			preferred = isnull(@preferred,preferred),
			walletData = isnull(@walletData, walletData),
			providerId = isnull(@providerId, providerId),
			balanceBlock = ISNULL(@balanceBlock, balanceBlock),
			defi = isnull(@defi,defi)
		where id=@id

	END
    
	EXEC dbo.spGetReservePool @walletID = @id
GO

ALTER proc [dbo].[spSaveCustomerApprovalRule]
	@id int,
	@customerID int,
	@createBy int,
	@ruleTypeID int,
	@triggerBy int = NULL,
	@approveBy1a int = NULL,
	@approveBy1b int = NULL,
	@approveBy1c int = NULL,
	@approveBy2a int = NULL,
	@approveBy2b int = NULL,
	@approveBy2c int = NULL,
	@approveBy3 int = NULL,
	@approveBy4 int = NULL,
	@approveBy5 int = NULL,
	@fromAccountID int = NULL,
	@toType int = NULL,
	@toID int = NULL,
	@amountFiat money = NULL,
	@dayInterval int = NULL
as

select @approveBy1a = case @approveBy1a when 0 then null else @approveBy1a end,
	@approveBy1b = case @approveBy1b when 0 then null else @approveBy1b end,
	@approveBy1c = case @approveBy1c when 0 then null else @approveBy1c end,
	@approveBy2a = case @approveBy2a when 0 then null else @approveBy2a end,
	@approveBy2b = case @approveBy2b when 0 then null else @approveBy2b end,
	@approveBy2c = case @approveBy2c when 0 then null else @approveBy2c end,
	@approveBy3 = case @approveBy3 when 0 then null else @approveBy3 end,
	@approveBy4 = case @approveBy4 when 0 then null else @approveBy4 end,
	@approveBy5 = case @approveBy5 when 0 then null else @approveBy5 end,
	@fromAccountID = case @fromAccountID when 0 then null else @fromAccountID end,
	@toType = case @toType when 0 then null else @toType end,
	@toID = case @toID when 0 then null else @toID end,
	@dayInterval = case @dayInterval when 0 then null else @dayInterval end

if isnull(@approveBy1a,0) = 0
begin
	update customerApprovalRule set deleteDate = getdate() where id = @id
end
else if @id <= 0
begin
	insert into customerApprovalRule 
		(customerID,createBy,createDate,ruletypeid,triggerBy,approveBy1a,approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5,fromAccountID,toType,toID,amountFiat,dayInterval)  
	select @customerID,@createBy,getdate(),@ruletypeid,@triggerBy,@approveBy1a,@approveBy1b,@approveBy1c,@approveBy2a,@approveBy2b,@approveBy2c,@approveBy3,@approveBy4,@approveBy5,@fromAccountID,@toType,@toID,@amountFiat,@dayInterval 

	select @id = SCOPE_IDENTITY()
end
else
	update customerApprovalRule set
		amountFiat = isnull(@amountFiat,amountFiat),
		dayInterval = isnull(@dayInterval,dayInterval),
		approveBy1a = isnull(@approveBy1a,approveBy1a),
		approveBy1b = isnull(@approveBy1b,approveBy1b),
		approveBy1c = isnull(@approveBy1c,approveBy1c),
		approveBy2a = isnull(@approveBy2a,approveBy2a),
		approveBy2b = isnull(@approveBy2b,approveBy2b),
		approveBy2c = isnull(@approveBy2c,approveBy2c),
		approveBy3 = isnull(@approveBy3,approveBy3),
		approveBy4 = isnull(@approveBy4,approveBy4),
		approveBy5 = isnull(@approveBy5,approveBy5)
	where id = @id

select 'id' = @id 
GO

ALTER proc [dbo].[spSaveNFTMiningStat]
	@nftID int,
	@total int = null,
	@active int = null,
	@stats nvarchar(max) = null,
	@inactiveWorkers nvarchar(max) = null,
	@workers nvarchar(max) = null
AS

declare @nftIDPrm int

SET @nftIDPrm = @nftID

	declare @msg varchar(100), @timestamp datetime

	declare @newInactiveWorker bit = 0, @id int = null
	--declare @alertWorkers table (assetID int, activeStatus int)
	DROP TABLE IF EXISTS #alertWorkers
	CREATE TABLE #alertWorkers (assetID int, activeStatus int)

	set nocount on
	set @timeStamp=getdate()

	if @total is not null
	begin
		--if @inactiveWorkers is not null and not exists(
		--												select 1
		--												from (
		--													select *
		--													from string_split((select top 1 inactiveWorkers from nftMiningStats where nftID=@nftIDPrm order by createDate desc),',')  as rawData
		--													) as data
		--												where data.value in (select * from string_split(@inactiveWorkers,',')    )
		--											  )
		--		select @newInactiveWorker=1

		if @newInactiveWorker = 1 or not exists(select 1 from nftMining.dbo.nftMiningStats where nftID = @nftIDPrm and stamp = DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0))
		begin
			insert into nftMining.dbo.nftMiningStats (nftid,createDate,totalMiners,activeMiners,stamp,inactiveWorkers )
			select 
				@nftIDPrm,
				getdate(),
				@total,
				@active,
				DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0),
				@inactiveWorkers 

			select @id = SCOPE_IDENTITY()
		end
		else
		begin
			select top 1 @id=id from nftMining.dbo.nftMiningStats where nftID = @nftIDPrm order by createDate desc OPTION (RECOMPILE)
		end

		set @msg = 'b - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

		declare @dt datetime = getdate()
/*
		insert into nftMining.dbo.nftMininStatsWorkers (nftID,statID,createDate,stamp,assetID,minHashrate,hourHashrate)
		select @nftIDPrm,@id,@dt,
			DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0),
			a.id,
			j.minHashrate,
			j.hourHashrate
		FROM OPENJSON(@workers)
			WITH
				(minHashrate bigint
				,hourHashrate bigint
				,name nvarchar(50)) j right join customerNftAsset a on j.name = a.internalName
		where a.nftID = @nftIDPrm and a.deleteDate is null
*/

	DROP TABLE IF EXISTS #json 

		select j.name,
			j.minHashrate,
			j.hourHashrate,
			j.rejectRate,
			j.lastShare,
			j.reconnects
		into #json
		FROM OPENJSON(@workers)
			WITH
				(minHashrate bigint
				,hourHashrate bigint
				,name nvarchar(50)
				,rejectRate decimal(5,3)
				,lastShare datetime
				,reconnects int) j 

		insert into nftMining.dbo.nftMininStatsWorkers (nftID,statID,createDate,stamp,assetID,minHashrate,hourHashrate,rejectRate,lastShare,reconnects)
		select @nftIDPrm nftID, @id statID, @dt createDate,
					DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0) stamp,
					a.id assetID,
					j.minHashrate,
					j.hourHashrate,
					j.rejectRate,
					j.lastShare,
					j.reconnects
		from #json j right join customerNftAsset a on j.name = a.internalName
				where a.nftID = @nftIDPrm and a.deleteDate is null

		set @msg = 'c - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

DROP TABLE IF EXISTS #ShortHr
DROP TABLE IF EXISTS #MedMaxMin
DROP TABLE IF EXISTS #LongAvgHr
DROP TABLE IF EXISTS #VeryLongAvgHr
DROP TABLE IF EXISTS #HistMaxHr
DROP TABLE IF EXISTS #Res	

select assetID, wShortMaxHr = max(isnull(hourHashrate,0)), wShortMinHr = min(isnull(hourHashrate,0)), wShortMaxMin = max(isnull(minHashrate,0))
into #ShortHr
from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
where createDate =  @dt --and assetID = 6659
group by assetID


select wMedMaxMin = max(isnull(minHashrate,0)), nft.assetID
into #MedMaxMin
from nftMining.dbo.nftMininStatsWorkers   nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
where nft.createDate > dateadd(hour,-2,@dt)  
group by nft.assetID
order by nft.assetID

select wLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000, nft.assetID
into #LongAvgHr
from nftMining.dbo.nftMininStatsWorkers  nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
where  nft.createDate > dateadd(hour,-3,@dt) 
group by nft.assetID
order by nft.assetID

select wVeryLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000, nft.assetID
into #VeryLongAvgHr
from nftMining.dbo.nftMininStatsWorkers  nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
where  nft.createDate > dateadd(day,-3,@dt)
group by nft.assetID
order by nft.assetID

select wHistMaxHr = max(isnull(hourHashrate,0)), nft.assetID
into #HistMaxHr
from nftMining.dbo.nftMininStatsWorkers   nft  with (forceseek)
join
(SELECT id, createDate, assetID from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
where nftID = @nftIDPrm and createDate = @dt) src on nft.id = src.id
group by hourHashrate,nft.assetID
order by nft.assetID


SELECT nft.Id, SH.assetID,
	wShortMaxHr,
	wShortMinHr,
	wShortMaxMin,
	wMedMaxMin,
	wLongAvgHr,
	wVeryLongAvgHr,
	wHistMaxHr,
[status] = case 
		when wHistMaxHr = 0 then 0 --unknown
		when wShortMaxHr > 0 and wShortMaxHr < wVeryLongAvgHr * .8 then 2 --partial 
		when wShortMaxMin = 0 and wMedMaxMin > 0 then 3 --interruption
		when wShortMaxMin = 0 then 4 --inactive
		else 1 --active
		end
into #Res
FROM #ShortHr SH
JOIN #MedMaxMin	MM	ON SH.assetID = MM.assetID
JOIN #LongAvgHr	LH	ON SH.assetID = LH.assetID
JOIN #VeryLongAvgHr	VLH ON SH.assetID = VLH.assetID
JOIN #HistMaxHr	HMH	ON SH.assetID = HMH.assetID
JOIN nftMining.dbo.nftMininStatsWorkers nft ON nft.assetID  = SH.assetID and nft.createDate = @dt;

WITH CTE AS
(
	SELECT *
	, upTime = CASE WHEN [status] = 1 THEN
			(select ISNULL((select top 1 upTime = DATEDIFF(MINUTE,createDate,getdate()) 
					from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (2,3,4) order by createDate desc),
					(select  DATEDIFF(minute,createDate,getdate()) from customerNftAsset where id = #Res.assetID )))
				WHEN [status] IN (3,4) THEN 
			(select ISNULL((select top 1  DATEDIFF(MINUTE,createDate,getdate()) * -1 
					from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (1,2) order by createDate desc),
					(select DATEDIFF(minute,createDate,getdate()) * -1 from customerNftAsset where id = #Res.assetID )))
				ELSE 0 END
	FROM #Res
)

	update w set
		activeStatus = r.[status],
		hour3Hashrate = r.wLongAvgHr,
		upTimeMinutes = r.upTime 
	from nftMining.dbo.nftMininStatsWorkers w  join CTE r ON  w.id = r.id

/****************************************************TO TEST
	SELECT *
	, upTime = CASE WHEN [status] = 1 THEN
			(select ISNULL((select top 1 upTime = DATEDIFF(MINUTE,createDate,getdate()) 
					from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (2,3,4) order by createDate desc),
					(select  DATEDIFF(minute,createDate,getdate()) from customerNftAsset where id = #Res.assetID )))
				WHEN [status] IN (3,4) THEN 
			(select ISNULL((select top 1  DATEDIFF(MINUTE,createDate,getdate()) * -1 
					from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
					where assetID = #Res.assetID and activeStatus in (1,2) order by createDate desc),
					(select DATEDIFF(minute,createDate,getdate()) * -1 from customerNftAsset where id = #Res.assetID )))
				ELSE 0 END
	FROM #Res
	order by id
*****************************************************************************/
if exists (SELECT 1 FROM #Res where [status] in (2,3,4))
begin
	declare @lastOnlineDt datetime 

	select top 1 @lastOnlineDt = createDate from nftMining.dbo.nftMininStatsWorkers nft join #Res ON nft.assetID = #res.assetID 
	where  activeStatus = 1 order by createDate desc

	delete r from customerNftAssetAlert caa join #Res r on caa.assetID = r.assetID
	where caa.createDate > isnull(@lastOnlineDt,'1/1/2000') and caa.[status]  in (2,3,4) and r.[status] in (2,3,4)

	delete r from #alertWorkers aw join #Res r on aw.assetID = r.assetID
	where  r.[status] in (2,3,4)

		insert into #alertWorkers
		select assetID, [status] from #Res where [status] in (2,3,4)
end

DROP TABLE IF EXISTS #ShortHr
DROP TABLE IF EXISTS #MedMaxMin
DROP TABLE IF EXISTS #LongAvgHr
DROP TABLE IF EXISTS #VeryLongAvgHr
DROP TABLE IF EXISTS #HistMaxHr
DROP TABLE IF EXISTS #Res

/*			--select nftIDPrm = @nftIDPrm , createDate = @dt
			--SELECT id, assetID  from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
			--where nftID = @nftIDPrm and createDate = @dt 

		--update status and current hashrate
		declare @wID int, @aID int, @status int

		declare @wShortMaxHr bigint = 0, @wShortMinHr bigint = 0, @wShortMaxMin bigint = 0,
				@wMedMaxMin bigint = 0,
				@wLongAvgHr bigint = 0,
				@wVeryLongAvgHr bigint = 0,
				@wHistMaxHr bigint = 0, 
				@upTime int = null

		declare cur CURSOR FORWARD_ONLY FOR 
			SELECT id, assetID  from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(IX_nftMininStatsWorkers_nftID_createData_INCL_assetID))--with (forceseek) 
			where nftID = @nftIDPrm and createDate = @dt  --OPTION (RECOMPILE)
		open cur
		FETCH NEXT FROM cur into @wID,@aID
		WHILE @@FETCH_STATUS = 0
		BEGIN


			select @wShortMaxHr = max(isnull(hourHashrate,0)), @wShortMinHr = min(isnull(hourHashrate,0)), @wShortMaxMin = max(isnull(minHashrate,0))
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where createDate = @dt and assetID = @aID

			select @wMedMaxMin = max(isnull(minHashrate,0))
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID and createDate > dateadd(hour,-2,getdate())  

			select @wLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID and createDate > dateadd(hour,-3,getdate()) 

			select @wVeryLongAvgHr = avg(isnull(hourHashrate,0) / 100000000) * 100000000
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID and createDate > dateadd(day,-3,getdate())
		
			select @wHistMaxHr = max(isnull(hourHashrate,0))
			from nftMining.dbo.nftMininStatsWorkers  with (forceseek)
			where assetID = @aID

			select @status = case 
						when @wHistMaxHr = 0 then 0 --unknown
						when @wShortMaxHr > 0 and @wShortMaxHr < @wVeryLongAvgHr * .8 then 2 --partial 
						when @wShortMaxMin = 0 and @wMedMaxMin > 0 then 3 --interruption
						when @wShortMaxMin = 0 then 4 --inactive
						else 1 --active
					 end

			if @status = 1
			begin
				select top 1 @upTime = DATEDIFF(MINUTE,createDate,getdate()) 
				from nftMining.dbo.nftMininStatsWorkers  WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) 
				where assetID = @aID and activeStatus in (2,3,4) order by createDate desc
				if @upTime is null
					select @upTime = DATEDIFF(minute,createDate,getdate()) from customerNftAsset where id = @aID 
			end
			else if @status in (3,4)
			begin
				select top 1 @upTime = DATEDIFF(MINUTE,createDate,getdate()) * -1 from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) where assetID = @aID and activeStatus in (1,2) order by createDate desc
				if @upTime is null
					select @upTime = DATEDIFF(minute,createDate,getdate()) * -1 from customerNftAsset where id = @aID 
			end
			else
				select @upTime = 0
				

			update nftMining.dbo.nftMininStatsWorkers set
				activeStatus = @status,
				hour3Hashrate = @wLongAvgHr,
				upTimeMinutes = @upTime 
			from nftMining.dbo.nftMininStatsWorkers w
			where w.id = @wID

			if @status in (2,3,4)
			begin
				declare @lastOnlineDt datetime 
				select top 1 @lastOnlineDt = createDate from nftMining.dbo.nftMininStatsWorkers WITH(INDEX(ix_nftMininStatsWorkers_assetID_activeStatus)) where assetID = @aID and activeStatus = 1 order by createDate desc

				if not exists(select 1 from customerNftAssetAlert where assetID = @aID and createDate > isnull(@lastOnlineDt,'1/1/2000') and status = @status)
					and not exists(select 1 from @alertWorkers where assetID = @aID)
					insert into @alertWorkers
					select @aID, @status 
			end

			select @wShortMaxHr  = 0, @wShortMinHr  = 0, @wShortMaxMin  = 0,
				@wMedMaxMin  = 0,
				@wLongAvgHr  = 0,
				@wVeryLongAvgHr  = 0,
				@wHistMaxHr  = 0, 
				@upTime  = null

			FETCH NEXT FROM cur into @wID, @aID
		end
		close cur
		deallocate cur
*/
	end

	set @msg = 'd - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	if @stats is not null
	begin
		--declare @allstats table (dt datetime ,hashrate DECIMAL(20, 5) ,rejectrate DECIMAL(38, 18))

		DROP TABLE IF EXISTS #allstats 
		CREATE TABLE #allstats (dt datetime ,hashrate DECIMAL(20, 5) ,rejectrate DECIMAL(38, 18), poolTypeId int)

		insert into #allstats
		select *
		FROM OPENJSON(@stats)
			WITH
				(dt datetime
				,hashrate DECIMAL(20, 5)
				,rejectrate DECIMAL(38, 18)
				,poolTypeId int) j

		--update whatever possible
		update nftMining.dbo.nftMiningStats set 
			hashrate = case when s.hashrate is null then j.hashrate when isnull(s.hashrate,0) > isnull(j.hashrate,0) then s.hashrate else j.hashrate end ,
			rejectrate = case when s.rejectrate is null then j.rejectrate when isnull(s.rejectrate,0) > isnull(j.rejectrate,0) then s.rejectrate else j.rejectrate end ,
			poolTypeID = j.poolTypeId
		from nftMining.dbo.nftMiningStats s inner join #allstats as j on s.stamp = j.dt
		where s.nftID = @nftIDPrm
		and (
			(s.hashrate is null and s.rejectrate is null)
			or
			(s.stamp = DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0))
			)

		--find missing gaps
		if @id is not null
		begin
		declare @missing table (dt datetime)
		DECLARE @min DATETIME,
				@max datetime,
				@diff int

		SELECT @min = MIN(stamp), @max = MAX(stamp), @diff = DATEDIFF(HOUR, MIN(stamp), MAX(stamp)) + 1
		FROM    nftMining.dbo.nftMiningStats
		WHERE	DATEADD(WEEK,1,createDate) >  getdate()
		and nftID = @nftIDPrm
		 OPTION (RECOMPILE)

		;with cte as
		(
			select top (@diff) NAME, ROW_NUMBER() OVER(ORDER BY (SELECT 1)) hr from sys.all_columns
		)
		INSERT @missing
		 select DATEADD(HOUR, hr-1, @min) msng
		 from cte LEFT JOIN
				(SELECT stamp FROM nftMining.dbo.nftMiningStats
				WHERE DATEADD(WEEK,1,createDate) >  getdate()
				and nftID = @nftIDPrm and totalMiners > 0
				) mis ON DATEADD(HOUR, hr-1, @min) = stamp
		 where stamp IS NULL
		  OPTION (RECOMPILE)
/*
			;WITH    q(s, e) AS
					(
					SELECT  MIN(stamp), MAX(stamp)
					FROM    nftMiningStats
					WHERE	DATEADD(MONTH,3,getdate()) > createDate 
					and nftID = @nftIDPrm
					UNION ALL
					SELECT  DATEADD(hour, 1, s), e
					FROM    q
					WHERE   s < e
					)
			insert into @missing
			SELECT  s FROM    q
			WHERE   s NOT IN
					(SELECT  stamp FROM    nftMiningStats
					WHERE DATEADD(MONTH,3,getdate()) > createDate 
					and nftID = @nftIDPrm and totalMiners > 0)
			OPTION (MAXRECURSION 0);
*/
		set @msg = 'e - ' + convert(varchar(20),getdate() - @timeStamp,114)
		print @msg
		set @timeStamp=getdate()

			if exists(select 1 from @missing)
			begin
				--try to fill missing gaps by given hashrate
				declare @missingDt datetime 
				declare cur CURSOR FORWARD_ONLY FOR 
					SELECT dt
					FROM @missing
				open cur
				FETCH NEXT FROM cur into @missingDt
				WHILE @@FETCH_STATUS = 0
				BEGIN	
					declare @totalMachines int , @knownRate decimal(15, 5), @units int, @activeMachines int
					select @totalMachines = max(totalMiners) 
						,@knownRate = avg((hashrate + rejectrate) / activeMiners) 
						,@activeMachines = max(activeMiners)
					from nftMining.dbo.nftMiningStats where nftid = @nftIDPrm and createDate > dateadd(day,-3,@missingDt) and createDate < dateadd(day,3,@missingDt) and hashrate > 0 and activeMiners > 0

					select @units = (hashrate + rejectrate) / @knownRate
					from #allstats where dt = @missingDt 
				
					if @units > @totalMachines
						set @units = @totalMachines 
					if @activeMachines - @units < 2
						set @units = @activeMachines

					if @units is not null
					begin
						delete from nftMining.dbo.nftMiningStats where nftID = @nftIDPrm and isnull(activeMiners,0) = 0 and createDate = @missingDt
						insert into nftMining.dbo.nftMiningStats (nftid,createDate,totalMiners,activeMiners,stamp)
						select 
							@nftIDPrm,
							@missingDt,
							@units,
							@units,
							@missingDt 
					end

					FETCH NEXT FROM cur into @missingDt
				END	
				close cur
				deallocate cur			
			end 
		end

	end

	set @msg = 'f - ' + convert(varchar(20),getdate() - @timeStamp,114)
	print @msg
	set @timeStamp=getdate()

	select w.assetID,w.activeStatus,a.serialNumber,a.address,a.internalName,a.ipAddress, a.nftID, l.name 'location'     
	from #alertWorkers as w inner join customerNftAsset a on w.assetID = a.id 
		inner join customerNft n on n.id = a.nftID 
		inner join customerNftLocation l on l.id = n.locationID 
	order by l.name, a.nftID,w.activeStatus  

	insert into customerNftAssetAlert (assetID,createDate,status)
	select assetID,getdate(),activeStatus
	from #alertWorkers 
GO

CREATE OR ALTER PROCEDURE [dbo].[spFindCustomerApp]
	@bankId NVARCHAR(100),
	@bankName NVARCHAR(50),
	@network NVARCHAR(50)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT a.*, c.themeID FROM dbo.customerApp a
	INNER JOIN dbo.customer c ON c.id = a.customerID
	WHERE a.bankID = @bankId AND a.bankName = @bankName AND a.network = @network
END
GO

ALTER proc [dbo].[spGetReportTransactions]
@customerID int
as

SET NOCOUNT ON

SELECT tx.id, tx.toCoinCode AS CoinCode, tx.toWallet AS wallet, tx.toAmount AS amount, tx.toAmountFiat AS amountFiat, tx.createDate
INTO #income
FROM dbo.transactions tx
WHERE tx.customerID=@customerID
--and (notes is null or CHARINDEX('auto ledger',notes) = 0)
AND tx.confirmStatus=2
AND tx.toWallet IN (SELECT DISTINCT a.bankID FROM dbo.vCustomerApp a WHERE a.bankID IS NOT NULL AND a.bankID <> '')
ORDER BY tx.createDate;

CREATE CLUSTERED INDEX ix_i_id ON #income (id)

SELECT *INTO #income2 FROM #income
CREATE CLUSTERED INDEX ix_i2_id ON #income2 (id)

DECLARE @distributed TABLE
( id INT,
	wallet NVARCHAR(64),
	inAmount DECIMAL(30,18),
	inAmountFiat DECIMAL(30,18),
	inTxId INT
)

/* declare variables */
DECLARE @txid INT
	,@coinCode NVARCHAR(10)
	,@fromAmount DECIMAL(30,18)
	,@fromAmountFiat DECIMAL(30,18)
	,@wallet NVARCHAR(64)

DECLARE curTx CURSOR FAST_FORWARD READ_ONLY FOR SELECT tx.id, tx.fromCoinCode, tx.fromWallet, tx.fromAmount, tx.fromAmountFiat FROM transactions tx
where tx.customerid = @customerID
and (tx.notes is null or CHARINDEX('auto ledger',tx.notes) = 0)
AND tx.type<>1
AND tx.confirmStatus=2
AND tx.type<>8
ORDER BY tx.id

OPEN curTx

FETCH NEXT FROM curTx INTO @txid, @coinCode, @wallet, @fromAmount, @fromAmountFiat

WHILE @@FETCH_STATUS = 0
BEGIN
	
	/* declare variables */
	DECLARE @inId INT,
		@amountRest DECIMAL(38, 18),
		@amountFiatRest DECIMAL(38,18),
		@inDate DATETIME,
		@amountToUse DECIMAL(38, 18),
		@amountFiatToUse DECIMAL(38,18),
		@lastIncomeId INT = 0


	
	/*
	DECLARE curRest CURSOR FOR SELECT i.id, i.amount, i.amountFiat, i.createDate FROM #income i
	WHERE i.CoinCode=@coinCode AND i.wallet = @wallet AND i.amount>0
	FOR UPDATE
	
	OPEN curRest
	
	FETCH NEXT FROM curRest INTO @inId, @amountRest, @amountFiatRest, @inDate
	*/

	SELECT TOP 1 @inId=i.id, @amountRest=i.amount, @amountFiatRest=i.amountFiat, @inDate=i.createDate FROM #income i WHERE i.id>=@lastIncomeId AND i.wallet = @wallet AND i.amount > 0 ORDER BY i.id ASC
	
	--WHILE @@FETCH_STATUS = 0
	WHILE @@ROWCOUNT = 1
	BEGIN
		SET @amountToUse = IIF(@amountRest < @fromAmount, @amountRest, @fromAmount )
		SET @amountFiatToUse = IIF(@amountToUse = @amountRest, @amountFiatRest, @amountFiatRest * @amountToUse / @amountRest)

		SET @fromAmount = @fromAmount - @amountToUse
		SET @fromAmountFiat = @fromAmountFiat - @amountFiatToUse

		INSERT INTO @distributed (id, inAmountFiat, inAmount, inTxId,wallet)
		VALUES (@txid -- id - int
		,@amountFiatToUse
		,@amountToUse
		,@inId
		,@wallet)

		UPDATE #income SET amount = amount - @amountToUse, amountFiat = amountFiat - @amountFiatToUse
		WHERE id=@inId
		--WHERE CURRENT OF curRest

		IF @fromAmount = 0 BREAK
	    --FETCH NEXT FROM curRest INTO @inId, @amountRest, @amountFiatRest, @inDate
		SELECT TOP 1 @inId=i.id, @amountRest=i.amount, @amountFiatRest=i.amountFiat, @inDate=i.createDate FROM #income i WHERE i.id>@lastIncomeId AND i.wallet = @wallet AND i.amount > 0
	END
	
	IF @fromAmount > 0
		PRINT CONCAT('Not enough funds Coin: ' ,@coinCode, ' wallet: ', @wallet, ' AmountNeeded: ', @fromAmount,' TxId: ', @txid)

	/*
	CLOSE curRest
	DEALLOCATE curRest    
	*/

    FETCH NEXT FROM curTx INTO @txid, @coinCode, @wallet, @fromAmount, @fromAmountFiat
END

CLOSE curTx
DEALLOCATE curTx

/*
SELECT tx.id, tx.type, tx.fromCoinCode, tx.toCoinCode, tx.fromAmount, tx.fromAmountFiat, d.* FROM dbo.transactions tx 
LEFT JOIN @distributed d ON tx.id=d.id
where tx.customerid = @customerID
and (tx.notes is null or CHARINDEX('auto ledger',tx.notes) = 0)
*/
--and p.profileType = 5


--ungrouped
--select * from @distributed -- d WHERE d.wallet='0xA72A2B9495D4091732d35225522aC0E7D45825F4'


;WITH distributionsCte AS
 (
 SELECT d.id, SUM(d.inAmount) AS inAmount, SUM(d.inAmountFiat) AS inAmountFiat, MIN(t.createDate) AS inCreateDate FROM @distributed d
 INNER JOIN dbo.transactions t ON t.id = d.inTxId
 GROUP BY d.id
 )
  
SELECT t.id,
	t.parentTransactionID 'initiator id',
	'createDate' = convert(datetime,convert(varchar(20),isnull(t.createDate,t.confirmDate),101)),
	'createTime' = convert(varchar(20),isnull(t.createDate,t.confirmDate),108),
	'type' = case when t.type = 1 then 'Income'
					when t.type = 2 then 'Service Fee'
					when t.type = 3 then 'Tax Fee'
					when t.type = 5 then case when p.profileType=5 then 'Withdraw' else 'Vendor' end
					when t.type = 6 then 'Vendor'
					when t.type = 10 then 'Fee Escrow'
					when t.type = 9 then 'Transfer' 
					when t.type = 8 then 'Return' 
					else 'unknown'
			    end,
    'walletFlow' = case when t.type in(1,8) then 'In' else 'Out' end,
	'accountFlow' = case when t.type in(1,8) then 'In' when t.type in (2,3,5,6,10) then 'Out' when t.type = 9 then 'Transfer' end,
	'FromWalletAddress' = isnull(appFrom.bankID,t.fromWallet),
	'FromWalletName' = accFrom.name,
	'ToWalletAddress' = case when p.profileType = 5 then td.toWallet else isnull(appTo.bankID,t.toWallet) end,  
	'ToWalletName'  = accTo.name,
	'receipient' = case when p.name = 'Income' then '' else '' end,
	pa.address1,pa.address2,pa.city,pa.state,pa.zip,pa.country,
	'status' = case when confirmStatus in (1,4,5,6,7,8,9) then 'process' 
				when confirmStatus = 2 then 'complete'
				when confirmStatus = 3 then 'cancel' 				
			end,
	t.fromAmount,
	t.fromCoinCode,
	t.fromAmountFiat,
	'fromAmountFiatcalcDate' = isnull(t.createDate,t.confirmDate),
	'fromAmountFiatcoinPrice' = case when t.fromCoinCode != 'USDC' and t.fromAmount > 0 then t.fromAmountFiat / t.fromAmount else t.fromAmountFiat end ,
	t.toAmount,
	t.toCoinCode,
	t.toAmountFiat,      
	t.txID,
	t.withdrawInvoiceID ,
	'bankNanme' = case when p.bankAccountNum != '' then p.Name + ' ' + p.bankAccountNum 
					else appWithdraw.bankName 
				END,
	'fifoCointAmount' = d.inAmount,
	'fifoAmountFiat' = d.inAmountFiat,
	'fifoCreateDate' = d.inCreateDate,
	'fifoGainLoss' =case when t.type in (2,3,5,6,10) then t.fromAmountFiat - d.inAmountFiat  else 0 end  --only out transactions

from transactions t
	left join [destinationProfile] p on p.id = t.destinationProfileID
	left join customerAddress pA on pa.id = p.addressID 
	left join vCustomerApp appFrom on appFrom.groupID = t.fromGroupID and appFrom.bankName = t.fromCoinCode 
	left join customerAccount accFrom on accFrom.appGroupID = appFrom.groupID 
	left join vCustomerApp appTo on appTo.groupID = t.toGroupID and (appTo.bankName is null or appTo.bankName = t.toCoinCode)
	left join customerAccount accTo on accTo.appGroupID = appTo.groupID 
	left join transactionDetails td on td.transactionID = t.id and status=2 and td.groupID ='fundbinance'
	left join customerApp appWithdraw on p.withdrawAppID = appWithdraw.id
	LEFT JOIN distributionsCte d ON d.id = t.id
where t.customerid = @customerID
and (notes is null or CHARINDEX('auto ledger',notes) = 0)
--and p.profileType = 5
order by t.id 


DROP TABLE #income
DROP TABLE #income2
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

	if exists(select 1 from customerTransferRule where appGroupID = @groupID and deleteDate is null)
		THROW 50000,'UVE:Cannot remove account while transfer rule exists',1

	if exists(select 1 from invest i where appID = @id and status != 3 )
		THROW 50000,'UVE:Cannot remove account while open Staking position exists',1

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
			--name = isnull(@name,name),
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

create or alter proc spSaveTransferEvent
	@id bigint=-1,
	@amount decimal(38,0)=null,
    @blockDate datetime=null,
    @blockNum bigint=null,
	@blockHash nvarchar(300)=null,
    @coinCode nvarchar(20)=null,
    @network nvarchar(10)=null,
    @fromAddress nvarchar(50)=null,
    @gasLimit bigint=null,
    @gasPrice bigint=null,
    @nonce bigint=null,
    @rawTx nvarchar(max)=null,
    @toAddress nvarchar(max)=null,
	@logIndex int=0,
    @txID nvarchar(300),
	@customerID int=null
as
	if @id<=0
	begin
		if not exists(select * from transferEvents where txID=@txID and toAddress=@toAddress and logIndex=@logindex)
		begin
			insert transferEvents(amount,blockDate,blockNum,blockHash, coinCode,network,fromAddress,gasLimit,gasPrice,nonce,rawTx,toAddress,txID,logIndex,customerID)
			select 	@amount,@blockDate,@blockNum,@blockHash,@coinCode,@network,@fromAddress,@gasLimit,@gasPrice,@nonce,@rawTx,@toAddress,@txID,@logIndex,@customerID

			select SCOPE_IDENTITY() id 
		end
		else select id from transferEvents where txID=@txID
	end
	else
	begin
		if @txID is null
		begin
			delete from transferEvents where id=@id
			select @id id
		end
	end
go

create or alter proc spGetTransferEvents
as
	select * from transferEvents
go

create or alter proc spGetBlockchainInfo
as
	select * from blockchainInfo
go

create or alter proc spSaveBlockchainInfo
	@blockchain nvarchar(10),
	@variant int=null,
	@lastblock bigint
as
	if exists(select * from blockchainInfo where blockchain=@blockchain)
		update blockchainInfo set lastblock=isnull(@lastblock,lastblock) where blockchain=@blockchain and ((variant is null and @variant is null) or (@variant is not null and variant=@variant))
	else
		insert blockchainInfo(blockchain,variant,lastBlock) select @blockchain,@variant,isnull(@lastblock,0)
	select * from blockchainInfo where blockchain=@blockchain
GO

create or alter proc spGetAllWallets
as
	select id,customerID,bankID,secretKeyID,providerID,providerData,bbWallet,bankName,network from customerApp
	where deleteDate is null and exchangeID  is null and bankid is not null and apiKey is null and (secretKeyID is not null or bbSecretKeyID is not null) and isnull(investTypeID,0)=0 and isnull(bankname,'')<>''
	union all
	select 'id'=-id,
		'customerID'=id,
		'bankID'= incomingGasWallet,
		'secretKeyID'=incomingGasWalletPKID,
		'providerID' = null,
		'providerData' = null,
		'bbWallet' = null,
		'bankName' = 'USDC',
		'network' = 'ETH'
	from customer
	where DATALENGTH(incomingGasWallet)>0 and DATALENGTH(incomingGasWalletPKID)>0
GO

create or alter proc spGetLastAppID
as
	select max(id) maxID from customerApp
GO

ALTER proc [dbo].[spSaveMerchantTransaction]
@id	int,
@customerID	int,
@typeID	int,
@orderID int,
@refundParentID int = null,
@replenishParentID int = null,
@feeParentID int = null,
@withdrawParentID int = null,
@amount money = null,
@transferID nvarchar(100) = null,
@status varchar(20) = null,
@dueDate datetime = NULL,
@walletOrderId NVARCHAR(100) = NULL
as

if @id < 0
begin
	declare @holdDueDate datetime,@holdTranferID nvarchar(100),@feeDueDate datetime,
		@swipeFee decimal(18,2), @swipeFeeCost decimal(18,2), @swipeFeePartner decimal(18,2),
		@transactionFee money, @transactionFeeCost money, @transactionFeePartner money

	--****
	--VALIDATION
	--****
	if @typeID = 2 --refund
	begin
		if @refundParentID is null
			select @refundParentID = id from merchantTransaction where orderID = @orderID and typeID = 1
		if @refundParentID is null
		begin
			select 'id'=@id,'retCode'=1,'message'='OrderID was not found'
			return
		end

		if @amount + (select sum(amount) from merchantTransaction where orderID = @orderID and typeID = 2) 
			> (select amount from merchantTransaction where id = @refundParentID)
		begin
			select 'id'=@id,'retCode'=1,'message'='Request amount greater than allowed'
			return
		end 
	end

	--****
	--FEES
	--****
	if @typeID = 3 --withdrawal
	begin
		declare @feeWithdrawSW decimal(18,4), @feeWithdrawSWMin decimal(18,4), @feeWithdrawSWMax decimal(18,4)
		select @feeWithdrawSW = case when fiatCode = 'usd' then feeWithdrawSWusdc else feeWithdrawSWoth end,
			@feeWithdrawSWMin = case when fiatCode = 'usd' then feeWithdrawSWusdcMin else feeWithdrawSWothMin end,
			@feeWithdrawSWMax = case when fiatCode = 'usd' then feeWithdrawSWusdcMax else feeWithdrawSWothMax end
		from customer 
		where id = @customerID 

		select @feeDueDate = dateadd(day,1, getdate())

		select @swipeFee = Ceiling(@amount * @feeWithdrawSW) / 100
		if @feeWithdrawSWMin > @swipeFee 
			select @swipeFee = @feeWithdrawSWMin
		if @feeWithdrawSWMax > 0 and @feeWithdrawSWMax < @swipeFee
			select @swipeFee = @feeWithdrawSWMax

	end
	else if @typeID in (1,2,4) --settlement(1) / refund(2) / replenishment (4)
	begin
		declare @settingDaysHold int
		select @settingDaysHold = isnull(daysHold,0)
			,@transactionFee = isnull(transactionFee,0)
			,@transactionFeeCost = isnull(transactionFeeCost,0)
			,@transactionFeePartner = isnull(transactionFeePartner,0)
		from merchantSettings 
		where customerid = @customerID 

		if @settingDaysHold > 0 and @typeID = 1
		begin
			select @holdDueDate = DATEADD(Day,@settingDaysHold,getdate()),
				@holdTranferID = @transferID 

			select @transferID = null
		end

		select @feeDueDate = dateadd(day,1, EOMONTH(dateadd(day,@settingDaysHold,getdate())))

		select @swipeFee = isnull(case 
								when bin.countryCode = 'US' then 
									case 
										when bin.type = 'DEBIT' then s.debitLocalSwipeFee 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditLocalSwipeFee end
								else
									case 
										when bin.type = 'DEBIT' then s.debitInterSwiteFee 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditInterSwipeFee end
							end,0),
			  @swipeFeeCost = isnull(case 
								when bin.countryCode = 'US' then 
									case 
										when bin.type = 'DEBIT' then s.debitLocalSwipeFeeCost
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditLocalSwipeFeeCost end
								else
									case 
										when bin.type = 'DEBIT' then s.debitInterSwiteFee 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditInterSwipeFeeCost end
							end,0),
		      @swipeFeePartner = isnull(case 
								when bin.countryCode = 'US' then 
									case 
										when bin.type = 'DEBIT' then s.debitLocalSwipeFeePartner 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditLocalSwipeFeePartner end
								else
									case 
										when bin.type = 'DEBIT' then s.debitInterSwiteFeePartner 
										when bin.type in ('CREDIT','CHARGE CARD') then s.creditInterSwipeFeePartner end
							end,0)
		from merchantOrder o 
			inner join merchantCC cc on cc.id = o.ccID 
			inner join cardBinInfo bin on cc.bin = bin.bin 
			cross apply (select * from merchantSettings where customerid = @customerID) as s 
		where o.id = @orderID 
	end

	insert into merchantTransaction 
		(customerID
		,typeID
		,orderID
		,refundParentID
		,replenishParentID
		,feeParentID
		,withdrawParentID
		,createDate
		,holdDueDate
		,holdTranferID
		,amount
		,transferID
		,status
		,dueDate
		,feeAmount
		,costAmount
		,commissionAmount
		,walletOrderId)
	select
		@customerID,
		@typeID,
		@orderID,
		@refundParentID,
		@replenishParentID,
		@feeParentID,
		@withdrawParentID,
		getdate(),
		@holdDueDate,
		@holdTranferID,
		@amount,
		@transferID,
		@status,
		@dueDate,
		floor((@amount * @swipeFee / 100 + @transactionFee) * 100) / 100,
		floor((@amount * @swipeFeeCost / 100 + @transactionFeeCost) * 100) / 100,
		floor((@amount * @swipeFeePartner / 100 + @transactionFeePartner) * 100) / 100,
		@walletOrderId

	select @id = SCOPE_IDENTITY()

	update merchantOrder set confirmStatus = 4, confirmDate = getdate() where id = @orderID 

	if @swipeFee > 0
		insert into merchantTransaction
			(customerID
			,typeID
			,orderID
			,feeParentID
			,createDate
			,amount
			,transferID
			,status
			,dueDate)
		select
			@customerID,
			5,
			@orderID,
			@id,
			getdate(),
			-1 * floor((@amount * @swipeFee / 100 + @transactionFee) * 100) / 100,
			'',
			'',
			@feeDueDate 


end     
else
	update merchantTransaction set
		holdTranferID = isnull(@holdTranferID,holdTranferID),
		transferID = isnull(@transferID,transferID),
		walletOrderId = ISNULL(@walletOrderId, walletOrderId),
		status = isnull(@status,status)
	where id = @id

select 'id' = @id,'retCode'=0,'message'=''
GO

ALTER proc [dbo].[spGetClientCCOrder]
@id int
as

select mO.id,
	mO.customerID,
	mO.createDate,
	mO.orderID,
	mO.amount,
	mO.confirmStatus,
	mO.confirmReason,
	mO.confirmDate,
	mC.email,
	mC.firstName,
	mC.lastName,
	mC.address1,
	mC.address2,
	mC.city,
	mC.[state],
	mC.postalCode,
	mC.countryCode,
	mC.phone,
	mCC.cc,
	mT.status,
	mT.transferID,
	mT.walletOrderId

from merchantOrder mO
inner join merchantClient mC on mO.clientID = Mc.id
inner join merchantCC mCC on mO.ccID = mCC.id
left join merchantTransaction mT on mT.orderID = mO.id and typeID = 1
where mO.id = @id
GO

ALTER proc [dbo].[spGetPendingDepositTransactions]
	@customerID int
as
	select * from depositTransactions dt
	inner join depositSchedule ds on ds.deleteDate is null and dt.scheduleID = ds.id
	where (@customerID=-1 or ds.customerID = @customerID) and dt.confirmStatus in (1,4)
GO

ALTER proc [dbo].[spGetDepostSchedule]
	@customerID int
as

	SELECT s.[id]
      ,s.[customerID]
      ,s.[createDate]
      ,s.[updateBy]
      ,s.[updateDate]
      ,s.[fromPlaidTokenID]
	  ,fromA.id 'fromAppID'
	  ,fromA.exchangeID 'fromExchange'
	  ,fromA.name 'fromName'
	  ,fromA.bankID 'fromBankID'
	  ,fromA.bankName 'fromBankName'
	  ,fromA.network 'fromNetwork'
	  ,fromA.secretKeyID 'fromSecretKeyID'
	  ,toA.id 'toAppID'
	  ,toA.exchangeID 'toExchange'
	  ,toA.name 'toName'
	  ,toA.bankID 'toBankID'
	  ,toA.bankName 'toBankName'
	  ,toA.network 'toNetwork'
	  ,toA.secretKeyID 'toSecretKeyID'
      ,s.[minBalance]
      ,s.[transferAmount]
      ,s.[frequency]
      ,s.[lastRun]
      ,'active' = isnull(s.[active],1)
	  ,t.institutionID
	  ,t.institutionName   
	  ,t.accessToken 
	  ,s.lastError 
	  ,s.lastCheck 
	  ,s.fromBankBalance
	  ,'lastTxDate' = (select top 1 createDate from transactions tx where tx.scheduleID =s.id order by id desc)
	FROM [dbo].[depositSchedule] s 
		inner join customerAccount ca on s.customerID = ca.customerID and ca.typeID =1
		left join customerPlaidToken t on s.fromPlaidTokenID = t.id 
		left join vCustomerApp fromA on fromA.groupID = s.fromGroupAppID  
		left join vCustomerApp toA on toA.groupID = isnull(s.toGroupAppID,ca.appGroupID)
	where (@customerID=-1 or s.customerID = @customerID) 
		and s.deleteDate is null
	order by isnull(active,1) desc
GO

ALTER PROCEDURE [dbo].[spFindUnclaimedTransactionsForInvoice] @invoiceId AS INT
   ,@deviationPercent FLOAT = 10
AS
BEGIN
    DECLARE @startDate DATETIME
       ,@endDate DATETIME
       ,@invoiceDate DATETIME
       ,@customerId INT
       ,@sumFiat MONEY = null
       ,@destinationWallet NVARCHAR(64);

	IF EXISTS (SELECT * FROM dbo.transactions tx WHERE tx.externalPrivateInvoiceID = @invoiceId)
	begin
		declare @subTotalFiat money, @totalFiat money, @paidAmount decimal(38,18), @paidAmountFiat money
		select @subTotalFiat = subTotalFiat,
			@totalFiat =totalFiat,
			@paidAmount = paidAmount,
			@paidAmountFiat = paidAmountFiat
		from ftInvoiceTotal(@invoiceID)

		if @totalFiat <= @paidAmountFiat
			THROW 55001, 'UVE:Invoice already paid', 1;
		else
			select @sumFiat = @totalFiat - @paidAmountFiat;
	end
	IF NOT EXISTS (SELECT * FROM dbo.payoutInvoice p WHERE p.id = @invoiceId)
		THROW 55001, 'UVE:Invoice not found', 1;

	DECLARE @foundTransactions TABLE (id INTEGER, matchPercent INT);

    SELECT @destinationWallet = app.bankID
       ,@startDate = i.createDate
       ,@endDate = DATEADD(DAY, 14, i.createDate)
       ,@customerId = i.customerID
    FROM payoutInvoice i
        INNER JOIN customerAccount a ON a.id = i.toAccountID
        INNER JOIN vCustomerApp app ON app.customerID = a.customerID
                                       AND app.groupID = a.appGroupID
        INNER JOIN customer c ON c.id = a.customerID
    WHERE i.id = @invoiceId;

	if @sumFiat is null
		select @sumFiat = @totalFiat 
		from ftInvoiceTotal(@invoiceID);

    --take transactions without last 4 digits
    INSERT INTO @foundTransactions (matchPercent, id)
    SELECT DISTINCT 100
       ,tx.id
    FROM dbo.transactions tx
        INNER JOIN dbo.payoutInvoicePaymentMethod pipm ON pipm.invoiceID = @invoiceId
                                                          AND tx.toCoinCode = pipm.coinCode
        INNER JOIN dbo.coin c ON c.code = pipm.coinCode
    WHERE tx.createDate > @startDate
          AND tx.externalPublicInvoiceID IS NULL
          AND tx.type = 1
          AND tx.customerID = @customerId
          AND tx.toWallet = @destinationWallet
          AND (ROUND(tx.toAmount, c.decimals - 4) = ROUND(pipm.amount / POWER(10.0, c.decimals), c.decimals - 4));


    INSERT INTO @foundTransactions (matchPercent, id)
    SELECT DISTINCT 80
       ,tx.id
    FROM dbo.transactions tx
    WHERE tx.createDate > @startDate
          AND tx.createDate < @endDate
          AND (tx.externalPrivateInvoiceID IS NULL or exists(select 1 from payoutInvoice where id = tx.externalPrivateInvoiceID and publicInvoiceID is null))
          AND tx.type = 1
          AND tx.toWallet = @destinationWallet
          AND tx.toAmountFiat > @sumFiat * (100 - @deviationPercent) / 100
          AND tx.toAmountFiat < @sumFiat * (100 + @deviationPercent) / 100
          AND NOT EXISTS (SELECT * FROM @foundTransactions f WHERE f.id = tx.id);

    SELECT f.matchPercent
       ,tx.id
       ,'txID' = isnull(tx.txID,tx.txIDBB)
       ,tx.fromCoinCode AS CoinCode
       ,tx.network
       ,tx.toAmount AS Amount
       ,tx.toAmountFiat AS AmountFiat,@sumFiat
    FROM @foundTransactions f
        INNER JOIN dbo.transactions tx ON tx.id = f.id
	where isnull(tx.externalPrivateInvoiceID,0) != @invoiceId;

END;
GO

create or ALTER proc [dbo].[spGetCustomerByCompanySearch]
@phrase nvarchar(100),
@postalCode nvarchar(100) = null
as

select c.*
from customer c
where c.company !='' and dbo.[Levenshtein](c.company,@phrase,1000) <= 2
and (@postalCode is null or c.zip = @postalCode) 
and deleteDate is null
order by dbo.[Levenshtein](c.company,@phrase,1000) desc
GO

create or ALTER   proc [dbo].[spSaveTransferEvent]
	@id bigint=-1,
	@amount decimal(38,0)=null,
    @blockDate datetime=null,
    @blockNum bigint=null,
	@blockHash nvarchar(300)=null,
    @coinCode nvarchar(20)=null,
    @network nvarchar(10)=null,
    @fromAddress nvarchar(50)=null,
    @gasLimit bigint=null,
    @gasPrice bigint=null,
    @nonce bigint=null,
    @rawTx nvarchar(max)=null,
    @toAddress nvarchar(max)=null,
	@logIndex int=0,
    @txID nvarchar(300),
	@customerID int=null
as
	if @id<=0
	begin
		if not exists(select * from transferEvents where txID=@txID and toAddress=@toAddress and logIndex=@logindex)
		begin
			insert transferEvents(amount,blockDate,blockNum,blockHash, coinCode,network,fromAddress,gasLimit,gasPrice,nonce,rawTx,toAddress,txID,logIndex,customerID)
			select 	@amount,@blockDate,@blockNum,@blockHash,@coinCode,@network,@fromAddress,@gasLimit,@gasPrice,@nonce,@rawTx,@toAddress,@txID,@logIndex,@customerID

			select SCOPE_IDENTITY() id 
		end
		else select id from transferEvents where txID=@txID
	end
	else
	begin
		if @txID is null
		begin
			delete from transferEvents where id=@id
			select @id id
		end
	end
go


create or alter proc spSaveCustomerClosing
	@id INT,
	@createdByUserId INT=NULL,
	@customerId INT=NULL,
	@dt DATETIME=NULL,
	@gasStationBalanceFiat MONEY =NULL,
	@gasStationTransactionId INT =NULL,
	@closingFinishDt DATETIME =NULL,
	@estimatedWithdrawalFeeFiat MONEY =NULL,
	@gasReplenishmentTransactionId INT =NULL,
	@confirmStatus INT =NULL,
	@LastError NVARCHAR(128) = NULL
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
			confirmStatus,
			LastError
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
			@confirmStatus,
			@LastError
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
			confirmStatus = ISNULL(@confirmStatus,confirmStatus),
			LastError = @LastError -- set to NULL (clear the error) if not provided
		WHERE id = @id
	END

	SELECT @id AS id
  
END
GO

CREATE OR ALTER PROCEDURE [dbo].[spSaveCustomerClosingDetails]
    @id AS INT,
	@customerClosingId INT = NULL,
	@amountCoin DECIMAL(38, 18) = NULL,
	@amountFiat MONEY = NULL,
	@withdrawalAddress NVARCHAR(128) = NULL,
	@transactionId INT = NULL,
	@balanceAmountCoin DECIMAL(38, 18) = NULL,
	@balanceAmountFiat MONEY = NULL,
	@customerAppId INT = NULL

AS
BEGIN
	SET NOCOUNT ON

	IF @id <= 0
	BEGIN
		INSERT INTO dbo.customerClosingDetails
		(
		    customerClosingId,
		    amountCoin,
		    amountFiat,
		    withdrawalAddress,
		    transactionId,
		    balanceAmountCoin,
		    balanceAmountFiat,
		    customerAppId
		)
		VALUES
		(   @customerClosingId,
		    @amountCoin,
		    @amountFiat,
		    @withdrawalAddress,
		    @transactionId,
		    @balanceAmountCoin,
		    @balanceAmountFiat,
		    @customerAppId
		    )
		SELECT @ID = SCOPE_IDENTITY()
    END
	ELSE
    BEGIN
		UPDATE dbo.customerClosingDetails
		SET amountCoin = ISNULL(@amountCoin, amountCoin),
			amountFiat = ISNULL(@amountFiat, amountFiat),
			withdrawalAddress = ISNULL(@withdrawalAddress, withdrawalAddress),
			transactionId = ISNULL(@transactionId, transactionId),
			balanceAmountCoin = ISNULL(@balanceAmountCoin, balanceAmountCoin),
			balanceAmountFiat = ISNULL(@balanceAmountFiat, balanceAmountFiat),
			customerAppId = ISNULL(@customerAppId, customerAppId)
		WHERE id = @id
    END

	SELECT @id AS id
END
GO

create or ALTER   PROCEDURE [dbo].[spGetCustomerClosings]
	@id INT = null,
	@customerID INT = null,
	@confirmStatus INT = null
AS
BEGIN
	SET NOCOUNT ON;

	declare @idTable table (id int)

	INSERT INTO @idTable (id)
	SELECT cc.id
    FROM dbo.customerClosing cc
    WHERE (@id IS NULL OR cc.id = @id)
          AND (@confirmStatus IS NULL OR cc.confirmStatus = @confirmStatus OR (@confirmStatus = -1 AND cc.confirmStatus between 1 and 9 ))
		  AND (@customerID IS NULL OR cc.customerId =@customerID)

	SELECT * FROM dbo.customerClosing cc
	WHERE cc.id IN (SELECT ids.id FROM @idTable ids);

	SELECT * FROM dbo.customerClosingDetails cd
	WHERE cd.customerClosingId IN (SELECT ids.id FROM @idTable ids);
END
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
	--insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'BBETHFI','BB EthFi','BB'
	insert into customerCoinCode (customerID,coinCode,coinName,network) select @id,'PEPE','Pepe','ETH'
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

	/*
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
	*/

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
GO

ALTER proc [dbo].[spGetProfiles]
@customerID int
as
	declare @subject table(ID int primary key, addressName nvarchar(100))

	insert @subject select p.id, apr.name 
	from destinationProfile p
		inner join customerAddress aPr on apr.id = p.addressID
	where p.deleteDate is null and p.customerID = @customerID and aPr.deleteDate is null

	SELECT p.id
      ,[addressID]
	  ,[publicAddressID]
	  ,'addressName' = s.addressName  
	  ,'publicAddressName' = '' --obsoleote
      ,profileType 'type'
      ,p.[name]
	  ,[description]
      ,'withdrawExchangeID' = a.exchangeID 
	  ,'withdrawApiKey' = a.ApiKey 
      ,'withdrawSecretKeyID' = a.SecretKeyID 
	  ,'withdrawBankID' = a.bankID 
	  ,'withdrawBankName' = a.bankName 
	  ,'withdrawProxy' = zi.proxy 
	  ,'withdrawUserID' = a.wyreUserID 
	  ,withdrawAppID
      ,[destinationWallet]
	  ,destinationWalletOriginID
      ,p.[toCoinCode]
	  ,p.destinationTransactionNote
      ,p.[createDate]
      ,p.[createBy]
      ,[fiatLimit7day]
      ,[fiatLimit30day]
      ,p.[locked]
	  ,anonymousType
	  ,[accountingCompanySale]
	  ,accountingCompanySaleProxyID
	  ,preferredNetwork 
	  ,'accountingCompanySaleProxy' = ziSale.proxy 
	  ,[exchangeDelay]
	  ,[exchangeSplit]
	  ,[incomingWallet]
	  ,[incomingTransfer]
	  ,[incomingCategoryID]
	  ,p.exchangeProviderType
	  ,p.exchangeProviderAppID
	  ,'active' = isnull([active],1)
	  ,'lastTransaction' = t.createDate 
	  ,'lastAmount' = t.fromAmountFiat 
	  ,'totalTransactions' = trans.ct  
	  ,'totalSchedules' = isnull(schedules.ct,0)
	  ,'timeStamp' = isnull(convert(bigInt,p.versionStamp),-1)
	  ,bankFirstName
	  ,bankLastName
	  ,bankAccountNum
	  ,bankRoutingNum
	  ,bankAccountType
	FROM [dbo].[destinationProfile] p
	inner join @subject s on s.ID=p.id
	left join customerApp a on a.id = p.withdrawAppID  
	left join proxyZoneItem zi on zi.id = a.proxyID 
	left join (select destinationProfileID, max(t.createDate) 'dt', count(*)  'ct', max(t.id) 'id'
				from transactions t inner join @subject s on s.ID=t.destinationProfileID 
				where t.createDate < getdate()
				and t.type in (5,6,9)
				group by t.destinationProfileID) as trans on p.id = trans.destinationProfileID  
	left join (select destinationProfileID, count(*) 'ct' 
				from transactionSchedule ss  inner join @subject s on s.ID=ss.destinationProfileID 
				where ss.deleteDate is null
				and isnull(ss.endDate,getdate()) >= cast(getdate() as date)
				group by destinationProfileID) as schedules on p.id = schedules.destinationProfileID 
	left join transactions t on t.id = trans.id
	left join proxyZoneItem ziSale on ziSale.id = p.accountingCompanySaleProxyID 
	order by  isnull([active],1) desc, p.name
GO

ALTER proc [dbo].[spSaveProfile]
@id int,
@versionStamp bigint,
@customerID int = null,
@addressID int = null,
@publicAddressID int = null,
@type int = null,
@name nvarchar(100) = null,
@description nvarchar(255) = null,
@withdrawAppID int = null,
@destinationWallet nvarchar(600) = null,
@destinationWalletOriginID int = null,
@toCoinCode nvarchar(20) = null,
@destinationTransactionNote nvarchar(200) = null,
@createBy int = null,
@fiatLimit7day money = null,
@fiatLimit30day money = null,
@locked bit = null,
@anonymousType tinyint = null,
@accountingCompanySale nvarchar(100) = null,
@accountingCompanySaleProxyID int = null,
@preferredNetwork nvarchar(10) = null,
@active bit = null,
@exchangeDelay smallint = null,
@exchangeSplit smallint = null,
@incomingWallet nvarchar(50) = null,
@incomingTransfer tinyint = null,
@incomingCategoryID int = null,
@exchangeProviderType int = NULL, 
@exchangeProviderAppID int = NULL,
@dangerScore int = null,
@dangerScoreReason nvarchar(100) = null,
@bankAccountType tinyint = null,
@bankFirstName nvarchar(50) = null,
@bankLastName nvarchar(50) = null,
@bankAccountNum nvarchar(50) = null,
@bankRoutingNum nvarchar(50) = null

as
	if @type < 0
	begin
		if  exists(select 1 from transactions where destinationProfileID = @id and confirmStatus not in (2,3))
			THROW 50000,'UVE:Cannot remove profile while associated transaction in progress',1

		update [destinationProfile] set deleteDate = getdate(), updateDate = getdate(), updateBy = @createBy where id = @id
	end
	else if @id <= 0
	begin
		INSERT INTO [dbo].[destinationProfile]
           ([customerID]
           ,[addressID]
		   ,[publicAddressID]
           ,[profileType]
           ,[name]
		   ,[description]
		   ,[withdrawAppID]
           ,[destinationWallet]
		   ,[destinationWalletOriginID]
           ,[toCoinCode]
		   ,[destinationTransactionNote]
           ,[createDate]
           ,[createBy]
		   ,updateBy
		   ,updateDate
           ,[fiatLimit7day]
           ,[fiatLimit30day]
           ,[locked]
		   ,[anonymousType]
		   ,[accountingCompanySale]
		   ,[accountingCompanySaleProxyID]
		   ,[active]
		   ,[exchangeDelay]
		   ,[exchangeSplit]
		   ,[incomingWallet]
		   ,[incomingTransfer]
		   --,[incomingCategoryID]
		   ,preferredNetwork
		   ,exchangeProviderType
		   ,exchangeProviderAppID
		   ,bankAccountType
		   ,bankFirstName
		   ,bankLastName
		   ,bankAccountNum
		   ,bankRoutingNum
		   )
		SELECT
			@customerID,
			@addressID,
			@publicAddressID,
			@type,
			@name,
			@description,
			@withdrawAppID,
			@destinationWallet,
			@destinationWalletOriginID,
			@toCoinCode,
			@destinationTransactionNote,
			getdate(),
			@createBy,
			@createBy,
			getdate(), 
			@fiatLimit7day,
			@fiatLimit30day,
			@locked,
			@anonymousType,
			@accountingCompanySale,
			case when @accountingCompanySaleProxyID > 0 then @accountingCompanySaleProxyID else null end,
			@active,
			@exchangeDelay,
			@exchangeSplit,
			@incomingWallet,
			@incomingTransfer,
			--@incomingCategoryID,
			@preferredNetwork,
			@exchangeProviderType,
			@exchangeProviderAppID,
		    @bankAccountType,
		    @bankFirstName,
		    @bankLastName,
		    @bankAccountNum,
		    @bankRoutingNum

		select @id = SCOPE_IDENTITY()

		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,userid,customerID,profileID,details, dangerScore,dangerScoreReason  )
		select getdate(), 3, @createBy, @createBy,@customerID,@id, '',@dangerScore,@dangerScoreReason  

		if isnull(@incomingWallet,'') !=''
			update transactions set 
				destinationProfileID = @id 
			where customerid = @customerID 
			and destinationProfileID = (select id from destinationProfile where customerid = @customerID and incomingTransfer = 1 and locked = 1)
			and type = 1
	end
	else
	begin
		UPDATE [dbo].[destinationProfile]
			SET [addressID] = isnull(@addressID,addressID)
			,[publicAddressID] = isnull(@publicAddressID, publicAddressID)
			,[profileType] = isnull(@type, profileType)
			,[name] = isnull(@name,name)
			,[description] = isnull(@description,description)
			,withdrawAppID = isnull(@withdrawAppID,withdrawAppID)
	        ,[destinationWallet] = isnull(@destinationWallet,destinationWallet)
			,[destinationWalletOriginID] = isnull(@destinationWalletOriginID,destinationWalletOriginID)
			,[toCoinCode] = isnull(@toCoinCode,toCoinCode)
			,[destinationTransactionNote] = isnull(@destinationTransactionNote,destinationTransactionNote)
			,[updateDate] = getdate()
			,[updateBy] = @createBy 
			,[fiatLimit7day] = isnull(@fiatLimit7day ,fiatLimit7day)
			,[fiatLimit30day] = isnull(@fiatLimit30day ,fiatLimit30day)
			,[anonymousType] = isnull(@anonymousType,anonymousType)
			,[accountingCompanySale] = isnull(@accountingCompanySale,accountingCompanySale)
			,[accountingCompanySaleProxyID] = case when @accountingCompanySaleProxyID <= 0 then null else isnull(@accountingCompanySaleProxyID,accountingCompanySaleProxyID) end
			,[active] = isnull(@active,active)
			,[exchangeDelay] = isnull(@exchangeDelay,exchangeDelay)
			,[exchangeSplit] = isnull(@exchangeSplit,exchangeSplit)
			,[incomingWallet] = isnull(@incomingWallet,incomingWallet)
			--,[incomingCategoryID] = isnull(@incomingCategoryID,incomingCategoryID)
			,[preferredNetwork] = isnull(@preferredNetwork,preferredNetwork)
			,exchangeProviderType = isnull(@exchangeProviderType,exchangeProviderType)
			,exchangeProviderAppID = isnull(@exchangeProviderAppID,exchangeProviderAppID)
			,bankAccountType = isnull(@bankAccountType,bankAccountType)
			,bankFirstName = isnull(@bankFirstName,bankFirstName)
			,bankLastName = isnull(@bankLastName,bankLastName)
			,bankAccountNum = isnull(@bankAccountNum,bankAccountNum)
			,bankRoutingNum = isnull(@bankRoutingNum,bankRoutingNum)
		WHERE id = @id
		and (@versionStamp is null or versionStamp = @versionStamp)

		declare @errMes varchar(200)
		if @@ROWCOUNT = 0
		begin
			set @errMes = N'UVE:Profile information is outdated. ID:' + convert(varchar(20),@id)
			RAISERROR (@errMes, 16, 1)
			return -1
		end
	end

select 'id' = id, convert(bigint,versionStamp) 'timeStamp'
from [destinationProfile] where id = @id
GO

create or alter proc spSaveUserCustomerVisit
@userID int,
@customerID int
as

insert into userCustomerVisit 
select @userID,getdate(),@customerID 
GO

ALTER proc [dbo].[spSaveInvoice]
	@id int,
	@customerID int,
	@addressID int = null,
	@exchangeFee decimal(18,2) = null,
	@networkFee money = null,
	@discount money = null,
	@shipping money = null,
	@tax money = null,
	@memo nvarchar(max) = null,
	@attachment nvarchar(50) = null,
	@transactionID int = null,
	@invoiceType int = null,
	@accountingSyncDate datetime = null,
	@accountingError nvarchar(max) = null,
	@accountingID int = null,
	@accountingDocId nvarchar(50) = null,
	@attachmentID nvarchar(50) = null,
	@approveStatus int = null,
	@approveBy int = null,
	@approveDate datetime = null,

	@dueDate datetime = null,
	@invoiceDate datetime = null,
	@expirationDate datetime = null,
	@toAccountID int = null,
	@fromCustomerID int = null,
	@publicInvoiceID nvarchar(300) = null,
	@taskID int = null,
	@settleDate datetime = null,

	@deleteItems bit = null,
	@deletePaymentMethods bit = null,
	@groupNameExists bit = null
as

if @deleteItems = 1
begin
	if exists(select 1 from transactions where externalPrivateInvoiceID = @id)
		THROW 50000,'UVE:Invoice used as Private',1

	update payoutInvoice set deleteDate = getdate() where id = @id
	update transactions set externalPublicInvoiceID = null where externalPublicInvoiceID = @id
	update transactions set internalInvoiceID = null where internalInvoiceID = @id
	update transactions set externalSalesInvoiceID = null where externalSalesInvoiceID = @id
	update customerNftInvoice set payoutInvoiceID = null where payoutInvoiceID = @id 
end

if @id <= 0
begin
	if @addressID is null and @transactionID is not null
	begin
		declare @tType int
		select @tType = type from transactions where id = @transactionID 

		if @invoiceType = 1
			select @addressID = addressID  
			from destinationProfile 
			where (
					(@tType in(1,8) and  incomingTransfer=1) --incoming income
					or 
					(@tType in(2,3,10) and  incomingTransfer=2) --service fees
				 )
			and customerID= @customerID 
			and profileType = 1 --wallet/wallet
		else if @invoiceType = 2
			select @addressID = publicAddressID   
			from destinationProfile 
			where (
					(@tType in(1,8) and  incomingTransfer=1) --incoming income
					or 
					(@tType in(2,3,10) and  incomingTransfer=2) --service fees
				 )
			and customerID= @customerID 
			and profileType = 1 --wallet/wallet
		else
			select @addressID = addressID 
			from transactions t inner join destinationProfile d on d.id = t.destinationProfileID and t.id = @transactionID 
	end

	if @invoiceType = 1 and @addressID is null and @fromCustomerID is null
		RAISERROR (N'UVE:Recipient Address missing', 16, 1)
	else if @addressID is null and @fromCustomerID is null
		select @id = 0
	else
	begin		 
		insert into payoutInvoice (
			customerID,
			addressID,
			exchangeFee,
			networkFee,
			discount,
			shipping,
			tax,
			memo,
			attachment,
			dueDate,
			invoiceDate,
			expirationDate,
			toAccountID,
			fromCustomerID,
			publicInvoiceID, 
			createDate,
			taskID,
			taskCreateDate,
			groupNameExists,
			accountingID,
			accountingSyncDate,
			accountingDocId)
		select @customerID,
			@addressID,
			@exchangeFee,
			@networkFee,
			@discount,
			@shipping,
			@tax,
			@memo,
			@attachment,
			@dueDate,
			@invoiceDate,
			@expirationDate,
			@toAccountID,
			@fromCustomerID,
			@publicInvoiceID,
			getdate(),
			@taskID,
			case when @taskID is null then null else getdate() end,
			@groupNameExists,
			@accountingID,
			@accountingSyncDate,
			@accountingDocId

		select @id = SCOPE_IDENTITY()

		if @fromCustomerID is null and @transactionID is not null
		begin
			if @invoiceType = 1
				update transactions set externalPrivateInvoiceID = @id where id = @transactionID 
			else if @invoiceType = 2
				update transactions set externalPublicInvoiceID = @id where id = @transactionID 
			else if @invoiceType = 3
				update transactions set externalSalesInvoiceID = @id where id = @transactionID 
			else if @invoiceType = 4
				update transactions set internalInvoiceID = @id where id = @transactionID 
		end
	end
end
else if  isnull(@deleteItems,0) = 0
	update payoutInvoice set
		exchangeFee = isnull(@exchangeFee,exchangeFee),
		networkFee = isnull(@networkFee,networkFee),
		discount = isnull(@discount,discount),
		shipping = isnull(@shipping,shipping),
		tax = isnull(@tax,tax),
		memo = isnull(@memo,memo),
		attachment = isnull(@attachment,attachment),
		accountingSyncDate = isnull(@accountingSyncDate, accountingSyncDate),
		accountingError = isnull(@accountingError,accountingError),
		accountingID = isnull(@accountingID,accountingID),
		accountingDocId  = isnull(@accountingDocId,accountingDocId),
		attachmentID = isnull(@attachmentID,attachmentID),
		approveStatus = isnull(@approveStatus,approveStatus),
		approveBy = isnull(@approveBy,approveBy),
		approveDate = isnull(@approveDate,approveDate),
		dueDate = isnull(@dueDate,dueDate),
		invoiceDate = isnull(@invoiceDate,invoiceDate),
		expirationDate = isnull(@expirationDate,expirationDate),
		toAccountID = isnull(@toAccountID,toAccountID),
		fromCustomerID = isnull(@fromCustomerID,fromCustomerID),
		publicInvoiceID = isnull(@publicInvoiceID,publicInvoiceID), 
		addressID = isnull(@addressID,addressID),
		taskID = isnull(@taskID,taskID),
		taskCreateDate = case when @taskID is not null then getdate() else taskCreateDate end,
		settleDate = isnull(@settleDate,settleDate), 
		updatedate = getdate()
	where id = @id

if @deleteItems = 1
	delete from payoutInvoiceItem where invoiceID = @id

if @deletePaymentMethods = 1
begin
	update payoutInvoice set taskID=null, taskCreateDate=null where id = @id
	update payoutInvoicePaymentMethod set deletedDate = getdate() where invoiceID = @id
end

select 'id' = @id
GO

ALTER   proc [dbo].[spSaveInvoicePaymentMapping]
@invoiceID int,
@toWallet nvarchar(300),
@txID nvarchar(300),
@fromWallet nvarchar(300) = null,
@amountFiat money = null
as

declare @extInvoiceID int
declare @foundID int, @txWallet nvarchar(200), @txCustomerID int, @totalPaidFiat money, @totalFiat money, @addressID int

select @foundID = id, @txWallet = isnull(fromWallet,fromWalletBB), @txCustomerID = customerID from transactions where @txID = isnull(txID,txIDBB) and type=1

select @totalPaidFiat = paidAmountFiat, @totalFiat = totalFiat from dbo.ftInvoiceTotal(@invoiceID)

if @foundID > 0 
begin
	select @extInvoiceID = externalPrivateInvoiceID from transactions where id = @foundID

	declare @docID int, @profileID int
	select @docID = TRY_CONVERT(int, accountingDocId), @addressID = addressID from payoutInvoice where id = @invoiceID

	select @profileID=p.id 
	from destinationProfile p where p.customerID= @txCustomerID and profileType = 1 and p.deleteDate is null and p.addressID = @addressID 

	if @profileID is null
	begin
		insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
		select @txCustomerID,id,1,name,'incoming invoice','any',getdate(),'incoming invoice'
		from customerAddress 
		where id = @addressID 

		select @profileID = SCOPE_IDENTITY()
	end

	update transactions set
		externalPrivateInvoiceID = @invoiceID
		,invoice = isnull(@docID,invoice)
		,destinationProfileID = isnull(@profileID,destinationProfileID)
	where id = @foundID 
end

--clear dummy invoice ID that was created with incoming handler
if @extInvoiceID > 0 and @extInvoiceID != @invoiceID
begin
	update payoutInvoice set deleteDate = getdate() where id = @extInvoiceID
end	

--link invoice to sender in case it wasn't linked
if @fromWallet is not null and exists(select 1 from payoutInvoice where id = @invoiceID and fromCustomerID is null)
begin
	declare @foundWallet nvarchar(300)
	select @foundWallet = customerID from customerApp where bankID = @fromWallet
	if @foundWallet is not null
		update payoutInvoice set
			fromCustomerID = @foundWallet 
		where id = @invoiceID
end

if @foundID > 0 and @totalFiat <=  @totalPaidFiat + @amountFiat 
begin
	update payoutInvoice set settleDate = getdate() where id = @invoiceID and settleDate is null
	
	select 'foundID' = isnull(@foundID,0), 'settled' = 1
end
else
	select 'foundID' = isnull(@foundID,0), 'settled' = 0
GO

ALTER proc [dbo].[spGetInvoiceForProcess]
as
	declare @ids table (id int, paidAmount decimal(38,10), paidAmountFiat money, totalFiat money, taskCreateDate datetime)

	insert into @ids
	select i.id, ft.paidAmount, ft.paidAmountFiat, ft.totalFiat, taskCreateDate
	from payoutInvoice i cross apply dbo.ftInvoiceTotal(i.id) ft
	where dateadd(day,7,i.expirationDate) > getdate()
	and i.taskCreateDate is not null
	and dateadd(hour,4,taskCreateDate) > getdate()
	and i.settleDate is null
	and paidAmountFiat < totalFiat

	select i.taskID,i.customerID 'toCustomerID', i.fromCustomerID, i.toAccountID, ad.emailAddress,th.url, i.accountingDocId,
	app.bankID 'toWallet', app.bankName 'toCoinCode', app.network 'toNetwork', i.taskCreateDate, c.fiatCode, 
	ids.*,
	c.company 'fromCompany'
	from payoutInvoice i inner join @ids ids on i.id = ids.id 
		inner join customerAccount a on a.id = i.toAccountID 
		inner join vCustomerApp app on app.groupID = a.appGroupID 
		inner join customer c on i.customerID = c.id
		inner join customerAddress ad on i.addressID = ad.id 
		inner join theme th on th.id = c.themeID 

	select m.id, m.invoiceID, m.coinCode,m.network,m.amount,m.selectedByUser   
	from payoutInvoicePaymentMethod m inner join @ids ids on ids.id = m.invoiceID 
	where m.deletedDate is null 

	select i.id 'invoiceID', t.id, t.toAmount, t.toCoinCode, t.network, 'txID' = isnull(t.txID,t.txIDBB), tt.decimals   
	from payoutInvoice i inner join @ids ids on i.id = ids.id 
		inner join customerAccount a on a.id = i.toAccountID 
		inner join vCustomerApp app on app.groupID = a.appGroupID 
		inner join payoutInvoicePaymentMethod m on m.invoiceID = i.id 
		inner join etherToken tt on tt.coinCode = app.bankName and tt.network = app.network  
		inner join transactions t on i.customerID = t.customerId and t.type=1 and (t.toWallet = app.bankID or t.toWalletBB = app.bbWallet) 
					and confirmStatus != 3 and t.createDate > i.taskCreateDate and t.toCoinCode = m.coinCode 
					and t.toAmount =  cast(m.amount as decimal(38,10)) / power(cast(10 as numeric),tt.decimals)
GO

ALTER proc [dbo].[spGetInvoiceForPayment]
@customerID int = null,
@id int = null,
@publicID nvarchar(300) = null,
@pendingOnly bit = null
as

declare @ids table (id int, toCustomerID int)

if @pendingOnly = 1
begin
	select 'count' = count(id)
	from payoutInvoice 
	where deleteDate is null
	and fromCustomerID = @customerID and expirationDate > dateadd(month,-1, getdate())
	and settleDate is null

	return
end

insert into @ids 
select i.id, a.customerID 
from payoutInvoice i
	inner join customerAccount a on a.id = i.toAccountID
	inner join vCustomerApp app on app.customerID = a.customerID and app.groupID = a.appGroupID 
where i.deleteDate is null
and (
	(@id is not null and i.id = @id and i.customerID = @customerID)
	or (@publicID is not null and publicInvoiceID = @publicID)
	or (@id is null and @publicID is null and @customerID is not null and i.customerID = @customerID and expirationDate > dateadd(month,-1, getdate()))
	or (@id is null and @publicID is null and @customerID is not null and fromCustomerID = @customerID and expirationDate > dateadd(month,-1, getdate()))
)

select i.*, ids.toCustomerID , app.bankID,app.bankName,app.network, it.totalFiat, it.sentAmountFiat, it.paidAmountFiat    
from payoutInvoice i inner join @ids as ids on i.id = ids.id 
	inner join customerAccount a on a.id = i.toAccountID
	inner join vCustomerApp app on app.customerID = a.customerID and app.groupID = a.appGroupID 
	cross apply dbo.ftInvoiceTotal(i.id) it 

select * 
from payoutInvoiceItem i inner join @ids as ids on i.invoiceID = ids.id 

select m.* 
from payoutInvoicePaymentMethod m inner join @ids as ids on m.invoiceID = ids.id 
where m.deletedDate is null

select t.id, t.externalPrivateInvoiceID, 
	t.toAmount 'amount', t.toAmountFiat 'amountFiat'
from transactions t inner join @ids as ids on t.externalPrivateInvoiceID = ids.id 
	inner join payoutInvoice i on i.id = ids.id 
where t.type = 1


select distinct c.id,phone,'company' = case when isnull(company,'')='' then c.name else company end,address1,address2,city,state,zip,country , c.coinCode, c.fiatCode  
from payoutInvoice i 
	inner join @ids as ids on i.id = ids.id 
	inner join customerAccount a on a.id = i.toAccountID
	inner join customer c on c.id = a.customerID 
GO


create or ALTER   proc [dbo].[spGetTransactionsWithBadFiat]
as

select 
t.id,
t.customerID,
t.createDate,
t.fromCoinCode,
t.fromAmount,
t.fromAmountFiat,
t.toCoinCode,
t.toAmount,
t.toAmountFiat,
c.FiatCode, 
'createDateParent' = t.confirmDate 
From transactions t
	inner join customer c on t.customerID=c.id
where t.id> (select fiatCheckLastID from config)
	AND t.fromAmount > 0  
	and (
			--((abs(t.fromamount-t.fromamountfiat)<0.001 and t.fromcoincode!='usdc' and t.fromCoinCode !='usdt' and t.fromAmount >0 and t.fromCoinCode !='bbwcr' and t.fromCoinCode !='bbwcp' AND t.fromAmountFiat > 0) 
			--or (t.toCoinCode !='usdc' and t.toCoinCode !='usdt' and t.toCoinCode !='bbwcr' and t.toCoinCode !='bbwcp' and  abs(t.toAmount-t.toAmountFiat)<0.001) and t.toAmount >0  AND t.toAmountFiat > 0)  
			--or 
			(t.fromAmountFiat is null and t.fromCoinCode !='usdc') 
			or (t.toAmountFiat is null and t.toCoinCode !='usdc') 
			or (t.fromAmountFiat =0 and t.fromAmount >0 and t.fromCoinCode not in ('USDC','USDT') and (t.fromCoinCode <>'TRX' or t.fromAmount >0.0001)) 
			or (t.toAmountFiat =0 and t.toAmount >0 and t.fromCoinCode not in ('USDC','USDT') and (t.toCoinCode <>'TRX' or t.toAmount >0.0001))
		)

--if exists(select 1 from #subjects)
--	insert into #subjects
--	select
--	t.id,
--	t.customerID,
--	t.createDate,
--	t.fromCoinCode,
--	t.fromAmount,
--	t.fromAmountFiat,
--	t.toCoinCode,
--	t.toAmount,
--	t.toAmountFiat,
--	c.FiatCode, 
--	'createDateParent' = t.confirmDate
--	from transactions t inner join customerAccountBalance b on t.id = b.transactionID 
--		inner join customer c on t.customerID=c.id
--		left join #subjects s on t.id = s.id 
--	where t.id > (select min(id) from #subjects)
--	and s.id is null
--	and t.fromAmount > 0

--select * from #subjects 

--drop table #subjects 
GO

create or ALTER proc [dbo].[spGetCustomerSearch]
@text nvarchar(100)
as
	select c.id, c.name, c.tag  from customer c inner join customerAccount w on c.id = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
	where c.activeStatus = 1 and c.deleteDate is null
	and (c.name like @text + '%' or c.tag like @text + '%')
GO

create or ALTER  proc [dbo].[spSaveCustomerClosingDetailsBulk]
@createBy int,
@customerId INT,
@reason nvarchar(max),
@json AS NVARCHAR(MAX)
as

BEGIN TRY
	begin transaction
		INSERT INTO dbo.customerClosing (createdByUserId, customerId, dt, confirmStatus,reason)
		select @createBy,@customerId,GETDATE(),1,@reason 

		declare @id int
		select @id = SCOPE_IDENTITY()

		INSERT INTO dbo.customerClosingDetails (customerClosingId, withdrawalAddress,customerAppId)
		select @id,
			j.address,
			j.appID
		from
			OPENJSON(@json)
			WITH
			(
				appID INT,
				[address] nvarchar(200)
			) j
		order by j.appID

		select 'id' = @id, 'customerID' = @customerId 
	commit transaction
END TRY
BEGIN CATCH
    ROLLBACK TRAN;
	THROW
END CATCH
GO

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
   ,@requestID NVARCHAR(300) = NULL
AS
BEGIN
	if @id <= 0
		select top 1 @id=id from bbCoinBook where @opCode=opCode and @requestID =requestID --( or (@customerID =customerID and @txid=txID and [address] = @address))
    IF @id <= 0
    BEGIN
		if @amount <=0 
		begin
			declare @mes nvarchar(80)= 'Coin amount must be positive';
			THROW 50000,@mes,1;
		end
        INSERT INTO dbo.bbCoinBook (customerID, createDate, opCode, coinCode, [address], amount, taskID, txID, updateDate, confirmStatus, parentTransactionID, opTxId, requestID)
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
           ,@opTxId
           ,@requestID;
        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN
        UPDATE dbo.bbCoinBook
        SET confirmStatus = ISNULL(@confirmStatus, confirmStatus)
           ,opTxId = ISNULL(@opTxId, opTxId)
           ,taskID = ISNULL(@taskID, taskID)
        WHERE id = @id;
    END;

    SELECT @id id;
END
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

ALTER proc [dbo].[spGetCustomerCoinCode]
as
	select cc.coinCode, cc.network , et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.coldStorage, et.preserveWallet
	from dbo.customerCoinCode cc
	left outer join etherToken et on cc.coinCode = et.coinCode and cc.network = et.network 
	where isnull(exclude,0)=0
	group by cc.coinCode, cc.network, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.coldStorage, et.preserveWallet
GO

create or alter proc spGetUnusedApplicant
@customerID int
as

declare @userID int, @applicantID nvarchar(50)
select @userID = u.id, @applicantID = f.applicantID from customer c 
inner join users u on c.masterUserID =u.id
inner join kycField f on u.id=f.userID 
where c.id = @customerID

if @applicantID is not null and exists(select 1 from customer c where c.deleteDate is null and  c.id != @customerID and masterUserID = @userID)
	set @applicantID = null

select 'userID' = @userID, 'applicantID' = @applicantID
GO


create or ALTER proc [dbo].[spSaveSpreadBook]
@id int = 0,
@entryType smallint = null,
@transactionID int = NULL,
@coinCode nvarchar(20) = null,
@coinAmount decimal(38, 18) = null,
@fiatAmount money = null,
@exchangeAccountID int = NULL,
@exchangeTaskID int = NULL,
@themeID int =NULL,
@reserveID int =NULL,
@currentStatus int = NULL,
@bbBookId INT = NULL,
@withdrawTaskId INT = NULL
as
BEGIN
	if @id<=0 and @entryType in(-1,0,1) and not exists(select 1 from spreadBook where transactionID = @transactionID and isnull(exchangeTaskID,0) = isnull(@exchangeTaskID,0))
	begin
		-- new income
		insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID,reserveID)
		select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID,@reserveID 

		select @id = SCOPE_IDENTITY()
	end
	else if @id <=0 and @entryType = 2
	begin
		-- existing withdrawal
		select @id = id from spreadBook where entryType = 2 and exchangeAccountID = @exchangeAccountID and reserveID = @reserveID and coinCode = @coinCode and currentStatus not in (2,3)

		if isnull(@id,0) <= 0
		begin
			--new withdrawal
			insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID,reserveID,currentStatus,statusDate,bbBookId, withdrawTaskId)
			select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID,@reserveID,@currentStatus,getdate(), @bbBookId, @withdrawTaskId  

			select @id = SCOPE_IDENTITY()
		end
	end
	else if @id > 0
		update spreadBook set
			entryType = case when entryType<1 and isnull(@entryType,entryType)=1 then isnull(@entryType,entryType) else entryType end,
			exchangeTaskID = isnull(@exchangeTaskID,exchangeTaskID),
			currentStatus = isnull(@currentStatus,currentStatus),
			bbBookId = ISNULL(@bbBookId, bbBookId),
			withdrawTaskId = ISNULL(@withdrawTaskId, withdrawTaskId),
			statusDate = case when @currentStatus is not null then getdate() else statusDate end
		where id = @id


	SELECT 'id' = @id 
END
GO

ALTER proc [dbo].[spSaveBlockchainStats]
@code varchar(5),
@blockReward numeric(12,6) = null,
@blockTime int = null,
@difficulty numeric(38,4) = null,
@dailyProfit numeric(38,4) = null
as

insert into globalStaffingLookup.dbo.blockchainStats select @code,getdate(),@blockReward,@blockTime,@difficulty,@dailyProfit 
GO

ALTER proc [dbo].[spInsertTransactionFeeDetail]
	@feeID int,
	@transactionID int,
	@customerID int,
	@typeID int,
	@amount money
as

	if @feeID =0
		select @feeID = id from transactionFees where transactionID = @transactionID and amount =0 and spent=0
	if isnull(@feeID,0)=0
	begin
		insert into transactionFees (transactionID,customerID,transactionAmount,toCoinCode,createDate,amount,spent)
		select @transactionID,@customerID,t.fromAmountFiat,t.toCoinCode,getDate(),0,0
		from transactions t where t.id = @transactionID;

		select @feeID=SCOPE_IDENTITY()
	end
	if not exists(select 1 from transactionFeeDetails where feeID = @feeID and typeID = @typeID)
	begin
		insert into transactionFeeDetails (feeID,transactionID,customerID,typeID,amount)
		select @feeID,@transactionID,@customerID,@typeID,@amount 
	
		select SCOPE_IDENTITY() id
	end
	else
		select id
		from transactionFeeDetails 
		where feeID = @feeID and typeID = @typeID
GO

create or ALTER   proc [dbo].[spGetReportNFTServiceInvoices]
	@startDate datetime ,
	@endDate datetime ,
	@nftName nvarchar(100) = null,
	@breakdown bit = null,
	@customerID int
as
	if @breakdown = 1
		select info.*, i.description, sum(indexValue) 'kw Usage', cast(sum(i.amountFiat * i.qty) as numeric(9,2)) 'invoiceTotal'
		from (
			select inv.id, inv.createDate, 'customer' = c.name, 'package' =n.name, 'transactionId' = incomeTran.id, 'coinAmount' = incomeTran.toAmount, 'coinCode' = incomeTran.toCoinCode, 'fiatAmount'= cast(incomeTran.toAmountFiat as numeric(9,2))
			from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
				inner join customer c on c.id = appN.customerID 
				inner join nftIncome i on n.id = i.tokenId 
				inner join nftIncomeDistribution d on i.id = d.nftIncomeId 
				inner join nftIncomeDistributionFees f on d.id = f.distributionID 
				inner join transactions feeTran on f.feeTransactionID = feeTran.id
				inner join payoutInvoice inv on feeTran.externalPrivateInvoiceID = inv.id 
				left join transactions incomeTran on incomeTran.customerID = @customerID and incomeTran.type = 1 and incomeTran.confirmStatus = 2 and incomeTran.externalPrivateInvoiceID = feeTran.externalPrivateInvoiceID 
			where n.customerid = @customerid
			and f.feeTypeID = 2
			and feeTran.createDate >= @startDate and feeTran.createDate < dateadd(day,1,@endDate) 
			and (@nftName is null or n.name like @nftName + '%')
			) as info inner join payoutInvoiceItem i on info.id = i.invoiceID 
		group by info.id,createDate,customer,package,coinAmount,fiatAmount,coinCode,i.description,transactionId,i.startDate  
		order by createDate,  i.startDate
	else
		select info.*, min(i.groupName) 'groupName', sum(indexValue) 'kw Usage', cast(sum(i.amountFiat * i.qty) as numeric(9,2)) 'invoiceTotal'
		from (
			select inv.id, inv.createDate, 'customer' = c.name, 'package' =n.name + ' (' + cast(n.id as varchar(20)) + ')', 'transactionId' = incomeTran.id, 'coinAmount' = incomeTran.toAmount, 'coinCode' = incomeTran.toCoinCode, 'fiatAmount'= cast(incomeTran.toAmountFiat as numeric(9,2))      
			from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
				inner join customer c on c.id = appN.customerID 
				inner join nftIncome i on n.id = i.tokenId 
				inner join nftIncomeDistribution d on i.id = d.nftIncomeId 
				inner join nftIncomeDistributionFees f on d.id = f.distributionID 
				inner join transactions feeTran on f.feeTransactionID = feeTran.id
				inner join payoutInvoice inv on feeTran.externalPrivateInvoiceID = inv.id 
				left join transactions incomeTran on incomeTran.customerID = @customerID and incomeTran.type = 1 and incomeTran.confirmStatus = 2 and incomeTran.externalPrivateInvoiceID = feeTran.externalPrivateInvoiceID 
			where n.customerid = @customerid
			and f.feeTypeID = 2
			and feeTran.createDate >= @startDate and feeTran.createDate < dateadd(day,1,@endDate)
			and (@nftName is null or n.name like @nftName + '%')
			) as info inner join payoutInvoiceItem i on info.id = i.invoiceID 
		group by info.id,info.createDate,customer,package,coinAmount,fiatAmount,coinCode,transactionId
		order by createDate 
GO

CREATE OR ALTER PROCEDURE [dbo].[spConfirmConsolidationTransactionV2] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY
	   ,@tokenId INT
	   ,@direction SMALLINT
	   ,@splitAmount INT = -1
	   ,@toWalletId INT
	   ,@reserveId INT;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
	   ,@toWalletId = ct.toWalletId
	   ,@reserveId = ct.reserveId
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	IF @ctConfirmStatus = 2 OR @ctConfirmStatus = 3
	BEGIN
		RETURN 0
    END


    SELECT @feeAmountFiat = ISNULL(SUM(-amount), 0)
    FROM dbo.transactionFeeDetails f
    WHERE f.transactionID = @transactionID AND f.amount < 0;

    UPDATE ct
    SET ct.confirmStatus = CASE WHEN tx.confirmStatus = 2 THEN 2 ELSE 3 END
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       --,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2 AND @toWalletId > 0
    BEGIN
		DELETE FROM dbo.reservePoolSettlementV2 WHERE documentTypeId = 1 AND documentId = @id

        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

		SELECT @direction = CASE
					WHEN etTo.coinCode = 'USDC' THEN
							1 --sell
						ELSE
							0 --buy
					END,
				@tokenId = CASE
					WHEN etTo.coinCode = 'USDC' THEN
						etFrom.id
					ELSE
						etTo.id
					END,
				--if no conversion, add half of amount to buy and sell
				--need some other solution for BTC->BTC consolidation
				@splitAmount = CASE WHEN etTo.id = etFrom.id THEN 2 ELSE 1 END
		FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN dbo.customerReserveWallet crwFrom ON crwFrom.id = ct.fromWalletId
			INNER JOIN dbo.etherToken etFrom ON etFrom.coinCode = crwFrom.coinCode AND etFrom.network = crwFrom.network
			INNER JOIN dbo.customerReserveWallet crwTo ON crwTo.id = ct.toWalletId
			INNER JOIN dbo.etherToken etTo ON etTo.coinCode = crwTo.coinCode AND etTo.network = crwTo.network
		WHERE ct.id = @id;

		INSERT INTO dbo.reservePoolSettlementV2
		(
		    reserveId,
		    isIncome,
		    date,
		    documentTypeId,
		    documentId,
		    tokenId,
		    amountCoin,
		    amountFiat,
		    feeAmountFiat,
		    direction --buy (USDC->XXX) - 0, sell - 1 (XXX->USDC)
		)
		SELECT ct.reserveId
		    ,@reserveId
		    ,GETDATE()
		    ,1
		    ,@id
		    ,@tokenId
		    ,CASE WHEN @splitAmount = 2 THEN 0 ELSE CASE WHEN @direction = 0 THEN tx.toAmount ELSE tx.fromAmount END END
		    ,CASE WHEN @splitAmount = 2 THEN 0 ELSE tx.toAmountFiat END
		    ,@feeAmountFiat / CONVERT(FLOAT, @splitAmount)
		    ,ABS(@direction - r.v)
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN (SELECT 0 AS v UNION ALL SELECT 1) r ON 1 = 1
        WHERE ct.id = @id
		--if we have @splitAmount = 2, add 2 lines
		AND (r.v < @splitAmount)

    END;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[spSettleReservePoolUsageFeeV2] @reserveId INT
   ,@fromTokenId INT
   ,@toTokenId INT
   ,@documentTypeId INT = NULL
   ,@documentId INT = NULL
   ,@fromAmountCoin DECIMAL(38, 18)
   ,@toAmountCoin DECIMAL(38, 18)
   ,@estimate BIT = 0
AS
BEGIN
    DECLARE @i INT = 0
		,@settlementAmountCoin DECIMAL(38, 18) = 0
		,@settlementAmounFiat MONEY = 0
		,@settlementFeeAmount MONEY = 0
		,@settlementId INT
	    ,@totalSettlementFeeAmount MONEY = 0;

    --we do not check amount. maybe we should remove old record if we called with a different amount
    --but this should not happen
    SELECT @settlementId = MAX(rps.id)
       ,@settlementAmountCoin = SUM(rps.amountCoin)
       ,@settlementFeeAmount = SUM(rps.feeAmountFiat)
    FROM dbo.reservePoolSettlementV2 rps
    WHERE rps.documentTypeId = @documentTypeId
          AND rps.documentId = @documentId

    IF @settlementId IS NOT NULL
    BEGIN
        SELECT 0.0 SettlementAmountCoin
           ,@settlementFeeAmount FeeAmountFiat;
        RETURN;
    END;

	WHILE @i < 2
	BEGIN
		DECLARE @amountCoinRest DECIMAL(38, 18) = -1
		   ,@amountFiatRest MONEY
		   ,@feeAmountFiatRest DECIMAL(38, 18)
		   ,@amountPercent FLOAT
		   ,@amountCoin MONEY
		   ,@direction SMALLINT
		   ,@tokenId INT
		
		SET @direction = CASE WHEN @i=0 THEN 1 ELSE 0 END -- 1 - sell
		SET @tokenId = CASE WHEN @i=0 THEN @fromTokenId ELSE @toTokenId END
		SET @amountCoin = CASE WHEN @i=0 THEN @fromAmountCoin ELSE @toAmountCoin END

		SELECT @amountCoinRest = r.AmountCoinRest
			,@amountFiatRest = r.AmountFiatRest
			,@feeAmountFiatRest = r.FeeAmountFiatRest
		FROM dbo.v_ReserveSettlementV2_Rest r WITH (NOEXPAND)
		WHERE r.reserveId = @reserveId
				AND r.tokenId = @tokenId
				AND r.direction = @direction

		PRINT CONCAT('i: ',@i, ' dir: ', @direction, ' amountCoin: ', @amountCoin, ' acRest: ', @amountCoinRest)

		IF @amountCoin > 0
			AND @amountCoinRest > 0
		BEGIN
			IF @amountCoin >= @amountCoinRest
			BEGIN
				SET @settlementAmountCoin = @amountCoinRest;
				SET @settlementAmounFiat = @amountFiatRest;
				SET @settlementFeeAmount = @feeAmountFiatRest;
			END;
			ELSE
			BEGIN
				SET @amountPercent = CONVERT(FLOAT, @amountCoin) / @amountCoinRest;
				SET @settlementAmountCoin = @amountCoin;
				SET @settlementAmounFiat = @amountFiatRest * @amountPercent;
				SET @settlementFeeAmount = @feeAmountFiatRest * @amountPercent;
			END;

			SET @totalSettlementFeeAmount = @totalSettlementFeeAmount + @settlementFeeAmount

			IF @estimate = 0
			BEGIN
				INSERT INTO dbo.reservePoolSettlementV2 (reserveId, isIncome, date, documentTypeId, documentId, tokenId, amountCoin, amountFiat, feeAmountFiat, direction)
				VALUES
				(   @reserveId,
				    0,
				    GETDATE(),
				    @documentTypeId,
				    @documentId,
				    @tokenId,
				    @settlementAmountCoin,
				    @settlementAmounFiat,
				    @settlementFeeAmount,
				    @direction
				);
			END;
		END;
		SET @i = @i + 1;
    END;   

    SELECT 0.0 SettlementAmountCoin
       ,@totalSettlementFeeAmount FeeAmountFiat;
END;
GO

ALTER proc [dbo].[spGetBbCreditCustomers]
@customerID int
as

if @customerID in (195) --wattumOne
	select distinct c.id, 'user' = u.fname + ' ' + u.lname, 'customer' =c.name  from customerApp app 
		inner join customerNftDepositApps dApps on dApps.depositAppID = app.id 
		inner join customerNft n on n.id = dApps.nftID 
		inner join customerAppNft an on n.id = an.nftID 
		inner join customerNftLocation loc on loc.id = n.locationID 
		inner join customer c on c.id = an.customerID 
		inner join users u on c.masterUserID = u.id 
	where n.customerID = @customerID 
	order by 2
GO

ALTER proc [dbo].[spGetNFTLookup]
as
	select
		nft.id,
		nft.name, 
		'serviceAppID' = aF.id ,
		'serviceCustomerID' = aF.customerID, 
		'serviceAddress' = aF.bankID,
		'serviceCoinCode' = aF.bankName,
		'serviceNetwork' = aF.network,
		nft.serviceFee,
		nft.contractTokenID,
		'hostCustomerID' = nft.customerID,
		nft.grossFee,
		nft.grossWallet,
		nft.harvestData 
	from customerNft nft
		left join customerApp aF on nft.serviceAppID = af.id 
	where af.deleteDate is null
	--and harvestData is not null

	select 
		c.nftid,
		'customerAppID' = aC.id ,
		'customerCustomerID' = aC.customerID, 
		'customerAddress' = aC.bankID,
		'customerCoinCode' = aC.bankName,
		'customerNetwork' = aC.network,
		c.ownership
	from customerNft nft
		inner join customerAppNft c on nft.id = c.nftID 
		inner join customerApp aC on c.appID = aC.id 
	where ac.deleteDate is null
	and (nft.harvestData is not null or nft.tokenID = 0)

	select dApp.nftID,
		'depositAppID' = aD.id ,
		'depositCustomerID' = aD.customerID, 
		'depositAddress' = aD.bankID,
		'depositCoinCode' = aD.bankName,
		'depositNetwork' = aD.network
	from customerApp aD 
		inner join customerNftDepositApps dApp on dApp.depositAppID = aD.id
		inner join customerApp a on dapp.depositAppID = a.id 
		inner join customerNft nft on nft.id = dApp.nftID 
	where a.deleteDate is null
	and nft.harvestData is not null
GO

ALTER proc [dbo].[spGetNFTClients]
@customerID int
as
select distinct c.id, 'user' = u.fname + ' ' + u.lname, 'customer' =c.name, loc.name 'locationName', n.id 'nftID', n.name   
from customerApp app 
	inner join customerNftDepositApps dApps on app.id = dApps.depositAppID 
	inner join customerNft n on n.id = dApps.nftID 
	inner join customerAppNft an on n.id = an.nftID 
	inner join customerNftLocation loc on loc.id = n.locationID 
	inner join customer c on c.id = an.customerID 
	inner join users u on c.masterUserID = u.id 
where n.customerID = @customerID 
order by 2
GO

ALTER proc [dbo].[spGetNftInvoiceAddreessLookup]
@customerID int
as
		select distinct 
			c.id 'customerID', 
			addr.id 'addressID',
			addr.name 'adressName', 
			clientAcc.id 'clientAccID',
			clientApp.id 'clientAppID',
			clientApp.bankid 'clientBankID',
			clientApp.bankName 'clientBankName',
			clientApp.network, 
			clientApp.bbWallet,
			clientP.id 'clientProfileID'
		from customerApp app 
			inner join customerNftDepositApps dApps on app.id = dApps.depositAppID 
			inner join customerNft n on n.id = dApps.nftID 
			inner join customerNftAsset a on n.id = a.nftID 
			inner join customerAppNft an on n.id = an.nftID 
			inner join customer c on c.id = an.customerID 
			inner join customerApp clientAppPrep on clientAppPrep.id = an.appID 
			inner join customerApp clientApp on clientApp.bankID = clientAppPrep.bankID and clientApp.bankName != '' and clientApp.deleteDate is null and clientApp.archiveDate is null
			inner join destinationProfile p on p.customerID = @customerID and p.incomingWallet = clientApp.bankID 
			inner join customerAddress addr on addr.id = p.addressID 
			inner join customerAccount clientAcc on clientAcc.appGroupID = clientApp.groupID 
			left join destinationProfile clientP on clientP.customerID = c.id and clientP.name = 'Service Fee' and clientP.deleteDate is null
		where n.customerID = @customerID
GO

ALTER proc [dbo].[spGetNFTTags]
@depositCustomerID int = null,
@ownerCustomerID int = null
as

declare @nftIDs table (id int, locationID int)

if @depositCustomerID is not null
	insert into @nftIDs 
	select id, locationID from customerNft where customerid = @depositCustomerID 
else if @ownerCustomerID is not null
	insert into @nftIDs 
	select n.id, n.locationID  
	from customerNft n
		inner join customerAppNft app on n.id = app.nftID 
	where app.customerid = @ownerCustomerID 


select 
	t.id,
	t.tag,
	t.displayOrder,
	t.color,
	t.icon,
	t.dueDate,
	'count' = count( ta.tagID )
from nftTags t left join nftTag ta on t.id = ta.tagID 
where (t.customerID = @depositCustomerID or t.customerID = @ownerCustomerID)
group by t.id, t.tag,t.displayOrder,t.color,t.icon,t.dueDate
order by isnull(t.displayOrder,100000), t.tag 

select distinct a.brand 
from customerNftAsset a inner join @nftIDs n on n.id = a.nftID 
where isnull(brand,'') != '' 
order by brand

select distinct a.brand,a.name 
from customerNftAsset a inner join @nftIDs n on n.id = a.nftID 
where isnull(a.name,'') != '' 
order by name

select loc.id,loc.name 
from customerNftLocation loc  inner join @nftIDs n on loc.id = n.locationID 
order by name

--select distinct app.id, app.name from customerApp app inner join customerNft n on n.depositAppID = app.id order by app.name 
select distinct c.id, 'user' = u.fname + ' ' + u.lname, 'customer' =c.name, loc.name 'locationName', n.id 'nftID'  
from customerApp app 
	inner join customerNftDepositApps dApps on app.id = dApps.depositAppID 
	inner join customerNft n on n.id = dApps.nftID 
	inner join customerAppNft an on n.id = an.nftID 
	inner join customerNftLocation loc on loc.id = n.locationID 
	inner join customer c on c.id = an.customerID 
	inner join users u on c.masterUserID = u.id 
where n.customerID = @depositCustomerID 
order by 2
GO

ALTER   proc [dbo].[spGetNFTDistributionReport]
@fromDt datetime =null,
@toDt datetime =null,
@customerID int = null
as
	select nft.id, nft.name 'nft', c.name,  inc.createDate , inc.amountCoin 'incomeCoin', inc.amountFiat 'incomeFiat', tInc.id 'incTid',
		dist.amountCoin 'distCoin',dist.amountFiat 'distFiat', dist.transactionId 'distTid',
		tHosting.fromAmount 'hostingCoin', tHosting.fromAmountFiat 'hostingFiat',
		tService.fromAmount 'serviceCoin', tService.fromAmountFiat 'serviceFiat'
	from customerNft nft inner join nftIncome inc on nft.id = inc.tokenId 
		inner join nftIncomeDistribution dist on inc.id = dist.nftIncomeId 
		inner join customerApp app on app.id = dist.customerAppID 
		inner join customer c on c.id = app.customerID 
		left join transactions tDist on tDist.id = dist.transactionId 
		left join transactions tInc on tInc.type = 1 and tDist.txIDBB = tInc.txIDBB 
		left join transactions tHosting on tHosting.parentTransactionID = tInc.id and tHosting.notes like 'hosting%' and tHosting.confirmStatus != 3
		left join transactions tService on tService.parentTransactionID = tInc.id and tService.notes like 'service%' and tService.confirmStatus != 3
	where (@fromDt is null or dist.createDate >= @fromDt)
	and (@toDt is null or dist.createDate <= @toDt)
	and (@customerID is null or c.ID = @customerID)
	order by inc.createDate 
GO

ALTER proc [dbo].[spSaveInvoiceLine]
@id int,
@invoiceID int,
@description nvarchar(500) = null,
@qty int = null,
@note nvarchar(500) = null,
@amountFiat money = null,
@groupName nvarchar(100) = null,
@startDate datetime = null, 
@endDate datetime = null, 
@indexValue decimal(12,2) = null,
@indexValue2 decimal(20,4) = null,
@indexValue3 decimal(20,4) = null,
@indexValue4 decimal(20,4) = null
as

if @invoiceID < 0
	delete from payoutInvoiceItem where id = @id
else if @id <= 0
begin
	insert into payoutInvoiceItem (
		invoiceID,
		description,
		qty,
		note,
		amountFiat,
		groupName,
		startDate,
		endDate,
		indexValue,
		indexValue2,
		indexValue3,
		indexValue4)
	select @invoiceID,
		@description,
		@qty,
		@note,
		@amountFiat,
		@groupName,
		@startDate,
		@endDate,
		@indexValue,
		@indexValue2,
		@indexValue3,
		@indexValue4
		
	select id = SCOPE_IDENTITY() 
end
else
	update payoutInvoiceItem set
		description = @description,
		qty = @qty,
		note = @note,
		amountFiat = @amountFiat  
	where id = @id

select 'id' = @id
GO

ALTER proc [dbo].[spGetPandL]
	@customerId int,
	@walletAddress nvarchar(max),
	@fromDt datetime,
	@toDt datetime,
	@breakdown tinyint = null
as
declare @groupIDs table (id int primary key)
declare @groupIDsFwd table (id int)
declare @groupIDsNft table (id int primary key)
declare @withdrawPlofiles table (id int)
declare @raw table (dt datetime, groupID int, type int, amountFiat money, coinAmount decimal(38,18), tID int primary key)
declare @raw2 table (dt datetime, groupID int, rate decimal(38,18))
declare @output table (id int primary key, dt datetime, pname nvarchar(100),aname nvarchar(100),amount money,pid int,aID int,catID int,cat nvarchar(100),expense int)

drop table if exists #groupIDs
drop table if exists #raw2

create table #raw2 (dt datetime, groupID int, rate decimal(18,6))
create table #groupIDs  (id int, dt datetime, rate decimal(18,6))

--select  @customerID= 364,
--@walletAddress= '0x43Dba550146AAEBBc7Ab85E43C9f4f566FF0E367,0x7533d7AfdBbB17b3D947c0e6Edfc1a4FFdb46Ee5,0xa9c3D40abC80A235C13dEd4d20EffB9dfa872D5b,0xbD14E885A7b9EAAfED2B83c430D5ae30e3203C32,1Jee7hoPVtU6gd1nwKa7MP715qfEQhpKS7,0x4d2D0aE7C47D92265735C7285c96fe8F4981552c,0xDdFe45Eb4C528894A43f46155DFa164728e5abcD,0x4625F2253f8af7d37Ae669aEE9DF45f19397d8D2,0xD8f42c016766bDfDb01813E7C4EC52F2E3424F21,0x4fE65DFC19895CCb3D8c46307e71AbC720c94292,0x0C0515d9aaAa593aD2F14DD6Cb09564112f0512b,0xfd54d27A510515163AAC579aEC4085854A21e063,Lb2n3scJmCQx4Wqa87tD3JTWg7DsrLWtDE,0xbAe4975576746bf1886210Ab077009128480a96C,kaspa:qzt388mx5y2s8ax32l2erse2a82mx4xn4p477kj760a94d89f8jkxzq6x79pq,kaspa:qr46u3z4turqxnthdqzwgudnl3fl4fnjmmn796j9zw0dxad5amqrvu5untn86,BBBTsb4KdB86Gys7K7yMGFm4rfuYQTbXzT,LQ2bLQpygKj8Enfb33RZM3Kfgs4qiadXSF,DQbPyT2bn13pv8NW9gZzAGxPjJS9Kmgkyy,0x9431bB02912C57CEe653464B55A6E02317eAfB4c,D78Xw2HzDHtsTk3rrhdWSN9UkGqJqhcGfx,DU41uAPimt5xc4LbqquDrVfv7cWsGwgE7U,0xA0e1e9a99C7a32f232726e71DF09D17DEF016f5a,0x5a7dD83EE1470516a3Cceae51Fa53F703A1bA791,0xCF3716d8B8Dc3A01149D85FB0Fc4fa0EfaFd5045,0x8275b2D1C8a27660E91E846d83cd7999E57ab316,0xFDC7107b206aAa82fbCA88DCcE14932c956E0aC9,bc1q9hvnwv3fn79vyxf65dxdsanw8wcz4eg746xpt5,0x96f6FF7f27EBf52e64Fb80954e93ABEF17042F87,0xa6B498aAE019149549a8333612a6a7fF3a1796cE,0xa8BE761082e6c28ee1362b4a5c2dA315ac4A5c70,15aYF4beK4GmvqhCB4fWwbV93Jo2HkrXwL,0xB4e24C8f69ed0E7aEADb001Eca1E0eD26a1EB0E0,0x5Bf53f2c854f0759F178505e4A403A067246B13f,0x1d1c380E41799f26b74Ef3bde8f865a9F12d23a0,kaspa:qp0faakj4zdtf5qdqxz4dn8vdguqa8xn2sjxukdsdm8ezyuy0m2f2ps9f9sak,ltc1qtqnzslath9yxlqxy6nd9l7r0a2apyh7kwnnuy9,0xcf5f6A8fC2293840C36d4D3fe8EC36bf51e10175,kaspa:qqpgj47qx6vw779mmjew3hhvt5t32seju9hlw9ff8lhqk6z4gzc37t5nultjp,LeRq64i79TKcj2ENpvZXBG1UmyUSv8r1SG,0xd3b851f93112203A1429fb47C79dB6A477E3C6D1,0xcf5f6A8fC2293840C36d4D3fe8EC36bf51e10175,0x52e97c54D36c9AC227a6d3977aEDC1e7f2FBfb5D,0xCA45c463511e6eA5f37B7C9cc26B44E68f34cf20,0xcf5f6A8fC2293840C36d4D3fe8EC36bf51e10175,0x285488903A5e33a39253CB5Eec3d8DD7452a6dfd,0x285488903A5e33a39253CB5Eec3d8DD7452a6dfd,0x285488903A5e33a39253CB5Eec3d8DD7452a6dfd,0x3D83D621965f49B0eF065fEE588F3DC948eede5e,0x4dF71342d67CAe207F66D67cF0dc2DDF547bbEef,0xbb75B5BfcC42C04E8Ab6ad81Fe8F6c1140d02574,0xfec2eA95e3c2ED89B3B6Bf0B7b00B47394adde1A,0xf9331890370A832E0DF296A13fC6B959fcd184F7,0xEcc4067Ca1a13477044374aD545eD15bD953fb40,0x81Eb37Cc897dfB0EF584E52783895b1A7D8C8150,0xEcc4067Ca1a13477044374aD545eD15bD953fb40,DEqakD8p6EWRqtweg3i8zj5LwYgv5v1ScG,0x7D54166d311df846c89746c851E1F07C5bf61233,0xc8718cE33C5824DbEC615150463d0815D2d8691a,0x159a212661e7565032ECfA3311620Fd1E2D33B88,0x159a212661e7565032ECfA3311620Fd1E2D33B88,0x7F2871d01E417512ee19E2bF71E673Bbd11d391e,0x6D9BEd133Ebbf1b80ddd177f710859ECd8202e25,0x03B5355ED5a0C590fb88b925e221070f40E57944,0xA160880264ECcf12A930e0e2F7d647C9d3edd5Ef,0xEACa596dC6791A3A1c533582b3262Fa0E6204D53,0x036DBf0b4E4e6366D0Bce1F34bCE737Be78b6659,0xfc150839FF89D6E75708242Fc582419ad739bd19,0xc5F1d0698cea73652De1A51CAd0bB228612D4736,0xd50791Fc270cE1fDf7B41128c841B7E236248f79,0xBFCF44d9B82e0E581F458343862077724526ff88,0x0E47507c8AC406c85d7e0233d378533966376ba7,0x0E47507c8AC406c85d7e0233d378533966376ba7,0x0E47507c8AC406c85d7e0233d378533966376ba7,0x9c4a28998AF4A7d4ad74741b3D63b4a6211788F8,0x6Fd8589A47C153e974568AEE37094D68035BFB8d,0x00aE80949eC4DbB6B0f1155Ac9311A5c089A1F60,0xaD20891DC3d125Ba39F9d5146908260A40265DE2,0x9F878dd40167E7FF8AA8fba90D5AF75DCCBE43B3,0xFFa24EAc0aF2b34288CFfBB4540627364BdFe730,0x4e4c64e64788aef8a5538a1516d91305ab27cB06,0xA76a96F345CA7BAba07001d51ac4E86430a28121,0xF9047c59f498d5aAfF8C12c494F6636A7a8777ae,128Nqb7bV7pjMCpsigsBUMSLL2GmVH1eud,0xa41d71dE11c10ce884577110D0A52B4E2EC64111,0x867fF50464C67a266A2d535e6D2D476c54918E1F,0x931D970FeCFd9F80C6A0FBf8b50eC013080fC729,0x2BCEfE7A3156C7cb8BBE01de4557762E131c5c9f,0x6C897a09D6A9789E1E19e215F401Fbdb15C5E0e1,0xaE65Eb4389c0f4DB5ff4c3b5518F9582e0F979eb,0xC54e8386190285812Ce19a421A60DC38Cb6D0920,0x47b125A25801E33eC11a1BBF73396CfA4227E00E,0x32798aEaFA2408B9fa9Ee254F1b3C22Ed0722106,0x03923E265f7619ca19a345D29E60f85F025398a5,DU1LguDVhz4dGEafKfz6uZPWwFPRXj5FN8,LbTK1VGMmzLJBknAveVT2UE5T6eWJnTzWV,0x4C65DD3166247AB4f49601788a75E5b4146F3798,0x4C65DD3166247AB4f49601788a75E5b4146F3798,DGZe5bCL1RnDsSfQbjRtgCx2iTpoG5NaVH,DTmqPoZ1s6Sr8s2vEyoy7Ub8nSNVU7vRCG,ltc1q2neg36746m5a4497kjw4a6kafmar3mrlmp5w4w,0x9fb14bd06f2Dee9514d2B3F2821313643e53c09b,0x55ccF8c31EFbFab6ef4f4728f9D1bdd361e9772F,0x3717e8355b5e4cb83084Ab854eCd2F38B3936944,0x6Fd8589A47C153e974568AEE37094D68035BFB8d,0x76Bd8d1Cc10c1c0a3ca26876bacaeAda1Fc085CA,0x4073993912c725728f84767B71FD132845Fb015a,0x1d52CB7A974b7FaF185F4e9757880A63B618C918,0xe45efa11D647fD7a53cFfeEE215Ac64675B6E24F,0x1766C43EE354e9dE1890E0b8c6C8D15A4630Da79,1K3QBd1r5qYnQbbuYeFWRTEi9Nr2nreVAf,1Fq1GHeTX6KfSszdkrkHLAaAXvSdhLRPZV,bc1q9h3ymqrlavqd48clw49evevf92kyqkth05u52z,0x58A783a85C9750D0c3bC3Ed2686B37fa07Ebd831,0x91F62576fC6d74154C70185c73622A4541520018,0xbF1523Ac88F71048398E3405B53e112f1B3A9Efa,1KRuNM4timBbh7b4igH5qTk7rxyQGiuvpv,0x63A0e27C7b9A0A0Dd06c4c7D3B56005E6112D526,0x2f2A4e18F113a1D3BECcfA6140ba3449Bd4CB5E4,0x2f2A4e18F113a1D3BECcfA6140ba3449Bd4CB5E4,0x2f2A4e18F113a1D3BECcfA6140ba3449Bd4CB5E4',
--@fromDt= '01/01/2024',@toDt= '12/31/2024'

insert into @groupIDs
select groupID 
from vCustomerApp app inner join (select distinct value from string_split(@walletAddress,',')) as w on app.bankID = w.value 
where app.customerid = @customerID and app.network != ''

insert into @groupIDsNft
select groupID 
from vCustomerApp app
where app.customerid = @customerID and lockedType in (3,4,5)
and groupID not in (select id from @groupIDs)

insert into @withdrawPlofiles
select id
from destinationProfile 
where customerID = @customerID 
and profileType = 5 --withdraw
	--or destinationWalletOriginID > 2)--other exchanges count as withdraw transfer


insert into @raw 
select t.createDate,t.toGroupID, 1,t.toAmountFiat,t.toamount, t.id  
from transactions t
where t.customerID = @customerId
and (t.type in (1) and t.toGroupID in (select id from @groupIDs)
	or (t.type in (9) and t.toGroupID in (select id from @groupIDs) and t.fromGroupID in (select id from @groupIDsNft))
	)
and t.createDate >= @fromDt 
and t.createDate < dateadd(day,1,@toDt) 

insert #raw2
select cast(dt as date), groupID, sum(amountFiat) / sum(coinAmount)
from @raw as out 
where type = 1
group by cast(dt as date), groupID 

/***********************************************************************************************************************************************/
;with cte as
(
	select TOP 500 ROW_NUMBER() OVER(ORDER BY object_id) rn,  dateadd(day,ROW_NUMBER() OVER(ORDER BY object_id)-1,@fromDt) dt
	FROM sys.objects
)
, CRS AS
(
	select groupID id, dt
	from vCustomerApp app inner join (select distinct value from string_split(@walletAddress,',')) as w on app.bankID = w.value 
	cross join CTE
	where app.customerid = @customerID and app.network != '' and dt <= @toDt
)
insert into #groupIDs (id, dt, rate)
select t.id, t.dt, r2.rate
from CRS t left join #raw2 r2 on t.id = r2.groupID and t.dt = r2.dt
order by id, t.dt

/***************************************************************************************************************************************************/
--select * from @groupIDs
--select * from @groupIDsNft
--select * from @withdrawPlofiles
--select * from @raw 
--select * from #raw2 order by groupID
--select * from #groupIDs     (44286 rows affected)

insert @raw2 (dt, groupID, rate)
select  t.dt, t.id
,CASE WHEN T.rate IS NULL THEN (select top 1 rate from #raw2 where #raw2.groupID = t.id and t.dt > #raw2.dt and t.rate IS NULL order by id, dt desc) 
	ELSE T.rate END
from #groupIDs t left join #raw2 r2 on t.id = r2.groupID and t.dt = r2.dt
order by t.id, t.dt
/*
declare @RC table (id int IDENTITY PRIMARY KEY, RowsCount int, dt datetime, groupID VARCHAR(MAX))
declare @dt datetime 
select @dt = @fromDt
while @dt <= @toDt 
begin
	insert into @raw2 
	select @dt, ids.id, 
		(select top 1 rate from @raw2 where groupID = ids.id and dt < @dt order by dt desc)
	from @groupIDs as ids
	where not exists(select 1 from @raw2 where groupID = ids.id and dt = @dt) 

	--insert @RC
	--select @@ROWCOUNT,@dt, string_agg(cast(ids.id as varchar(9)), ',')
	--from @groupIDs as ids
	--where not exists(select 1 from @raw2 where groupID = ids.id and dt = @dt) 

	select @dt = dateadd(day,1,@dt)

end
*/
--select * from @RC

--select * from @raw2 order by groupID, DT

insert into @raw 
select t.createDate,t.fromGroupID,3,t.fromAmount * rate-t.toAmountFiat,null, t.id  
from transactions t left join @raw2 as out on cast(t.createdate as date) = out.dt and t.fromGroupID = out.groupID 
where t.customerID = @customerId
and t.type = 9 and t.fromGroupID in (select id from @groupIDs)
and t.createDate >= @fromDt 
and t.createDate < dateadd(day,1,@toDt) 
and t.confirmStatus in (-2,-1,1,2)
and t.fromAmount * rate-t.toAmountFiat > 0



insert into @raw 
select t.createDate,t.fromGroupID,case when wp.id is null then 2 else 4 end,t.fromAmountFiat,fromAmount, t.id  
from transactions t left join @raw2 as out on cast(t.createdate as date) = out.dt and t.fromGroupID = out.groupID 
	left join @withdrawPlofiles as wp on wp.id = t.destinationProfileID 
where t.customerID = @customerId
and (t.type in (2,3,5,6,7,10) and t.fromGroupID in (select id from @groupIDs))
and t.createDate >= @fromDt 
and t.createDate < dateadd(day,1,@toDt) 
and t.confirmStatus in (-2,-1,1,2)


insert into @output 
select 
	t.id,
	cast(t.createDate as date),
	'pname' = case when out.type=3 then 'Swap' when t.type in (2,3) then 'Fees' when t.type in (10) then 'Gas' when t.type = 9 then 'Transfer ' + acc.name else p.name end,
	'aname' = case when out.type=3 then '' when cat.name is null then '' when t.type in (2,3,10) then '' when t.type = 9 then 'Transfer ' + acc.name else a.name end,
	'amount' = out.amountFiat ,
	'pid' = isnull(case when out.type=3 then 0 when cat.id is not null then 0 when t.type in (2,3,10) then 0 else p.id end,0),
	'aID' = isnull(case when out.type=3 then 0 when cat.id is not null then 0 when t.type in (2,3,10) then 0 else a.id end,0),
	'catID' = isnull(cat.id,case when out.type = 1 then -1 else -2 end),
	'cat' = case when out.type =4 and t.type != 10 then isnull(cat.name,case when t.type in (2,3) then 'Fees' when t.type in (10) then 'Gas' else isnull(a.name,'uncategorized') end)
				when out.type=3 then 'Swap Adjustment'
				when grF.id is not null then isnull(cat.name,case when t.type in (2,3) then 'Fees' when t.type in (10) then 'Gas' else isnull(a.name,'uncategorized') end) 
				else isnull(cat.name, case when t.type=9 and acc.name is not null then acc.name else '_uncategorized ' + t.fromCoinCode + ' (' + isnull(right(isnull(t.fromwallet,t.fromWalletBB),4),'...') + ')' end) 
			end,  
	'expense' = case when out.type =4 and t.type != 10 then 2 when out.type != 1 then 1 else 0 end
from transactions t 
	inner join @raw out on t.id = out.tID 
	left join destinationProfile p on p.id = t.destinationProfileID 
	left join customerAddress a on a.id = p.addressID 
	left join customerAddressCategory cat on cat.id = a.categoryID
	left join customerAccount acc on acc.appGroupID = t.fromGroupID and acc.deleteDate is null 
	left join @groupIDs grF on t.fromGroupID = grF.id
where t.customerID = @customerId
	and confirmStatus in (-2,-1,1,2)
	and (	
			(t.type in (1) and t.toGroupID in (select id from @groupIDs)) 
			or (t.type in (9) and t.toGroupID in (select id from @groupIDs) and t.fromGroupID in (select id from @groupIDsNft)) 
			or (t.type in (2,3,10,5,6,7,9) and t.fromGroupID in (select id from @groupIDs) ) 
		)
	and t.createDate >= @fromDt 
	and t.createDate < dateadd(day,1,@toDt) 

if isnull(@breakdown,0) = 0
begin
	select 
		cat, 'amount'=sum(amount), catID
	from @output
	where expense = 0
	group by cat,catID, cat
	order by 1

	select 
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 1
	group by cat,pid,aid,catid
	order by 1

	select 
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 2
	group by cat,pid,aid,catid
	order by 1

	select 
		pname, aname, 'amount' = sum(amount), pid, aID, catID, cat, expense
	from @output 
	group by pname,aname,pid,aid,catid,cat,expense 
end
else if @breakdown = 1 --monthly
begin
	select 
		year(dt) 'y', month(dt) 'm',
		cat, 'amount'=sum(amount), catID
	from @output
	where expense = 0
	group by cat,catID, cat, year(dt), month(dt)
	order by 1	

	select 
		year(dt) 'y', month(dt) 'm',
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 1
	group by cat,pid,aid,catid, year(dt), month(dt)
	order by 1

	select 
		year(dt) 'y', month(dt) 'm',
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 2
	group by cat,pid,aid,catid, year(dt), month(dt)
	order by 1

	select 
		year(dt) 'y', month(dt) 'm',
		pname, aname, 'amount' = sum(amount), pid, aID, catID, cat, expense
	from @output 
	group by pname,aname,pid,aid,catid,cat,expense, year(dt), month(dt)
end
else if @breakdown = 2 --quaterly
begin
	select 
		year(dt) 'y', datepart(QUARTER,dt) 'm',
		cat, 'amount'=sum(amount), catID
	from @output
	where expense = 0
	group by cat,catID, cat, year(dt), datepart(QUARTER,dt)
	order by 1	

	select 
		year(dt) 'y', datepart(QUARTER,dt) 'm',
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 1
	group by cat,pid,aid,catid, year(dt), datepart(QUARTER,dt)
	order by 1

	select 
		year(dt) 'y', datepart(QUARTER,dt) 'm',
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 2
	group by cat,pid,aid,catid, year(dt), datepart(QUARTER,dt)
	order by 1

	select 
		year(dt) 'y', datepart(QUARTER,dt) 'm',
		pname, aname, 'amount' = sum(amount), pid, aID, catID, cat, expense
	from @output 
	group by pname,aname,pid,aid,catid,cat,expense, year(dt), datepart(QUARTER,dt)
end
else if @breakdown = 3 --daily
begin
	select 
		month(dt) 'y', day(dt) 'm',
		cat, 'amount'=sum(amount), catID
	from @output
	where expense = 0
	group by cat,catID, cat, month(dt), day(dt)
	order by 1	

	select 
		month(dt) 'y', day(dt) 'm',
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 1
	group by cat,pid,aid,catid, month(dt), day(dt)
	order by 1

	select 
		month(dt) 'y', day(dt) 'm',
		cat, 'amount'=sum(amount), pid, aid, catid
	from @output 
	where expense = 2
	group by cat,pid,aid,catid, month(dt), day(dt)
	order by 1

	select 
		month(dt) 'y', day(dt) 'm',
		pname, aname, 'amount' = sum(amount), pid, aID, catID, cat, expense
	from @output 
	group by pname,aname,pid,aid,catid,cat,expense, month(dt), day(dt)
end
else if @breakdown = 100 -- no breakdown output flat data
begin
	select 
		'year' = year(t.createDate),
		'month' = month(t.createDate),
		'day' = day(t.createDate),
		'date' = cast(t.createdate as date),
		'time' = cast(t.createDate as time),
		pname,
		aname,
		'amouuntFiat' = out.amount,
		cat,
		'type' = case when expense = 0 then 'income' when expense = 1 then 'expense' else 'withdraw' end,
		'transactionID' = t.id,
		'fromWallet' = t.fromWallet,
		'toWallet' = t.toWallet, 
		'fromCoin' = t.fromCoinCode, 
		'fromCoinAmount' = t.fromAmount,
		'toCoin' = t.toCoinCode, 
		'toCoinAmount' = t.toAmount,
		'txID' = case 
					when tInc.id is not null then tInc.txID 
					when isnull(t.txID,'') != isnull(t.txIDBB,'') then t.txID 
				end,
		'txIDbb' = t.txIDBB,
		'reserveWallet' = reserveDetail.fromWallet,
		'reserveTx' = reserveDetail.txID 
	from @output out 
		inner join transactions t on out.id = t.id
		left join reserveTransactions reserveDetail on reserveDetail.parentTransactionID = t.id and reserveDetail.coinCode = t.fromCoinCode and reserveDetail.confirmStatus = 2
		left join transactions tDist with (nolock) on tDist.txIDBB = t.txIDBB and tDist.type in (5,6)
		left join nftIncomeDistribution d with (nolock) on d.transactionId = tDist.id
		left join nftIncome a with (nolock) on a.id = d.nftIncomeId 
		left join transactions tInc with (nolock) on tInc.id = a.transactionId 
end
GO

create or ALTER proc [dbo].[spSaveAddressCategories]
@id int,
@customerID int,
@name nvarchar(50)
as

if @id<=0
begin
	insert into customerAddressCategory (customerID,typeID,name) select @customerID,1,@name 

	select @id = SCOPE_IDENTITY()
end
else if @name = ''
begin
	update customerAddress set categoryID = null where customerID = @customerID and categoryID = @id
	delete from customerAddressCategory where id = @id 
end
else
	update customerAddressCategory set name = @name where id = @id 

select 'id' = @id 
GO

create or alter proc spSaveCustomerNftPendingBalance
@nftID int,
@coinCode nvarchar(20),
@balance decimal(38, 18)
as

declare @id int
select @id = id from customerNftPendingBalance where nftID = @nftID and coinCode = @coinCode 

if @id > 0
	update customerNftPendingBalance set balance = @balance, updateDate = getdate() where nftID = @nftID and coinCode = @coinCode
else
begin
	insert into customerNftPendingBalance (nftID,coinCode,updateDate,balance)
	select @nftID,@coinCode,getdate(),@balance 

	select @id = SCOPE_IDENTITY()
end
select 'id'=@id
GO

create or ALTER proc [dbo].[spGetReportNftPerformance]
	@customerID int,
	@nftID int,
	@startDate datetime ,
	@endDate datetime 
as

select a.id
	,'location' = l.name
	,a.address
	,a.ipAddress
	,a.macAddress
	,a.serialNumber 
	,a.brand
	,a.name
	,a.output
	,a.[power]
	,'hashrate avg' = avg(isnull(cast(hourHashrate as decimal(38,7)),0) / 1000000000000) 
	,'efficiency %' = cast( avg(isnull(cast(hourHashrate as decimal(38,7)),0) / 1000000000000) / a.output * 100 as numeric(4,1))
	,'wattage avg' = a.[power] * avg(isnull(cast(hourHashrate as decimal(38,7)),0) / 1000000000000) / a.output
from customerNft n 
	inner join customerNftLocation l on l.id = n.locationID 
	inner join customerNftAsset a on n.id = a.nftID 
	inner join nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) on a.id = w.assetID 
where n.id = @nftID 
and n.customerID = @customerID 
and w.stamp >= @startDate 
and w.stamp < @endDate 
group by a.id
	,l.name
	,a.address
	,a.ipAddress
	,a.macAddress
	,a.serialNumber 
	,a.brand
	,a.name
	,a.output
	,a.[power]
GO

create or alter proc spSaveFiatCheckLastID
@id int 
as
update config set fiatCheckLastID = @id
GO

create or ALTER function [dbo].[ftIsBalanceGood]
(
	@appID int = null,
	@customerID int = null,
	@address nvarchar(100) = null,
	@coinCode nvarchar(50) = null
)
returns @balance TABLE(
	customerID int,
	id int,
	appID int,
	accountID int,
	updateDate datetime,
	blockchainBalance decimal(38,18),
	dbBalance decimal(38,18),
	dbPending decimal(38,18),
	lastTxID int,
	lastBlockNumber bigint,
	isGood bit,
	bankID nvarchar(100),
	bbWallet nvarchar(100),
	bankname nvarchar(50),
	providerId int,
	providerData nvarchar(512)
	)
AS
begin
	if @appID is null and isnull(@address,'')<>'' and isnull(@coinCode,'')<>'' and @customerID is not null
		select @appID = id from customerApp where bankid=@address and bankName = @coinCode and customerID=@customerID

	insert into @balance
	select a.customerID, t.id,t.appID,t.accountID,t.updateDate,t.blockchainBalance,t.dbBalance,t.dbPending,t.lastTxID,t.lastBlockNumber,t.isGood , a.bankID, a.bbWallet, a.bankname, a.providerId, a.providerData
	from customerWalletBalanceTracking t with (nolock)
	inner join (select appID, max(id) maxid from customerWalletBalanceTracking group by appID) m on t.id=m.maxid 
	inner join customerApp a on t.appID = a.id 
	inner join customer c on a.customerID = c.id
	where (@appID is null or a.id=@appID) and c.deleteDate is null and a.deleteDate is null

	return
end
go

create or alter proc spCheckBalanceIsGood
	@badOnly bit = 0, -- set 1 to get issues only
	@appID int = null, -- send appID or all other parameters to get just one customerApp row
	@customerID int = null,
	@address nvarchar(100) = null,
	@coinCode nvarchar(50) = null
AS
	select * 
	from ftIsBalanceGood(@appID,@customerID,@address,@coinCode)
	where @badOnly =0 or isGood =0
	order by customerID, appID 
GO

create or ALTER PROCEDURE [dbo].[spConfirmConsolidationTransactionV2] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY
	   ,@tokenId INT
	   ,@direction SMALLINT
	   ,@splitAmount INT
	   ,@toWalletId INT;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
	   ,@toWalletId = ct.toWalletId
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	IF @ctConfirmStatus = 2 OR @ctConfirmStatus = 3
	BEGIN
		RETURN 0
    END


    SELECT @feeAmountFiat = ISNULL(SUM(-amount), 0)
    FROM dbo.transactionFees
    WHERE transactionID = @transactionID;

    UPDATE ct
    SET ct.confirmStatus = CASE WHEN tx.confirmStatus = 2 THEN 2 ELSE 3 END
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       --,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2 AND @toWalletId > 0
    BEGIN
		DELETE FROM dbo.reservePoolSettlementV2 WHERE documentTypeId = 1 AND documentId = @id

        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

		SELECT @direction = CASE
					WHEN etTo.coinCode = 'USDC' THEN
							1 --sell
						ELSE
							0 --buy
					END,
				@tokenId = CASE
					WHEN etTo.coinCode = 'USDC' THEN
						etFrom.id
					ELSE
						etTo.id
					END,
				--if no conversion, add half of amount to buy and sell
				@splitAmount = CASE WHEN etTo.id = etFrom.id THEN 2 ELSE 1 END
		FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN dbo.customerReserveWallet crwFrom ON crwFrom.id = ct.fromWalletId
			INNER JOIN dbo.etherToken etFrom ON etFrom.coinCode = crwFrom.coinCode AND etFrom.network = crwFrom.network
			INNER JOIN dbo.customerReserveWallet crwTo ON crwTo.id = ct.toWalletId
			INNER JOIN dbo.etherToken etTo ON etTo.coinCode = crwTo.coinCode AND etTo.network = crwTo.network
		WHERE ct.id = @id;

		INSERT INTO dbo.reservePoolSettlementV2
		(
		    reserveId,
		    isIncome,
		    date,
		    documentTypeId,
		    documentId,
		    tokenId,
		    amountCoin,
		    amountFiat,
		    feeAmountFiat,
		    direction --buy (USDC->XXX) - 0, sell - 1 (XXX->USDC)
		)
		SELECT ct.reserveId
		    ,1
		    ,GETDATE()
		    ,1
		    ,@id
		    ,@tokenId
		    ,CASE WHEN @direction = 0 THEN tx.toAmount ELSE tx.fromAmount END
		    ,tx.toAmountFiat
		    ,@feeAmountFiat / CONVERT(FLOAT, @splitAmount)
		    ,ABS(@direction - r.v)
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN (SELECT 0 AS v UNION ALL SELECT 1) r ON 1 = 1
        WHERE ct.id = @id
		--if we have @splitAmount = 2, add 2 lines
		AND (r.v < @splitAmount)

    END;
END;
GO

create or ALTER PROCEDURE [dbo].[spSaveConsolidationTransaction] @id INTEGER = 0
   ,@transactionId INT = DEFAULT
   ,@reserveId INT = DEFAULT
   ,@txid NVARCHAR(300) = DEFAULT
   ,@fromCoinCode nvarchar(10) = DEFAULT
   ,@fromWallet NVARCHAR(64) = DEFAULT
   ,@fromWalletId INT = DEFAULT
   ,@toCoinCode NVARCHAR(10) = DEFAULT
   ,@toWallet NVARCHAR(64) = DEFAULT
   ,@toWalletId INT = DEFAULT
   ,@network NVARCHAR(20) = DEFAULT
   ,@amount DECIMAL(38, 18) = DEFAULT
   ,@finishDate DATETIME = DEFAULT
   ,@customerReserveRuleId INT = DEFAULT
   ,@customerId INT = DEFAULT
   ,@transferReason INT = DEFAULT
   ,@confirmStatus INT = DEFAULT
   ,@toAmountCoin decimal(38, 18) = 0
   ,@destinationProfileId INT = DEFAULT
AS

BEGIN

	IF @id <= 0
	BEGIN
		INSERT INTO dbo.consolidationTransaction (transactionId, reserveId, txid, fromCoinCode, fromWallet, fromWalletId, toCoinCode, toWallet, toWalletId, network, amount, createDate, finishDate, customerReserveRuleId, customerId, feeAmountFiat, confirmDate, transferReason, confirmStatus, toAmountCoin, destinationProfileId)
		VALUES (@transactionId, @reserveId, @txid, @fromCoinCode, @fromWallet, @fromWalletId, @toCoinCode, @toWallet, @toWalletId, @network, @amount, GETDATE(), NULL, @customerReserveRuleId, @customerId, 0, GETDATE(), @transferReason, @confirmStatus, @toAmountCoin, @destinationProfileId);

		SELECT @id = SCOPE_IDENTITY();
	END;
	ELSE
	BEGIN
		UPDATE dbo.consolidationTransaction
		SET txid = ISNULL(@txid, txid)
		   ,finishDate = ISNULL(@finishDate, finishDate)
		   ,confirmStatus = ISNULL(@confirmStatus, confirmStatus)
		   ,confirmDate = GETDATE()
		WHERE id = @id;
	END;

	SELECT @id Id

END
GO

ALTER proc [dbo].[spDeleteTransaction]
@id int
as
if exists(select 1 from transactions where id = @id 
			and not exists(select 1 from transactionDetails where transactionid = @id and signStatus = 10)
			and (
				(createDate > getdate() and confirmStatus = 1)  --schedule
				or confirmStatus in (-1,-2) --waiting approval
				or (confirmStatus = 1 and createBy is null and fromAmount = -100) --auto forward transactions
				)
		)
begin
	delete from customerAccountBalance where transactionID = @id
	delete from reserveTransactions where parentTransactionID = @id
	delete from consolidationTransaction where transactionid = @id
	delete from transactionsApproval where transactionID = @id
	delete from transactionsRecovery where transactionID = @id
	delete from transactionDetails where transactionID = @id
	delete from transactions where id = @id
end
else if exists(select 1 from transactionDetails where transactionid = @id and signStatus = 10)
	RAISERROR (N'Transaction was signed and cannot be removed', 16, 1)
else
	RAISERROR (N'Transaction cannot be removed', 16, 1)
GO

create or ALTER proc [dbo].[spGetSpreadBook]
AS
BEGIN
	--new income
	select b.coinCode,b.exchangeAccountID,'themeID' = min(b.themeID), 'coinAmount' = sum(b.coinAmount), reserveID
	from spreadBook b inner join etherToken t on 'bb' + b.coinCode = t.coinCode  
	where b.entryType >0
	group by b.coinCode, b.exchangeAccountID, reserveID

	--in progress
	select s.*, b.taskID AS mintTaskId
	from spreadBook s 
	LEFT JOIN dbo.bbCoinBook b ON b.id = s.bbBookId
	where s.entryType = 2 and s.currentStatus not in (2,3)

	--pending spread that is not taken yet and only needed for reserve handler
	select b.coinCode,b.exchangeAccountID,'themeID' = min(b.themeID), 'coinAmount' = sum(b.coinAmount), reserveID
	from spreadBook b inner join etherToken t on 'bb' + b.coinCode = t.coinCode  
	INNER JOIN dbo.transactions tr ON tr.id = b.transactionID
	where b.entryType = 0 AND tr.confirmStatus <> 3
	group by b.coinCode, b.exchangeAccountID, reserveID
END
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
			,a.[exchangeID]
			,a.[apiKey]
			,a.[secretKeyID]
			,a.[signerKeyID]
			,a.[bankID]
			,'bankName' = case when a.bankName is null and a.exchangeID is null then 'USDC' else a.[bankName] end
			,a.network
			,a.[plaidID]
			,a.cardExternalID 
			,a.wyreUserID 
			,a.[proxyID]
			,a.[createDate]
			,a.[deleteDate]
			,a.[updateDate]
			,a.[updateBy]
			,a.[locked]
			,a.[lockedType]
			,a.autoReplinish 
			,a.autoReplinishMinTrigger
			,a.autoReplinishAmount
			,a.archiveDate 
		
			,a.investTypeID
			,a.investAccountID
			,a.investAccessKey
			,a.investSecretKeyID
			,a.investUsername
			,a.investPassword

			,a.multisig
			,a.useIntermediate
			,a.clearGas
			,a.tag
			,a.bbWallet
			,a.bbSecretKeyID
			,a.secretKeyExposedDate
			,a.secretKeyExposedBy
			,t.bbCoinCode
			,a.coldStorageID
			,isnull(t2.isCredit,0) isCredit
			,a.providerId
			,a.providerData
			,a.coldStorageData
			,a.coldStorageApproveBy
			,a.approveDate 
			,a.gasReplenishAppGroupID 
			,'gasReplenishAppID' = gas.id
			,a.intermediateWallet
			,a.intermediatePKID
		from customerApp  a
			left join (select distinct appGroupID from customerAccount where typeID = 1 and deleteDate is null) as acc on a.groupID = acc.appGroupID 
			left join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
			left join etherToken t2 on a.bankName = t2.coinCode and a.network=t2.network
			left join vCustomerApp gas on a.gasReplenishAppGroupID = gas.groupID  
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
			,a.signerKeyID 
			,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
			,a.network
			,[createDate]
			,archiveDate 
			,archiveScanDate
			,archiveLastTransferDate
			,bbWallet
			,bbSecretKeyID 
			,t.bbCoinCode
			,providerId 
			,providerData 
		from customerApp a
			left join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
		where a.deleteDate is null
		and a.customerID = @customerID
		and a.archiveDate is not null
	end
GO

create or ALTER proc [dbo].[spSaveCustomerTransferRule]
@id int,
@appGroupID int = NULL,
@customerID int = NULL,
@minBalanceFiat money = NULL,
@maxBalanceFiat money = NULL,
@transferAmountFiat money = NULL,
@targets nvarchar(max) = null,
@fundAppGroupID int = NULL,
@invoiceLine nvarchar(200) = NULL,
@updateBy int = NULL,
@lastCheckDate datetime = NULL,
@versionStamp bigint = null,
@isPause bit = null,
@frequencyID int = null,
@lastRunDate datetime = null,
@approveRuleId int = null,
@exchangeProviderAppID int = null
as

declare @t table (appGroupID int, profileID int, percentage int)
declare @typeID int = null
declare @approveID int = null

if isnull(@targets,'') != ''
begin
	insert into @t
	select * 
	FROM OPENJSON(@targets)
		WITH
			(appGroupID int
			,profileID int
			,percentage int)

	if exists(select 1 from @t where isnull(appGroupID,0) > 0 and isnull(profileID,0) > 0)
		THROW 50000,'UVE:Ether profile or app can be defined for distribution',1
	if isnull(@invoiceLine,'') != '' and not exists(select 1 from @t where profileID > 0)
		THROW 50000,'UVE:Invoice can be activated only for payment rule',1
	if exists(select 1 from @t as t inner join destinationProfile p on t.profileID = p.id and isnull(preferredNetwork,'')='')
		THROW 50000,'UVE:Profile must have preferred network defined',1
	
	declare @sum int
	select @sum = sum(percentage) from @t
	if @sum != 100
		THROW 50000,'UVE:Distribution must be equal to 100 percent',1
end
else if @id <= 0
	THROW 50000,'UVE:Distribution missing',1

if @minBalanceFiat > 0 and @fundAppGroupID = 0
	THROW 50000,'UVE:App is needed to fund the account',1
if @fundAppGroupID > 0 and @transferAmountFiat > 0 and @transferAmountFiat < @minBalanceFiat 
	THROW 50000,'UVE:Transfer amount must be greater than MIN balance ',1
if @fundAppGroupID = 0 and (@transferAmountFiat < @minBalanceFiat or @transferAmountFiat > @maxBalanceFiat)
	THROW 50000,'UVE:Transfer amount must be greater than MIN balance and less than MAX balance',1

if @appGroupID = 0
	update customerTransferRule set deleteDate = getdate() where id = @id
else if @id <= 0
begin
	select @minBalanceFiat = isnull(@minBalanceFiat,0),
		@maxBalanceFiat = isnull(@maxBalanceFiat,0),
		@transferAmountFiat = isnull(@transferAmountFiat,0)

	if @fundAppGroupID = 0 set @fundAppGroupID = null

	if @fundAppGroupID > 0 and isnull(@minBalanceFiat,0) > 0
		set @typeID = 4 --maintain balance
	else if @transferAmountFiat = 0 and ( (select count(*) from @t) > 1 or (select count(*) from @t where profileID > 0) > 0 or @frequencyID > 0)
		set @typeID = 3 --autoForward split
	else if @transferAmountFiat > 0 or @maxBalanceFiat > 0
		set @typeID = 2 --autoForward partial
	else if isnull(@transferAmountFiat,0) = 0
		set @typeID = 1 --autoForward dust
	else
		THROW 50000,'UVE:Rule Type cannot be identified',1

	insert into customerTransferRule (typeid,appGroupID,customerID,minBalanceFiat,maxBalanceFiat,transferAmountFiat,fundAppGroupID,invoiceLine,createDate,createBy,frequencyID,approveDate,exchangeProviderAppID)
	select @typeid,@appGroupID,@customerID,@minBalanceFiat,@maxBalanceFiat,@transferAmountFiat,@fundAppGroupID,@invoiceLine,getdate(),@updateBy,@frequencyID, case when @approveRuleId is null then getdate() else null end,@exchangeProviderAppID

	select @id = SCOPE_IDENTITY()

	if @approveRuleId is not null
	begin
		insert into transactionsApproval (customerID,transferRuleID,ruleID,approveBy1aID,approveBy1bID,approveBy1cID,approveBy2aID,approveBy2bID,approveBy2cID,approveBy3ID,approveBy4ID,approveBy5ID)
		select @customerID,@id,@approveRuleId, approveBy1a,approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5  
		from customerApprovalRule with (nolock)
		where id = @approveRuleId 

		select @approveID = SCOPE_IDENTITY()
	end

end
else
begin
	if @maxBalanceFiat is not null and @minBalanceFiat is not null and @transferAmountFiat is not null
	begin
		if isnull(@fundAppGroupID,0) > 0 and isnull(@minBalanceFiat,0) > 0
			set @typeID = 4 --maintain balance
		else if (select count(*) from @t) > 1 or (select count(*) from @t where profileID > 0) > 0 or @frequencyID > 0
			set @typeID = 3 --autoForward split
		else if @transferAmountFiat > 0 or @maxBalanceFiat > 0
			set @typeID = 2 --autoForward partial
		else if isnull(@transferAmountFiat,0) = 0
			set @typeID = 1 --autoForward dust
		else
			THROW 50000,'UVE:Rule Type cannot be identified',1

		update customerTransferRule set
			typeID = isnull(@typeID,typeID), 
			fundAppGroupID = isnull(@fundAppGroupID,fundAppGroupID),
			invoiceLine = isnull(@invoiceLine,invoiceLine),
			maxBalanceFiat = isnull(@maxBalanceFiat,maxBalanceFiat),
			minBalanceFiat = isnull(@minBalanceFiat,minBalanceFiat),
			transferAmountFiat = isnull(@transferAmountFiat,transferAmountFiat),
			lastCheckDate = isnull(@lastCheckDate,lastCheckDate),
			frequencyID = isnull(@frequencyID,frequencyID),
			lastRunDate = isnull(@lastRunDate,lastRunDate),
			isPause = isnull(@isPause,isPause),
			exchangeProviderAppID = isnull(@exchangeProviderAppID, exchangeProviderAppID),
			updateBy = isnull(@updateBy,updateBy),
			updateDate = case when @updateBy is not null then getdate() else updateDate end
		where id = @id
		and (@versionStamp is null or @versionStamp = versionStamp)
	end
	else
	begin
		update customerTransferRule set
			lastCheckDate = isnull(@lastCheckDate,lastCheckDate),
			lastRunDate = isnull(@lastRunDate,lastRunDate),
			updateBy = isnull(@updateBy,updateBy),
			updateDate = case when @updateBy is not null then getdate() else updateDate end
		where id = @id
		and (@versionStamp is null or @versionStamp = versionStamp)
	end
		
	if @@ROWCOUNT = 0
	begin
		declare @errMes nvarchar(max)
		set @errMes = N'Rule information is outdated. ID:' + convert(varchar(20),@id)
		RAISERROR (@errMes, 16, 1)
		return -1
	end
end

if isnull(@targets,'') != ''
begin
	update customerTransferRuleTarget set deletedate = getdate() where ruleID = @id

	insert into customerTransferRuleTarget (ruleID, appGroupID,profileID,percentage)
	select @id, 
		case when appGroupID > 0 then appGroupID else null end,
		case when profileID > 0 then profileID else null end,
		percentage 
	from @t 
end

select 'id' = @id, 'approveID' = @approveID
GO

create or ALTER proc [dbo].[spGetCustomerTransferRules]
@customerID int = 0,
@ruleID int = 0 --to force rule in
as
	declare @ids table (id int, appID int, groupID int, billAccID int)

	if @customerID > 0
		insert into @ids 
		select r.id, a.id, a.groupID, null  
		from customerTransferRule r
				inner join customerAppGroup g on g.id = r.appGroupID 
				inner join customerApp a on a.groupID = g.id and a.archiveDate is null and a.deleteDate is null	
		where r.deleteDate is null
		and r.customerID = @customerID 
	else if @ruleID > 0
		insert into @ids 
		select r.id, a.id, a.groupID, null  
		from customerTransferRule r
				inner join customerAppGroup g on g.id = r.appGroupID 
				inner join customerApp a on a.groupID = g.id and a.archiveDate is null and a.deleteDate is null	
		where r.deleteDate is null
		and r.id = @ruleID
	else
		insert into @ids 
		select r.id, a.id, a.groupID, bills.accID
		from customerTransferRule r
				inner join customerAppGroup g on g.id = r.appGroupID 
				inner join customerApp a on a.groupID = g.id and a.archiveDate is null and a.deleteDate is null	
				left join (select distinct aNft.customerID, 'accID' = accNft.id, accNft.appGroupID
							from customerAppNft aNft inner join customerAccount accNft on accNft.id = aNft.preferredFeeAccountID
							where aNft.preferredFeeAccountID is not null) as bills on r.appGroupID = bills.appGroupID  
				left join (select distinct fromGroupID 
							from transactions 
							where confirmStatus in (-2,-1, 1)) as trans on a.groupID = trans.fromGroupID 
		where r.deleteDate is null
			and dateadd(hour,1,isnull(r.lastCheckDate,'1/1/2000')) < getdate()
			and r.appGroupID not in (select distinct fromGroupID from transactions WITH (NOLOCK) where createDate > DATEADD(day,-5,getdate()) and confirmStatus in (1,4,5,6,7,9) and fromGroupID is not null)
			and (isnull(minBalanceFiat,0) = 0 or r.appGroupID not in (select toGroupID from transactions WITH (NOLOCK) where createDate > DATEADD(day,-5,getdate()) and confirmStatus in (1,4,5,6,7,8,9)))
			and trans.fromGroupID is null --ignore rule if there are pending transaction from source wallet waiting signature


	select 
		r.id,
		r.typeID,
		'appID' = ids.appID ,
		r.appGroupID,
		r.customerID,
		r.minBalanceFiat,
		r.maxBalanceFiat,
		r.transferAmountFiat,
		r.fundAppGroupID,
		r.invoiceLine,
		r.lastCheckDate,
		r.isPause,
		r.frequencyID,
		r.lastRunDate,
		'billPay' = case when ids.billAccID > 0 then 1 else 0 end,
		'versionStamp' = convert(bigint,r.versionStamp),
		r.approveDate,
		r.exchangeProviderAppID,
		c.allowSystemExchange,
		'exchangeProviderDefaultAppID' = c.exchangeProviderAppID 
	from customerTransferRule r 
			inner join @ids as ids on r.id = ids.id 
			inner join customer c on c.id = r.customerID 
	where r.deleteDate is null

	select t.*
	from customerTransferRuleTarget t 
		inner join @ids as ids on t.ruleID = ids.id 
	where deleteDate is null
GO

ALTER PROCEDURE [dbo].[spGetBBCoinBook]
	@id BIGINT = NULL
   ,@customerID int = NULL
   ,@parentTransactionID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@opCode TINYINT = NULL
   ,@opTxId NVARCHAR(300) = NULL
   ,@resolveBurnByMint BIT = 0
   ,@status int = NULL
   ,@requestID nvarchar(300) = NULL
AS
BEGIN
	IF @resolveBurnByMint = 1
		SELECT bb.* FROM dbo.bbCoinBook bm
		INNER JOIN dbo.bbCoinBook bb ON bb.parentTransactionID = bm.parentTransactionID AND bb.opCode = 2
		WHERE bm.opTxId = @opTxId;
	ELSE
	BEGIN 
	DECLARE @FILTER nvarchar(2000) = '',
			@SQL nvarchar(4000) = '',
			@params nvarchar(100) = '@id int';

		IF (@customerID IS NOT NULL)
			SET @FILTER  += ' AND customerID = ' + CAST(@customerID AS nvarchar(20))
		IF (@parentTransactionID IS NOT NULL)
			SET @FILTER  += ' AND parentTransactionID = ' + CAST(@parentTransactionID AS nvarchar(20))
		IF (@txID IS NOT NULL)
			SET @FILTER  += ' AND txID = ''' + @txID + ''''
		IF (@opCode IS NOT NULL)
			SET @FILTER  += ' AND opCode = ' + CAST(@opCode AS nvarchar(20))
		IF (@opTxId IS NOT NULL)
			SET @FILTER  += ' AND opTxId = ''' + @opTxId + ''''
		--IF (@resolveBurnByMint IS NOT NULL)
		--	SET @FILTER  += ' AND resolveBurnByMint = ' + CAST(@resolveBurnByMint AS nvarchar(20))
		IF (@status IS NOT NULL)
			SET @FILTER  += ' AND confirmStatus = ' + CAST(@status AS nvarchar(20))
		IF (@requestID IS NOT NULL)
			SET @FILTER  += ' AND requestID = ''' + @requestID + ''''

		SET @SQL =
			'SELECT [id], [customerID], [createDate], [opCode], [coinCode], [address], 
					[amount], [taskID], [txID], [updateDate], [confirmStatus], 
					[parentTransactionID], [opTxId], [requestID]
			FROM bbCoinBook
			WHERE (@id IS NOT NULL AND id = @id)
				  OR 
				   (1 = 1 ' + @FILTER + ')';

		--SELECT @SQL

		EXEC sp_executesql @SQL, @params, @id = @id
	END
END
GO

create or alter procedure spGetCommands
as
begin
	declare @maxID int
	select @maxID = max(id) from controlCommands
	select * from controlCommands where id<=@maxID
	delete from controlCommands where id<=@maxID
end
GO

create or alter proc [dbo].[spGetReportNFTIncomeByCoin]
	@startDate datetime,
	@endDate datetime,
	@nftids nvarchar(1000),
	@algorithm nvarchar(20),
	@clientCustomerID int,
	@breakPackages bit = null
as		

	declare @ids table (id int)
	insert into @ids 
	select value from string_split(@nftids,',')

	create table #temp (
		id int,
		package nvarchar(20),
		dt datetime,
		[Scrypt Gh] varchar(50),
		[SHA-256 Th] varchar(50),
		[Etchash Gh] varchar(50),
		[Kadena Th] varchar(50),
		[kHeavyHash Th] varchar(50),
		[Scrypt $/Gh] varchar(50),
		[SHA-256 $/Th] varchar(50),
		[Etchash $/Gh] varchar(50),
		[Kadena $/Th] varchar(50),
		[kHeavyHash $/Th] varchar(50),
		[Scrypt $] varchar(50),
		[SHA-256 $] varchar(50),
		[Etchash $] varchar(50),
		[Kadena $] varchar(50),
		[kHeavyHash $] varchar(50),
		[daily income] varchar(50),
		[daily hostingFee] varchar(50),
		[daily net] varchar(50),
		[breakdown LTC] varchar(50),
		[breakdown DOGE] varchar(50),
		[breakdown ETC] varchar(50),
		[breakdown BTC] varchar(50),
		[breakdown ZIL] varchar(50),
		[breakdown KDA] varchar(50),
		[breakdown KAS] varchar(50),
		[LTC/usd] varchar(50),
		[DOGE/usd] varchar(50),
		[ETC/usd] varchar(50),
		[BTC/usd] varchar(50),
		[ZIL/usd] varchar(50),
		[KDA/usd] varchar(50),
		[KAS/usd] varchar(50),
		[LTC coin] varchar(50),
		[DOGE coin] varchar(50),
		[ETC coin] varchar(50),
		[BTC coin] varchar(50),
		[ZIL coin] varchar(50),
		[KDA coin] varchar(50),
		[KAS coin] varchar(50),
		[max Output] varchar(50),
		[location] varchar(50),
		[poolURLxml] xml,
		[Online] int,
		[Offline] int,
		poolURL varchar(3000),
		[Scrypt kW] varchar(50),
		[SHA-256 kW] varchar(50),
		[Etchash kW] varchar(50),
		[Kadena kW] varchar(50),
		[kHeavyHash kW] varchar(50),
		[Scrypt Income kW] varchar(50),
		[SHA-256 Income kW] varchar(50),
		[Etchash Income kW] varchar(50),
		[Kadena Income kW] varchar(50),
		[kHeavyHash Income kW] varchar(50),
		[Scrypt Expense kW] varchar(50),
		[SHA-256 Expense kW] varchar(50),
		[Etchash Expense kW] varchar(50),
		[Kadena Expense kW] varchar(50),
		[kHeavyHash Expense kW] varchar(50)
	)

	if @breakPackages is null
		insert into #temp 
		select null,
			'package' = 'All'
			,'dt' = cast(incoming.createDate as date)
			,'Scrypt Gh' = format(isnull(sum(case 
								when algo.algorithm = 'Scrypt' then stat.avg
								else 0
							end),0) , '###,###,###,##0') 
			,'SHA-256 Th' = format(isnull(sum(case 
								when algo.algorithm = 'SHA-256' and stat.avg > 0 then stat.avg / 1000
								else 0
							end),0) , '###,###,###,##0') 
			,'Etchash Gh' = format(isnull(sum(case 
								when algo.algorithm = 'Etchash' and stat.avg > 0 then stat.avg
								else 0
							end),0) , '###,###,###,##0') 
			,'Kadena Th' = format(isnull(sum(case 
								when algo.algorithm = 'Kadena' and stat.avg > 0 then stat.avg / 1000
								else 0
							end),0) , '###,###,###,##0') 
			,'kHeavyHash Th' = format(isnull(sum(case 
								when algo.algorithm = 'kHeavyHash' and stat.avg > 0 then stat.avg / 1000
								else 0
							end),0) , '###,###,###,##0') 
			,'Scrypt $/Gh' = format(isnull(sum(incoming.LTC + incoming.DOGE)
									/ sum(case 
										when algo.algorithm = 'Scrypt' then stat.avg
										else 1
									 end),0),'$###,###,##0.00')
			,'SHA-256 $/Th' = format(isnull(sum(incoming.BTC)
									/ sum(case 
										when algo.algorithm = 'SHA-256' and stat.avg > 0 then stat.avg  / 1000
										else 1
									 end),0),'$###,###,##0.00')
			,'Etchash $/Gh' = format(isnull(sum(incoming.ETC + incoming.ZIL)
									/ sum(case 
										when algo.algorithm = 'Etchash' and stat.avg > 0 then stat.avg
										else 1
									 end),0),'$###,###,##0.00')
			,'Kadena $/Th' = format(isnull(cast(sum(incoming.KDA) as decimal(15,5)) 
									/ cast(sum(case 
										when algo.algorithm = 'Kadena' and stat.avg > 0 then stat.avg  / 1000
										else 1
									 end) as decimal(15,5)) ,0),'$###,###,##0.000')
			,'kHeavyHash $/Th' = format(isnull(cast(sum(incoming.KAS) as decimal(15,5)) 
									/ cast(sum(case 
										when algo.algorithm = 'kHeavyHash' and stat.avg > 0 then stat.avg  / 1000
										else 1
									 end) as decimal(15,5)) ,0),'$###,###,##0.000')
			,'Scrypt $' = format(isnull(sum(incoming.LTC + incoming.DOGE),0) ,'$###,###,##0')
			,'SHA-256 $' = format(isnull(sum(incoming.BTC) ,0),'$###,###,##0')
			,'Etchash $' = format(isnull(sum(incoming.ZIL + incoming.ETC),0) ,'$###,###,##0')
			,'Kadena $' = format(isnull(cast(sum(incoming.KDA) as money),0),'$###,###,##0')
			,'kHeavyHash $' = format(isnull(cast(sum(incoming.KAS) as money),0),'$###,###,##0')
			,'daily income' = format(isnull(sum(incoming.toAmountFiat),0) ,'$###,###,##0')
			,'daily hostingFee' = format(isnull(sum(fees.fromAmountFiat),0) ,'$###,###,##0')
			,'daily net' = format(isnull(sum(incoming.toAmountFiat) - sum(fees.fromAmountFiat),0) ,'$###,###,##0')
			,'breakdown LTC' = format(isnull(sum(incoming.LTC),0) ,'$###,###,##0')
			,'breakdown DOGE' = format(isnull(sum(incoming.DOGE),0) ,'$###,###,##0')
			,'breakdown ETC' = format(isnull(sum(incoming.ETC),0) ,'$###,###,##0')
			,'breakdown BTC' = format(isnull(sum(incoming.BTC),0) ,'$###,###,##0')
			,'breakdown ZIL' = format(isnull(sum(incoming.ZIL),0) ,'$###,###,##0')
			,'breakdown KDA' = format(isnull(sum(incoming.KDA),0) ,'$###,###,##0')
			,'breakdown KAS' = format(isnull(sum(incoming.KAS),0) ,'$###,###,##0')
			,'LTC/usd' = format(isnull(max(incoming.LTCusd),0) ,'$###,###,##0.00')
			,'DOGE/usd' = format(isnull(max(incoming.DOGEusd),0) ,'$###,###,##0.000')
			,'ETC/usd' = format(isnull(max(incoming.ETCusd),0) ,'$###,###,##0.00')
			,'BTC/usd' = format(isnull(max(incoming.BTCusd),0) ,'$###,###,##0.00')
			,'ZIL/usd' = format(isnull(max(incoming.ZILusd),0) ,'$###,###,##0.000')
			,'KDA/usd' = format(isnull(max(incoming.KDAusd),0) ,'$###,###,##0.000')
			,'KAS/usd' = format(isnull(max(incoming.KASusd),0) ,'$###,###,##0.000')
			,'LTC coin' = format(isnull(sum(incoming.LTCcoin),0) ,'###,###,###,##0.00')
			,'DOGE coin' = format(isnull(sum(incoming.DOGEcoin),0) ,'###,###,###,##0.00')
			,'ETC coin' = format(isnull(sum(incoming.ETCcoin),0) ,'###,###,###,##0.00')
			,'BTC coin' = format(isnull(sum(incoming.BTCcoin),0) ,'###,###,###,##0.00')
			,'ZIL coin' = format(isnull(sum(incoming.ZILcoin),0) ,'###,###,###,##0.00')
			,'KDA coin' = format(isnull(sum(incoming.KDAcoin),0) ,'###,###,###,##0.00')
			,'KAS coin' = format(isnull(sum(incoming.KAScoin),0) ,'###,###,###,##0.00')
			,null
			,null
			,null
			,null
			,null
			,null
			,'Scrypt kW' = format(isnull(sum(case 
								when algo.algorithm = 'Scrypt' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'SHA-256 kW' = format(isnull(sum(case 
								when algo.algorithm = 'SHA-256' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'Etchash kW' = format(isnull(sum(case 
								when algo.algorithm = 'Etchash' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'Kadena kW' = format(isnull(sum(case 
								when algo.algorithm = 'Kadena' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'kHeavyHash Th' = format(isnull(sum(case 
								when algo.algorithm = 'kHeavyHash' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'Scrypt Income kW' = cast ( case when max(algo.algorithm) = 'Scrypt' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'SHA-256 Income kW' = cast ( case when max(algo.algorithm) = 'SHA-256' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Etchash Income kW' = cast ( case when max(algo.algorithm) = 'Etchash' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Kadena Income kW' = cast ( case when max(algo.algorithm) = 'Kadena' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'kHeavyHash Income kW' = cast ( case when max(algo.algorithm) = 'kHeavyHash' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4)) 
			,'Scrypt Expense kW' = cast ( case when max(algo.algorithm) = 'Scrypt' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'SHA-256 Expense kW' = cast ( case when max(algo.algorithm) = 'SHA-256' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Etchash Expense kW' = cast ( case when max(algo.algorithm) = 'Etchash' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Kadena Expense kW' = cast ( case when max(algo.algorithm) = 'Kadena' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'kHeavyHash Expense kW' = cast ( case when max(algo.algorithm) = 'kHeavyHash' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))


			from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
				inner join customerApp appC on appC.id = appN.appID 
				inner join (select inc.tokenId, 'createDate' = cast(dateadd(hour,-8, inc.createDate) as date)
								,'toAmountFiat' = sum(tInc.toAmountFiat)
								,'LTC' = cast(sum(case when tInc.toCoinCode='LTC' then tInc.toAmountFiat else 0 end)  as money)
								,'DOGE' = cast(sum(case when tInc.toCoinCode='DOGE' then tInc.toAmountFiat else 0 end) as money)
								,'ETC' = cast(sum(case when tInc.toCoinCode='ETC' then tInc.toAmountFiat else 0 end)  as money)
								,'BTC' = cast(sum(case when tInc.toCoinCode='BTC' then tInc.toAmountFiat else 0 end) as money)
								,'ZIL' = cast(sum(case when tInc.toCoinCode='ZIL' then tInc.toAmountFiat else 0 end) as money)
								,'KDA' = cast(sum(case when tInc.toCoinCode='KDA' then tInc.toAmountFiat else 0 end) as money)
								,'KAS' = cast(sum(case when tInc.toCoinCode='KAS' then tInc.toAmountFiat else 0 end) as money)
								,'LTCusd' = cast(max(case when tInc.toCoinCode='LTC' then tInc.toAmountFiat / tInc.toAmount else 0 end) as money)
								,'DOGEusd' = cast(max(case when tInc.toCoinCode='DOGE' then tInc.toAmountFiat / tInc.toAmount else 0 end) as money)
								,'ETCusd' = cast(max(case when tInc.toCoinCode='ETC' then tInc.toAmountFiat / tInc.toAmount else 0 end) as money)
								,'BTCusd' = cast(max(case when tInc.toCoinCode='BTC' then tInc.toAmountFiat / tInc.toAmount else 0 end) as money)
								,'ZILusd' = cast(max(case when tInc.toCoinCode='ZIL' then tInc.toAmountFiat / tInc.toAmount else 0 end) as money)
								,'KDAusd' = cast(max(case when tInc.toCoinCode='KDA' then tInc.toAmountFiat / tInc.toAmount else 0 end) as money)
								,'KASusd' = cast(max(case when tInc.toCoinCode='KAS' then tInc.toAmountFiat / tInc.toAmount else 0 end) as money)
								,'LTCcoin' = cast(sum(case when tInc.toCoinCode='LTC' then tInc.toAmount else 0 end)  as decimal(38,18))
								,'DOGEcoin' = cast(sum(case when tInc.toCoinCode='DOGE' then tInc.toAmount else 0 end) as decimal(38,18))
								,'ETCcoin' = cast(sum(case when tInc.toCoinCode='ETC' then tInc.toAmount else 0 end)  as decimal(38,18))
								,'BTCcoin' = cast(sum(case when tInc.toCoinCode='BTC' then tInc.toAmount else 0 end) as decimal(38,18))
								,'ZILcoin' = cast(sum(case when tInc.toCoinCode='ZIL' then tInc.toAmount else 0 end) as decimal(38,18))
								,'KDAcoin' = cast(sum(case when tInc.toCoinCode='KDA' then tInc.toAmount else 0 end) as decimal(38,18))
								,'KAScoin' = cast(sum(case when tInc.toCoinCode='KAS' then tInc.toAmount else 0 end) as decimal(38,18))
							from nftIncome inc
								inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id  
								inner join transactions tDist on tDist.id = incDist.transactionId 
								inner join transactions tInc on tInc.txIDBB = tDist.txIDBB and tInc.type=1
							where (isnull(@nftids,'') = '' or inc.tokenId in (select id from @ids) )
								and tInc.customerid = @clientCustomerID
								and cast(dateadd(hour,-8, tInc.createDate) as date) >=@startDate
								and cast(dateadd(hour,-8, tInc.createDate) as date) < dateadd(day,1,@endDate)
							group by inc.tokenId, cast(dateadd(hour,-8, inc.createDate) as date)
							) as incoming on incoming.tokenId = n.id
				inner join (select nftID, max(algorithm) 'algorithm' , sum([power]) 'kW'
								from customerNftAsset 
								where deleteDate is null 
								and (isnull(@nftids,'') = '' or nftID in (select id from @ids) )
								group by nftID
								having isnull(@algorithm,'')='' or @algorithm = max(algorithm) ) as algo on n.id = algo.nftID 
				left join (select nftID, cast(stamp as date) 'dt', cast(avg(hashrate) as decimal(15,5))  'avg' 
								from nftMining.dbo.nftMiningStats 
								where stamp>= @startDate and stamp < dateadd(day,1,@endDate) 
								and hashrate is not null
								group by nftID, cast(stamp as date) ) as stat on n.id = stat.nftID and stat.dt =  incoming.createDate
				left join (select inc.tokenId, 'createDate' = cast(dateadd(hour,-8, inc.createDate) as date), sum(tFee.fromAmountFiat) 'fromAmountFiat'
							from nftIncome inc
								inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id 
								inner join nftIncomeDistributionFees incDistFee on incDistFee.distributionID = incDist.id and feeTypeID = 2
								inner join transactions tFee on tFee.id = incDistFee.feeTransactionID 
							where tFee.customerID = @clientCustomerID 
								and cast(dateadd(hour,-8, tFee.createDate) as date) >=dateadd(day,-2,@startDate)
								and cast(dateadd(hour,-8, tFee.createDate) as date) < dateadd(day,2,@endDate)
							group by inc.tokenId, cast(dateadd(hour,-8, inc.createDate) as date)) as fees on n.id = fees.tokenId and fees.createDate = incoming.createDate 
			group by cast(incoming.createDate as date)
	else 
		insert into #temp 
		select n.id,
			'package' = n.name 
			,'dt' = cast(incoming.createDate as date)
			,'Scrypt Gh' = format(isnull(sum(case 
								when algo.algorithm = 'Scrypt' then stat.avg
								else 0
							end),0) , '###,###,###,##0') 
			,'SHA-256 Th' = format(isnull(sum(case 
								when algo.algorithm = 'SHA-256' then stat.avg / 1000
								else 0
							end),0) , '###,###,###,##0') 
			,'Etchash Gh' = format(isnull(sum(case 
								when algo.algorithm = 'Etchash' then stat.avg
								else 0
							end),0) , '###,###,###,##0') 
			,'Kadena Th' = format(isnull(sum(case 
								when algo.algorithm = 'Kadena' then stat.avg / 1000
								else 0
							end),0) , '###,###,###,##0') 
			,'kHeavyHash Th' = format(isnull(sum(case 
								when algo.algorithm = 'kHeavyHash' then stat.avg / 1000
								else 0
							end),0) , '###,###,###,##0') 
			,'Scrypt $/Gh' = case when stat.avg = 0 then '$0' else
							format(isnull(sum(incoming.LTC + incoming.DOGE)
									/ sum(case 
										when algo.algorithm = 'Scrypt' then stat.avg
										else 1
									 end),0),'$###,###,##0.00')
							  end
			,'SHA-256 $/Th' = case when stat.avg = 0 then '$0' else
							format(isnull(sum(incoming.BTC)
									/ sum(case 
										when algo.algorithm = 'SHA-256' then stat.avg  / 1000
										else 1
									 end),0),'$###,###,##0.00')
							  end
			,'Etchash $/Gh' = case when stat.avg = 0 then '$0' else
							format(isnull(sum(incoming.ETC + incoming.ZIL)
									/ sum(case 
										when algo.algorithm = 'Etchash' then stat.avg
										else 1
									 end),0),'$###,###,##0.#00')
							  end
			,'Kadena $/Th' = case when stat.avg = 0 then '$0' else
							format(isnull(sum(incoming.KDA)
									/ sum(case 
										when algo.algorithm = 'Kadena' then stat.avg  / 1000
										else 1
									 end),0),'$###,###,##0.#00')
							end
			,'kHeavyHash $/Th' = case when stat.avg = 0 then '$0' else
							format(isnull(sum(incoming.KAS)
									/ sum(case 
										when algo.algorithm = 'kHeavyHash' then stat.avg  / 1000
										else 1
									 end),0),'$###,###,##0.#00')
							end
			,'Scrypt $' = format(isnull(sum(incoming.LTC + incoming.DOGE),0) ,'$###,###,##0')
			,'SHA-256 $' = format(isnull(sum(incoming.BTC) ,0),'$###,###,##0')
			,'Etchash $' = format(isnull(sum(incoming.ZIL + incoming.ETC),0) ,'$###,###,##0')
			,'Kadena $' = format(isnull(sum(incoming.KDA) ,0),'$###,###,##0')
			,'kHeavyHash $' = format(isnull(sum(incoming.KAS) ,0),'$###,###,##0')
			,'daily income' = format(isnull(sum(incoming.toAmountFiat),0) ,'$###,###,##0')
			,'daily hostingFee' = format(isnull(sum(fees.fromAmountFiat),0) ,'$###,###,##0')
			,'daily net' = format(isnull(sum(incoming.toAmountFiat) - sum(fees.fromAmountFiat),0) ,'$###,###,##0')
			,'breakdown LTC' = format(isnull(sum(incoming.LTC),0) ,'$###,###,##0')
			,'breakdown DOGE' = format(isnull(sum(incoming.DOGE),0) ,'$###,###,##0')
			,'breakdown ETC' = format(isnull(sum(incoming.ETC),0) ,'$###,###,##0')
			,'breakdown BTC' = format(isnull(sum(incoming.BTC),0) ,'$###,###,##0')
			,'breakdown ZIL' = format(isnull(sum(incoming.ZIL),0) ,'$###,###,##0')
			,'breakdown KDA' = format(isnull(sum(incoming.KDA),0) ,'$###,###,##0')
			,'breakdown KAS' = format(isnull(sum(incoming.KAS),0) ,'$###,###,##0')
			,'LTC/usd' = format(isnull(max(incoming.LTCusd),0) ,'$###,###,##0.00')
			,'DOGE/usd' = format(isnull(max(incoming.DOGEusd),0) ,'$###,###,##0.000')
			,'ETC/usd' = format(isnull(max(incoming.ETCusd),0) ,'$###,###,##0.00')
			,'BTC/usd' = format(isnull(max(incoming.BTCusd),0) ,'$###,###,##0.00')
			,'ZIL/usd' = format(isnull(max(incoming.ZILusd),0) ,'$###,###,##0.000')
			,'KDA/usd' = format(isnull(max(incoming.KDAusd),0) ,'$###,###,##0.000')
			,'KAS/usd' = format(isnull(max(incoming.KASusd),0) ,'$###,###,##0.000')
			,'LTC coin' = format(isnull(sum(incoming.LTCcoin),0) ,'###,###,###,##0.00')
			,'DOGE coin' = format(isnull(sum(incoming.DOGEcoin),0) ,'###,###,###,##0.00')
			,'ETC coin' = format(isnull(sum(incoming.ETCcoin),0) ,'###,###,###,##0.00')
			,'BTC coin' = format(isnull(sum(incoming.BTCcoin),0) ,'###,###,###,##0.00')
			,'ZIL coin' = format(isnull(sum(incoming.ZILcoin),0) ,'###,###,###,##0.00')
			,'KDA coin' = format(isnull(sum(incoming.KDAcoin),0) ,'###,###,###,##0.00')
			,'KAS coin' = format(isnull(sum(incoming.KAScoin),0) ,'###,###,###,##0.00')
			,'Max Output' = format(isnull(max(algo.output) * 
										case when max(algo.algorithm) = 'Scrypt' then 1000 
											when max(algo.algorithm) = 'Etchash' then 1000 else 1 end,0) ,'###,###,###,##0')
			,'Location' = max(loc.name)
			,(
				select harvestData from customerNFT where id = n.id
			)
			,avgActive
			,avgOffline 
			,null
			,'Scrypt kW' = format(isnull(sum(case 
								when algo.algorithm = 'Scrypt' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'SHA-256 kW' = format(isnull(sum(case 
								when algo.algorithm = 'SHA-256' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'Etchash kW' = format(isnull(sum(case 
								when algo.algorithm = 'Etchash' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'Kadena kW' = format(isnull(sum(case 
								when algo.algorithm = 'Kadena' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'kHeavyHash Th' = format(isnull(sum(case 
								when algo.algorithm = 'kHeavyHash' then algo.kW * 24
								else 0
							end),0) , '###,###,###,##0') 
			,'Scrypt Income kW' = cast ( case when max(algo.algorithm) = 'Scrypt' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'SHA-256 Income kW' = cast ( case when max(algo.algorithm) = 'SHA-256' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Etchash Income kW' = cast ( case when max(algo.algorithm) = 'Etchash' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Kadena Income kW' = cast ( case when max(algo.algorithm) = 'Kadena' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'kHeavyHash Income kW' = cast ( case when max(algo.algorithm) = 'kHeavyHash' then isnull(sum(incoming.toAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4)) 
			,'Scrypt Expense kW' = cast ( case when max(algo.algorithm) = 'Scrypt' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'SHA-256 Expense kW' = cast ( case when max(algo.algorithm) = 'SHA-256' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Etchash Expense kW' = cast ( case when max(algo.algorithm) = 'Etchash' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'Kadena Expense kW' = cast ( case when max(algo.algorithm) = 'Kadena' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))
			,'kHeavyHash Expense kW' = cast ( case when max(algo.algorithm) = 'kHeavyHash' then isnull(sum(fees.fromAmountFiat),0) else 0 end / isnull(sum(algo.kW * 24),0) as decimal(38,4))

			from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
				inner join customerNftLocation loc on loc.id = n.locationID 
				inner join customerApp appC on appC.id = appN.appID 
				inner join (select inc.tokenId, 'createDate' = cast(dateadd(hour,-8, inc.createDate) as date)
								,'toAmountFiat' = cast (sum(tInc.toAmountFiat) as decimal(38,4))
								,'LTC' = sum(case when tInc.toCoinCode='LTC' then tInc.toAmountFiat else 0 end) 
								,'DOGE' = sum(case when tInc.toCoinCode='DOGE' then tInc.toAmountFiat else 0 end)
								,'ETC' = sum(case when tInc.toCoinCode='ETC' then tInc.toAmountFiat else 0 end) 
								,'BTC' = sum(case when tInc.toCoinCode='BTC' then tInc.toAmountFiat else 0 end)
								,'ZIL' = sum(case when tInc.toCoinCode='ZIL' then tInc.toAmountFiat else 0 end)
								,'KDA' = sum(case when tInc.toCoinCode='KDA' then tInc.toAmountFiat else 0 end)
								,'KAS' = sum(case when tInc.toCoinCode='KAS' then tInc.toAmountFiat else 0 end)
								,'LTCusd' = max(case when tInc.toCoinCode='LTC' then tInc.toAmountFiat / tInc.toAmount else 0 end)
								,'DOGEusd' = max(case when tInc.toCoinCode='DOGE' then tInc.toAmountFiat / tInc.toAmount else 0 end)
								,'ETCusd' = max(case when tInc.toCoinCode='ETC' then tInc.toAmountFiat / tInc.toAmount else 0 end)
								,'BTCusd' = max(case when tInc.toCoinCode='BTC' then tInc.toAmountFiat / tInc.toAmount else 0 end)
								,'ZILusd' = max(case when tInc.toCoinCode='ZIL' then tInc.toAmountFiat / tInc.toAmount else 0 end)
								,'KDAusd' = max(case when tInc.toCoinCode='KDA' then tInc.toAmountFiat / tInc.toAmount else 0 end)
								,'KASusd' = max(case when tInc.toCoinCode='KAS' then tInc.toAmountFiat / tInc.toAmount else 0 end)
								,'LTCcoin' = cast(sum(case when tInc.toCoinCode='LTC' then tInc.toAmount else 0 end)  as decimal(38,18))
								,'DOGEcoin' = cast(sum(case when tInc.toCoinCode='DOGE' then tInc.toAmount else 0 end) as decimal(38,18))
								,'ETCcoin' = cast(sum(case when tInc.toCoinCode='ETC' then tInc.toAmount else 0 end)  as decimal(38,18))
								,'BTCcoin' = cast(sum(case when tInc.toCoinCode='BTC' then tInc.toAmount else 0 end) as decimal(38,18))
								,'ZILcoin' = cast(sum(case when tInc.toCoinCode='ZIL' then tInc.toAmount else 0 end) as decimal(38,18))
								,'KDAcoin' = cast(sum(case when tInc.toCoinCode='KDA' then tInc.toAmount else 0 end) as decimal(38,18))
								,'KAScoin' = cast(sum(case when tInc.toCoinCode='KAS' then tInc.toAmount else 0 end) as decimal(38,18))
							from nftIncome inc
								inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id  
								inner join transactions tDist on tDist.id = incDist.transactionId 
								inner join transactions tInc on tInc.txIDBB = tDist.txIDBB and tInc.type=1
							where (isnull(@nftids,'') = '' or inc.tokenId in (select id from @ids) )
								and tInc.customerid = @clientCustomerID
								and cast(dateadd(hour,-8, tInc.createDate) as date) >=@startDate
								and cast(dateadd(hour,-8, tInc.createDate) as date)< dateadd(day,1,@endDate)
							group by inc.tokenId, cast(dateadd(hour,-8, inc.createDate) as date)
							) as incoming on incoming.tokenId = n.id
				inner join (select nftID, max(algorithm) 'algorithm', sum(output) 'output', sum([power]) 'kW'
								from customerNftAsset 
								where deleteDate is null 
								and (isnull(@nftids,'') = '' or nftid in (select id from @ids) )
								group by nftID
								having isnull(@algorithm,'')='' or @algorithm = max(algorithm) ) as algo on n.id = algo.nftID 
				left join (select nftID, cast(stamp as date) 'dt', avg(hashrate) 'avg', avg(activeMiners) 'avgActive', avg(totalMiners - activeMiners) 'avgOffline'
								from nftMining.dbo.nftMiningStats 
								where stamp>= @startDate and stamp < dateadd(day,1,@endDate) 
								and hashrate is not null
								group by nftID, cast(stamp as date) ) as stat on n.id = stat.nftID and stat.dt =  incoming.createDate
				left join (select inc.tokenId, 'createDate' = cast(dateadd(hour,-8, inc.createDate) as date), sum(tFee.fromAmountFiat) 'fromAmountFiat'
							from nftIncome inc
								inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id 
								inner join nftIncomeDistributionFees incDistFee on incDistFee.distributionID = incDist.id and feeTypeID = 2
								inner join transactions tFee on tFee.id = incDistFee.feeTransactionID 
							where tFee.customerID = @clientCustomerID 
								and cast(dateadd(hour,-8, tFee.createDate) as date) >=dateadd(day,-2,@startDate)
								and cast(dateadd(hour,-8, tFee.createDate) as date) < dateadd(day,2,@endDate)
							group by inc.tokenId, cast(dateadd(hour,-8, inc.createDate) as date)) as fees on n.id = fees.tokenId and fees.createDate = incoming.createDate 
			group by n.id,n.name, cast(incoming.createDate as date),stat.avg, stat.avgActive, stat.avgOffline




		declare @sql nvarchar(max)
		declare @showScrypt bit, @showSHA bit, @showEtchash bit, @showFullBreakdown bit, @showKDA bit, @showKAS bit

		if isnull(@nftids,'') != '' or isnull(@algorithm,'') != ''
			select 
				@showFullBreakdown = 0,
				@showScrypt = case when d.algorithm = 'Scrypt' then 1 else 0 end,
				@showSHA = case when d.algorithm = 'SHA-256' then 1 else 0 end,
				@showKDA = case when d.algorithm = 'Kadena' then 1 else 0 end,
				@showEtchash = case when d.algorithm = 'Etchash' then 1 else 0 end,
				@showKAS = case when d.algorithm = 'kHeavyHash' then 1 else 0 end
			from (
				select max(algorithm) 'algorithm' 
				from customerNftAsset 
				where deleteDate is null 
				and (isnull(@nftids,'') = '' or nftid in (select id from @ids) )
				group by nftID
				having isnull(@algorithm,'')='' or @algorithm = max(algorithm) 
				) as d
		else
			select 
				@showFullBreakdown = case when d.scrypt = 0 and d.sha = 0 and d.etc = 0 then 1 else 0 end,
				@showScrypt = case when d.scrypt > 0 then 1 else 0 end,
				@showSHA = case when d.sha > 0 then 1 else 0 end,
				@showEtchash = case when d.etc > 0 then 1 else 0 end,
				@showKDA = case when d.kda > 0 then 1 else 0 end,
				@showKAS = case when d.kas > 0 then 1 else 0 end
			from (select 
					max(cast(replace([Scrypt Gh],',','') as int)) 'scrypt', 
					max(cast(replace([SHA-256 Th],',','') as int)) 'sha', 
					max(cast(replace([Kadena Th],',','') as int)) 'kda', 
					max(cast(replace([kHeavyHash Th],',','') as int)) 'kas', 
					max(cast(replace([Etchash Gh],',','') as int)) 'etc' from #temp) as d

		update #temp 
		set poolURL = 			(
				select top 1
				(				
					select 
						'ID' =  n.value('(./type/text())[1]','Varchar(50)'),
						'Value' = 
						replace(
						case 
							when n.value('(./type/text())[1]','Varchar(50)') = 'eZil' then 'https://ezil.me/personal_stats?wallet=' + n.value('(./accessKey/text())[1]','Varchar(50)') + '&coin=etc&selectedPool=etc_zil&path=workers'
							when n.value('(./type/text())[1]','Varchar(50)') = 'viaBTC' then 'https://www.viabtc.net/observer/worker?access_key=' + n.value('(./accessKey/text())[1]','Varchar(50)') + '&coin=' + n.value('(./coinCode/text())[1]','Varchar(50)')
							when n.value('(./type/text())[1]','Varchar(50)') = 'F2Pool' then 'https://www.f2pool.com/mining-user/' + n.value('(./accessKey/text())[1]','Varchar(50)') + '?user_name=' + n.value('(./userID/text())[1]','Varchar(50)')
							when n.value('(./type/text())[1]','Varchar(50)') = 'Antpool' then 'https://www.antpool.com/observer?accessKey=' + n.value('(./accountName/text())[1]','Varchar(50)') + '&coinType=' + n.value('(./coinCode/text())[1]','Varchar(50)') + '&observerUserId=' + n.value('(./userID/text())[1]','Varchar(50)')
						end,'&amp;','&')
					FROM harvestData.nodes('/ArrayOfNFTHarvestData/NFTHarvestData') as a(n)
					FOR XML RAW ('DataItem'), ROOT ('ArrayOfDataItem'), ELEMENTS
				)
				from customerNFT n2
					inner join customerNftDepositApps d on n2.id = d.nftID 
					inner join customerApp appD on appD.id = d.depositAppID 
				where n2.id = t.id
			)
		from #temp t
		where t.poolURLxml is not null
		

		select @sql = 'select ' +
			'''dt'' = convert(datetime,convert(varchar(20), dt, 101)) ' +
			case when @breakPackages is null then '' else ',package ' end +
			case when @breakPackages = 1 then ',[location],[Online],[Offline],[max Output] ' else ' ' end +
			case when @showScrypt=1 then ',[Scrypt Gh], [Scrypt $/Gh], [Scrypt $], [Scrypt kW], [Scrypt Income kW], [Scrypt Expense kW] ' else ' ' end +
			case when @showSHA = 1 then ',[SHA-256 Th], [SHA-256 $/Th], [SHA-256 $], [SHA-256 kW], [SHA-256 Income kW], [SHA-256 Expense kW] ' else ' ' end +
			case when @showEtchash = 1 then ',[Etchash Gh], [Etchash $/Gh], [Etchash $], [Etchash kW], [Etchash Income kW], [Etchash Expense kW] ' else ' ' end +
			case when @showKDA = 1 then ',[Kadena Th], [Kadena $/Th], [Kadena $], [Kadena kW], [Kadena Income kW], [Kadena Expense kW] ' else ' ' end +
			case when @showKAS = 1 then ',[kHeavyHash Th], [kHeavyHash $/Th], [kHeavyHash $], [kHeavyHash kW], [kHeavyHash Income kW], [kHeavyHash Expense kW] ' else ' ' end +
			case when @breakPackages is null then '' else ',poolURL	' end +
			',[daily income], [daily hostingFee], [daily net] ' +
			case when @showFullBreakdown = 1 or @showScrypt = 1 then ',[breakdown LTC], [breakdown DOGE], [LTC/usd], [DOGE/usd], [LTC coin], [DOGE coin] ' else ' ' end +
			case when @showFullBreakdown = 1 or @showSHA = 1 then ',[breakdown BTC], [BTC/usd], [BTC coin] ' else ' ' end +
			case when @showFullBreakdown = 1 or @showEtchash = 1 then ',[breakdown ETC], [breakdown ZIL], [ETC/usd], [ZIL/usd], [ETC coin], [ZIL coin] ' else ' ' end +
			case when @showFullBreakdown = 1 or @showKDA = 1 then ',[breakdown KDA], [KDA/usd], [KDA coin] ' else ' ' end +
			case when @showFullBreakdown = 1 or @showKAS = 1 then ',[breakdown KAS], [KAS/usd], [KAS coin] ' else ' ' end +
			'
			,''mm'' = month(dt), ''dd''=day(dt), ''yy'' = year(dt)
			from #temp t
			order by dt' + case when @breakPackages is null then '' else ', package' end

		exec(@sql)
		drop table #temp 
GO

ALTER proc [dbo].[spSaveCustomerNftAssset]
@id	int,
@nftID int = null,
@name nvarchar(100) = null,
@serialNumber nvarchar(100) = null,
@internalName nvarchar(100) = null,
@description nvarchar(150)= null,
@power decimal(8, 4) = null,
@output decimal(8, 4) = null,
@psuSerialNumber nvarchar(100) = null,
@ipAddress nvarchar(50) = null,
@macAddress nvarchar(50) = null,
@address nvarchar(50) = null,
@brand nvarchar(50) = null,
@tagIDs nvarchar(max) = null,
@hostingType tinyint = null,
@sellerwarrantydate datetime = null,
@manufwarrantydate datetime = null,
@updateBy int = null,
@errorID int = null, 
@stageID int = null, 
@managementID nvarchar(50) = null,
@unitCost money = null,
@unitCostFinal money = null,
@purchaseDate datetime = null,
@purchasePO nvarchar(50) = null,
@poID nvarchar(50) = null,
@soID nvarchar(50) = null,
@shipDate datetime = null,
@orderDate datetime = null,
@deliveryDate datetime = null,
@soIDqty nvarchar(50) = null
as

declare @refreshTags bit

if @id <= 0
begin
	INSERT INTO [dbo].[customerNftAsset]
           ([nftID]
           ,[createDate]
           ,[name]
           ,[serialNumber]
           ,[internalName]
           ,[description]
           ,[power]
           ,[output]
           ,[psuSerialNumber]
           ,[ipAddress]
           ,[macAddress]
           ,[address]
           ,[brand]
		   ,hostingType
		   ,sellerwarrantydate
		   ,manufwarrantydate
		   ,algorithm
		   ,errorID
		   ,stageID
		   ,managementID
		   ,unitCost
		   ,unitCostFinal
		   ,purchaseDate 
		   ,purchasePO
		   ,poID
		   ,soID
		   ,shipDate
		   ,orderDate
		   ,deliveryDate
		   ,soIDqty)
     select
			@nftID,
			getdate(),
			@name,
			@serialNumber,
			@internalName,
			@description,
			@power,
			@output,
			@psuSerialNumber,
			@ipAddress,
			@macAddress,
			@address,
			@brand,
			@hostingType,
			@sellerwarrantydate,
			@manufwarrantydate,
			case 
				when @name like 'v1%' then 'Etchash'
				when @name in ('l7','l9', 'DG1') then 'Scrypt'
				when @name in ('KA3') then 'Kadena'
				when @name in ('KS5') then 'KHeavyHash'
				else 'SHA-256'
			end,
			@errorID,
			@stageID,
			@managementID,
			@unitCost,
			@unitCostFinal,
			@purchaseDate,
			@purchasePO,
			@poID,
			@soID,
			@shipDate,
			@orderDate,
			@deliveryDate,
			@soIDqty			

	select @id = SCOPE_IDENTITY()

	insert into customerNftAssetHistory (assetID, createBy,createDate, changeType,notes)
	select @id,@updateBy,getdate(), 5,'introduced'
end
else
begin
	UPDATE [dbo].[customerNftAsset]
	   SET [name] = isnull(@name,name)
		  ,[serialNumber] = isnull(@serialNumber,serialNumber )
		  ,nftID = isnull(@nftID, nftID)
		  ,createDate = case when @serialNumber is not null then getdate() else createDate end -- set new date if new replacement unit coming online
		  ,[internalName] = isnull(@internalName,internalName )
		  ,[description] = isnull(@description,[description])
		  ,[power] = isnull(@power,[power])
		  ,[output] = isnull(@output,[power])
		  ,[psuSerialNumber] = isnull(@psuSerialNumber,psuSerialNumber )
		  ,[ipAddress] = isnull(@ipAddress,ipAddress )
		  ,[macAddress] = isnull(@macAddress,macAddress )
		  ,[address] = isnull(@address,[address])
		  ,[brand] = isnull(@brand,brand)
		  ,[hostingType] = isnull(@hostingType,hostingType)
		  ,sellerwarrantydate = isnull(@sellerwarrantydate,sellerwarrantydate)
		  ,manufwarrantydate = isnull(@manufwarrantydate,manufwarrantydate)
		  ,errorID = isnull(@errorID,errorID)
		  ,stageID = isnull(@stageID,stageID)
		  ,managementID = isnull(@managementID,managementID)
		  ,unitCost = isnull(@unitCost,unitCost)
		  ,unitCostFinal = isnull(@unitCostFinal,unitCostFinal)
		  ,purchaseDate = isnull(@purchaseDate,purchaseDate)
		  ,purchasePO = isnull(@purchasePO,purchasePO)
		  ,poID = isnull(@poID,poID)
		  ,soID = isnull(@soID,soID)
		  ,shipDate = isnull(@shipDate,shipDate)
		  ,orderDate = isnull(@orderDate,orderDate)
		  ,deliveryDate = isnull(@deliveryDate,deliveryDate)
		  ,soIDqty = isnull(@soIDqty,soIDqty)
		  ,[updateBy] = @updateBy
		  ,updateDate = getdate()
	 WHERE id = @id

end

if @tagIDs is not null
begin
	exec [spSaveCustomerNftAsssetTag] @id, @tagIDs, @updateBy

	select @refreshTags = 0	
end

select 'id' = @id, 'refreshTags' = @refreshTags
GO

ALTER proc [dbo].[spGetReportNFTIncome2]
	@startDate datetime,
	@endDate datetime,
	@clientCustomerID int,
	@breakdown bit = null
as

declare @dt datetime = @startDate
declare @nftID int, @coinCode nvarchar(10), @unitsBrand nvarchar(50), @algorithm nvarchar(50),@unitsCount int, @outputId int, @nftDate datetime

declare @nfts table (id int, coinCode nvarchar(10), unitsBrand nvarchar(50), algorithm nvarchar(50),unitsCount int, nftDate datetime)
declare @profits table (nftID int, dt datetime, coinCode nvarchar(10), invoiced numeric(9,2), received numeric(9,2), receivedCoin decimal(38,18), primary key (nftID, dt, coinCode))
declare @output table (id int primary key identity(1,1), dt datetime, nftName nvarchar(20), unitType nvarchar(20), onlineUnits int, offlineUnits int, 
						coins nvarchar(50), poolURL nvarchar(3000), fiatValue money, receivedCoin decimal(38,18),
						dailyProfit money, dailyProfitMeasure char(1), production decimal(38,4), productionMeasure char(1), difficulty decimal(38,4), difficultyMeasure char(1),
						deposits money, hostingFee money, profit money
					  )

insert into @nfts 
select n.id, appD.bankName, max(asset.brand), max(asset.algorithm), max(asset.ct), min(n.startDate)
from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
	inner join (select nftId, 'brand' = max(a.brand), 'algorithm' = max(a.algorithm) , 'ct' = count(a.id) from customerNftAsset a where a.deleteDate is null group by nftID) as asset on asset.nftID = n.id 
	inner join customerNftDepositApps d on n.id = d.nftID 
	inner join customerApp appD on appD.id = d.depositAppID 
where appN.customerID = @clientCustomerID
--and n.customerID = @customerID
and n.harvestData is not null
group by n.id, appD.bankName 

insert into @profits 
select n.id, 
		cast(dateadd(hour,-8, inc.createDate) as date),
		tInc.fromCoinCode,
		cast(sum(isnull(tFee.fromAmountFiat,0)) as numeric(9,2)) 'invoiced', 
		cast(sum(isnull(tInc.toAmountFiat,0)) as numeric(9,2)) 'receirved',
		sum(isnull(tInc.toAmount,0)) 'receivedCoin'
from @nfts n inner join customerAppNft appN on n.id = appN.nftID 
	inner join nftIncome inc on inc.tokenId = n.id
	inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id  
	inner join transactions tDist on tDist.id = incDist.transactionId and tDist.fromCoinCode = n.coinCode  
	inner join transactions tInc on tInc.txIDBB = tDist.txIDBB and tInc.type=1
	left join nftIncomeDistributionFees incDistFee on incDistFee.distributionID = incDist.id and feeTypeID = 2
	left join transactions tFee on tFee.id = incDistFee.feeTransactionID 
where dateadd(hour,-8, inc.createDate) >= @startDate
	and dateadd(hour,-8, inc.createDate) < dateadd(day,1,@endDate)
group by n.id,cast(dateadd(hour,-8, inc.createDate) as date), tInc.fromCoinCode 


WHILE @dt <= @endDate 
BEGIN
	declare curNFT CURSOR FORWARD_ONLY FOR 
	select n.id, coinCode, unitsBrand, algorithm , unitsCount, nftDate
	from @nfts as n 
	
	open curNFT
	FETCH NEXT FROM curNFT into @nftID, @coinCode, @unitsBrand, @algorithm, @unitsCount, @nftDate
	WHILE @@FETCH_STATUS = 0
	BEGIN
		if @nftDate > @dt
		begin
			FETCH NEXT FROM curNFT into @nftID, @coinCode, @unitsBrand, @algorithm, @unitsCount, @nftDate
			continue
		end

		declare @poolID nvarchar(50), @poolType nvarchar(50), @poolAccountName nvarchar(50), @poolUserID nvarchar(50)
		declare @dailyProfit numeric(38,4)=null, @difficulty numeric(38,4)=null, @production numeric(38,4)=null, @activeUnits int=null
		declare @harvestData xml

		select @harvestData = harvestData from customerNft where id = @nftID 
		
		SELECT top 1 @poolID =n.value('(./accessKey/text())[1]','Varchar(50)'),
			@poolType = n.value('(./type/text())[1]','Varchar(50)'),
			@poolaccountName = n.value('(./accountName/text())[1]','Varchar(50)'),
			@pooluserID = n.value('(./userID/text())[1]','Varchar(50)')
		FROM @harvestData.nodes('/ArrayOfNFTHarvestData/NFTHarvestData') as a(n)
	
		if isnull(@breakdown,0) = 1
		begin
			select @dailyProfit = avg(dailyProfit),
				@difficulty = avg(difficulty)
			from globalStaffingLookup.dbo.blockchainStats
			where code = @coinCode
			and createDate >= @dt 
			and createDate < dateadd(day,1,@dt)
			group by code

			select @production = avg(hashrate)
			from nftMining.dbo.nftMiningStats 
			where nftID = @nftID 
			and stamp = @dt 
			and hashrate is not null
			and ( 
				(@algorithm = 'Scrypt' and @coinCode in ('LTC','DOGE')) 
				or ((@algorithm = 'SHA-256' and @coinCode = 'BTC')) 
				or ((@algorithm = 'Kadena' and @coinCode = 'KDA')) 
				or ((@algorithm = 'kHeavyHash' and @coinCode = 'KAS')) 
				)

			select @activeUnits = avg(activeMiners)
			from nftMining.dbo.nftMiningStats 
			where nftID = @nftID 
			and stamp = @dt 
			and hashrate is not null
		end
		else
		begin
			select @dailyProfit = null, @difficulty = null
			select @production = null
			select @activeUnits = null
		end


		declare @invoiced numeric(9,2) = null,  @received numeric(9,2)=null, @receivedCoin decimal(38,18)=null

		select 
			@invoiced = cast(sum(isnull(invoiced,0)) as numeric(9,2))
			,@received = cast(sum(isnull(received,0)) as numeric(9,2))
			,@receivedCoin = sum(isnull(receivedCoin,0))
			from @profits as p
			where p.nftID = @nftID and p.coinCode = @coinCode 
				and p.dt >= @dt
				and p.dt < dateadd(day,1,@dt)


		insert into @output (dt, nftName, unitType, coins, onlineUnits, offlineUnits, 
					fiatValue, receivedCoin, deposits, hostingFee, profit, 
					production, productionMeasure, dailyProfit, dailyProfitMeasure, difficulty, difficultyMeasure, poolURL)
		select @dt, @nftID, @unitsBrand, @coinCode, 
			@activeUnits,
			@unitsCount - @activeUnits,
			case when @receivedCoin > 0 then @received / @receivedCoin else null end,
			@receivedCoin, @received, @invoiced, @received - @invoiced,
			case when @coinCode in ('LTC','DOGE') then @production --production
				else @production / 1000
			end,
			case when @production is null then null when @coinCode in ('LTC','DOGE') then 'G' --production
				else 'T'
			end,
			case 
			when @dailyProfit / 1000000000000000 > .01 then @dailyProfit / 1000000000000000 --dailyProfit
				when @dailyProfit / 1000000000000 > .01 then @dailyProfit / 1000000000000
				when @dailyProfit / 1000000000 > .01 then @dailyProfit / 1000000000
				when @dailyProfit / 1000000 > .01 then @dailyProfit / 1000000
				when @dailyProfit is null then null
				else @dailyProfit / 1000
			end,
			case 
			when @dailyProfit / 1000000000000000 > .01 then 'P' --dailyProfitMeasure
				when @dailyProfit / 1000000000000 > .01 then 'T'
				when @dailyProfit / 1000000000 > .01 then 'G'
				when @dailyProfit / 1000000 > .01 then 'M'
				when @dailyProfit is null then null
				else 'K'
			end,
			case 
			when @difficulty / 1000000000000000 > .1 then @difficulty / 1000000000000000 --@difficulty
				when @difficulty / 1000000000000 > .1 then @difficulty / 1000000000000
				when @difficulty / 1000000000 > .1 then @difficulty / 1000000000
				when @difficulty / 1000000 > .1 then @difficulty / 1000000
				when @difficulty is null then null
				else @difficulty / 1000
			end,
			case 
			when @difficulty / 1000000000000000 > .1 then 'P' --difficultyMeasure
				when @difficulty / 1000000000000 > .1 then 'T'
				when @difficulty / 1000000000 > .1 then 'G'
				when @difficulty / 1000000 > .1 then 'M'
				when @difficulty is null then null
				else 'K'
			end,
			(
				select 
					'ID' =  n.value('(./type/text())[1]','Varchar(50)'),
					'Value' = case 
						when n.value('(./type/text())[1]','Varchar(50)') = 'eZil' then 'https://ezil.me/personal_stats?wallet=' + n.value('(./accessKey/text())[1]','Varchar(50)') + '&coin=etc&selectedPool=etc_zil&path=workers'
						when n.value('(./type/text())[1]','Varchar(50)') = 'viaBTC' then 'https://www.viabtc.net/observer/worker?access_key=' + n.value('(./accessKey/text())[1]','Varchar(50)') + '&coin=' + case when @coinCode = 'DOGE' then 'LTC' else @coinCode end
						when n.value('(./type/text())[1]','Varchar(50)') = 'F2Pool' then 'https://www.f2pool.com/mining-user/' + n.value('(./accessKey/text())[1]','Varchar(50)') + '?user_name=' + n.value('(./userID/text())[1]','Varchar(50)')
						when n.value('(./type/text())[1]','Varchar(50)') = 'Antpool' then 'https://www.antpool.com/observer?accessKey=' + n.value('(./accountName/text())[1]','Varchar(50)') + '&coinType=' + case when @coinCode = 'DOGE' then 'LTC' else @coinCode end + '&observerUserId=' + n.value('(./userID/text())[1]','Varchar(50)')
					end
				FROM @harvestData.nodes('/ArrayOfNFTHarvestData/NFTHarvestData') as a(n)
				FOR XML RAW ('DataItem'), ROOT ('ArrayOfDataItem'), ELEMENTS
			)
		
		select @outputId = SCOPE_IDENTITY()


		FETCH NEXT FROM curNFT into @nftID, @coinCode, @unitsBrand, @algorithm, @unitsCount, @nftDate
	END
	close curNFT
	deallocate curNFT
	


	select @dt = DATEADD(day,1,@dt)
END

if isnull(@breakdown,0) = 1
	select dt,'package' = nftName
	,'unitMining' = coins
	,'deposits USD' = format(deposits,'$###,###,##0.00')
	,'hostingFee' = format(hostingFee,'$###,###,##0.000')
	,'profit USD' = format(profit,'$###,###,##0.00')
	,'grossPerUnit' = format(case when onlineUnits > 0 then cast(deposits / onlineUnits as numeric(9,2)) else 0 end,'$###,###,##0.000')
	,'profitPerUnit' = format(case when onlineUnits > 0 then cast(profit / onlineUnits as numeric(9,2)) else 0 end,'$###,###,##0.000')
	,unitType
	,'unitsOnline' = onlineUnits
	,'unitsOffline' = offlineUnits
	,'totalHashrate' = format(production,'###,###,##0.0000')
	,'totalHashrateMeasure' = productionMeasure
	,'hashrateInsightUSD' = dailyProfit
	,'hashrateInsightMeasure' = dailyProfitMeasure
	,'hashrateDifficulty' = difficulty
	,'hashrateDifficultyMeasure' = difficultyMeasure
	,'coin USD Value'=format(fiatValue, '$###,###,##0.000')
	,'coin deposit'=format(receivedCoin ,'###,###,###,##0.00000')
	,poolURL
	from @output 
	where deposits is not null or production is not null
	order by dt,nftName,coins 
else
	select dt
		,'deposits USD' = cast(sum(deposits) as numeric(9,2))
		,'hostingFee' = cast(sum(hostingFee) as numeric(9,2))
		,'net profit' = cast(sum(deposits) - sum(hostingFee) as numeric(9,2))
	from @output 
	group by dt
	order by dt
GO

ALTER proc [dbo].[spGetNFTHarvestData]
as
select n.id,n.harvestData
from customerNft n
where n.harvestData is not null 
and n.id in (select distinct nftID from customerNftAsset where deleteDate is null)
and n.startDate < getdate()
and (n.pauseDate is null or n.pauseDate > dateadd(day,-2,getdate()))

select a.nftid, 
	'coin' = case when a.algorithm = 'Scrypt' then 'LTC' when a.algorithm = 'Kadena' then 'KDA' when a.algorithm = 'Etchash' then 'ZIL' when a.algorithm = 'kHeavyHash' then 'KAS' else 'BTC' end 
from customerNft n inner join customerNftAsset a on n.id = a.nftID 
where n.harvestData is not null 
and a.deleteDate is null
and n.startDate < getdate()
and (n.pauseDate is null or n.pauseDate > dateadd(day,-2,getdate()))
group by  a.nftid, case when a.algorithm = 'Scrypt' then 'LTC' when a.algorithm = 'Kadena' then 'KDA' when a.algorithm = 'Etchash' then 'ZIL' when a.algorithm = 'kHeavyHash' then 'KAS' else 'BTC' end 
GO

ALTER proc [dbo].[spGetAddresses]
@customerID int
as
	declare @used table (id int, lastTransactionDt datetime)

	insert into @used 
	select a.id,
		max(t.createDate)
	from [customerAddress] a
		left join destinationProfile p on p.addressID = a.id
		left join transactions t on t.destinationProfileID = p.id 
	where a.deleteDate is null 
	and a.customerID = @customerID 
	and t.confirmStatus = 2
	and t.type in (5,6)
	group by a.id


	SELECT a.[id]
		  ,a.[company]
		  ,a.[address1]
		  ,a.[address2]
		  ,a.[city]
		  ,a.[state]
		  ,a.[zip]
		  ,a.[country]
		  ,a.[name]
		  ,a.[phone]
		  ,a.[createDate]
		  ,[type]
		  ,[accountingVendor]
		  ,[accountingCategory]
		  ,categoryID 
		  ,a.[emailAddress]
		  ,a.ein 
		  ,[triggerID]
		  ,linkedCustomerID 
		  ,a.tag
		  ,u.lastTransactionDt 
	  FROM [dbo].[customerAddress] a 
		inner join customer c on c.id = a.customerID 
		left join @used u on u.id = a.id 
	where a.deleteDate is null 
		and c.id = @customerID 
		and (isnull(c.publicInvoice,0) = 1 or a.type = 1)
	order by a.name
GO

ALTER proc [dbo].[spSaveAddress]
	@id int = null,
	@customerID int = null,
    @company nvarchar(50) = null,
	@address1 nvarchar(50) = null,
	@address2 nvarchar(50) = null,
	@city nvarchar(50) = null,
	@state nvarchar(50) = null,
	@zip nvarchar(50) = null,
	@country nvarchar(50) = null,
	@name nvarchar(50) = null,
    @phone nvarchar(50) = null,
	@type int,
	@accountingVendor nvarchar(50) = null,
	@accountingCategory nvarchar(50) = null,
	@categoryID int = null,
	@emailAddress nvarchar(100) = null,
	@ein nvarchar(50) = null,
	@triggerID int = null,
	@createBy int = null,
	@linkedCustomerID int = null,
	@tag nvarchar(50) = null
as
	if @type <= 0
	begin
		if exists(select 1 from destinationProfile where locked = 1 and deleteDate is null and (addressID = @id or publicAddressID = @id))
			THROW 50000,'UVE:Recipient mapped to locked profile',1

		if exists(select 1 from payoutInvoice where addressID = @id and deleteDate is null and publicInvoiceID is not null)
			THROW 50000,'UVE:One of the invoices attached to Recipient',1


		update [customerAddress] set deleteDate = getdate(), updateby = @createBy, updateDate=getdate()  where id = @id
	end
	else if @id <= 0
	begin
		INSERT INTO [dbo].[customerAddress]
           ([customerID]
           ,[company]
           ,[address1]
           ,[address2]
           ,[city]
           ,[state]
           ,[zip]
           ,[country]
           ,[name]
           ,[phone]
           ,[createDate]
           ,[createBy]
           ,[type]
           ,[accountingVendor]
           ,[accountingCategory]
		   ,categoryID 
		   ,emailAddress 
		   ,ein
		   ,triggerID 
		   ,updateBy
		   ,updateDate 
		   ,linkedCustomerID
		   ,tag)
		select
			@customerID,
			@company, 
			@address1,
			@address2,
			@city,
			@state,
			@zip,
			@country,
			@name,
			@phone,
			getdate(),
			@createBy,
			@type,
			@accountingVendor,
			@accountingCategory,
			@categoryID,
			@emailAddress,
			@ein,
			@triggerID, 
			@createBy,
			getdate(),
			@linkedCustomerID,
			@tag

		select @id = SCOPE_IDENTITY()
	end
	else
		UPDATE [dbo].[customerAddress]
		   SET [company] = @company 
			  ,[address1] = @address1 
			  ,[address2] = @address2 
			  ,[city] = @city 
			  ,[state] = @state 
			  ,[zip] = @zip 
			  ,[country] = @country 
			  ,[name] = @name 
			  ,[phone] = @phone 
			  ,[updateDate] = GETDATE() 
			  ,[updateBy] = @createBy 
			  ,[type] = @type 
			  ,[accountingVendor] = @accountingVendor 
			  ,[accountingCategory] = @accountingCategory
			  ,[categoryID] = @categoryID
			  ,[emailAddress] = @emailAddress
			  ,[ein] = @ein
			  ,[triggerID] = @triggerID 
			  ,linkedCustomerID = isnull(@linkedCustomerID,linkedCustomerID)
			  ,tag = isnull(@tag,tag)
		WHERE id = @id 

	select 'id' = @id
GO

create or alter procedure spGetConsolidationLosses
as
	select * from consolidationLosses 
	where considered =0
go

create or alter procedure spSaveConsolidationLosses
	@id int=-1,
	@consolidationID int=null,
	@transactionID int=null,
	@bbBookID int=null,
	@considered bit=0,
	@consideredIDs varchar(max)=null,
	@reserveID int,
	@amount money
as
	if @id<=0
	begin
		begin transaction
		insert consolidationLosses(
			dt,
			consolidationID,
			transactionID,
			reserveID,
			lossAmount,
			bbBookID,
			considered)
		select
			getdate(),
			@consolidationID,
			@transactionID,
			@reserveID,
			@amount,
			@bbBookID,
			@considered;
		select SCOPE_IDENTITY() id
		if @consideredIDs is not null
			update consolidationLosses
			set considered=1
			where id in (select value from string_split(@consideredIDs,','))
		commit transaction
	end
	else
	begin
		update consolidationLosses
		set consolidationID = isnull(@consolidationID,consolidationID),
			transactionID = isnull(@transactionID,transactionID),
			reserveID = @reserveID, 
			lossAmount = @amount,
			bbBookID = isnull(@bbBookID,bbBookID),
			considered = @considered 
		where id=@id
		select id from consolidationLosses where id=@id
	end
go
create or ALTER PROCEDURE [dbo].[spConfirmConsolidationTransactionV2] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY
	   ,@tokenId INT
	   ,@direction SMALLINT
	   ,@splitAmount INT
	   ,@toWalletId INT;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
	   ,@toWalletId = ct.toWalletId
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	if @confirmStatus =2 and not exists(select top 1 1 from consolidationLosses where consolidationID=@id)
	begin
		
		insert consolidationLosses(dt,consolidationID,transactionID,reserveID,lossAmount,considered)
		select getdate(),c.id,t.id,c.reserveID,isnull(t.toAmountFiat,0) + isnull(f.spent,0) - isnull(t.fromAmountFiat,0),0
		from consolidationTransaction c 
		inner join transactions t on c.transactionId =t.id
		left outer join (select transactionID, sum(spent) spent from transactionFees group by transactionID) f on f.transactionID = t.id
		where c.id=@id

	end

	IF @ctConfirmStatus = 2 OR @ctConfirmStatus = 3
	BEGIN
		RETURN 0
    END


    SELECT @feeAmountFiat = ISNULL(SUM(-amount), 0)
    FROM dbo.transactionFees
    WHERE transactionID = @transactionID;

    UPDATE ct
    SET ct.confirmStatus = CASE WHEN tx.confirmStatus = 2 THEN 2 ELSE 3 END
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       --,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2 AND @toWalletId > 0
    BEGIN
		DELETE FROM dbo.reservePoolSettlementV2 WHERE documentTypeId = 1 AND documentId = @id

        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

		SELECT @direction = CASE
					WHEN etTo.coinCode = 'USDC' THEN
							1 --sell
						ELSE
							0 --buy
					END,
				@tokenId = CASE
					WHEN etTo.coinCode = 'USDC' THEN
						etFrom.id
					ELSE
						etTo.id
					END,
				--if no conversion, add half of amount to buy and sell
				@splitAmount = CASE WHEN etTo.id = etFrom.id THEN 2 ELSE 1 END
		FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN dbo.customerReserveWallet crwFrom ON crwFrom.id = ct.fromWalletId
			INNER JOIN dbo.etherToken etFrom ON etFrom.coinCode = crwFrom.coinCode AND etFrom.network = crwFrom.network
			INNER JOIN dbo.customerReserveWallet crwTo ON crwTo.id = ct.toWalletId
			INNER JOIN dbo.etherToken etTo ON etTo.coinCode = crwTo.coinCode AND etTo.network = crwTo.network
		WHERE ct.id = @id;

		INSERT INTO dbo.reservePoolSettlementV2
		(
		    reserveId,
		    isIncome,
		    date,
		    documentTypeId,
		    documentId,
		    tokenId,
		    amountCoin,
		    amountFiat,
		    feeAmountFiat,
		    direction --buy (USDC->XXX) - 0, sell - 1 (XXX->USDC)
		)
		SELECT ct.reserveId
		    ,1
		    ,GETDATE()
		    ,1
		    ,@id
		    ,@tokenId
		    ,CASE WHEN @direction = 0 THEN tx.toAmount ELSE tx.fromAmount END
		    ,tx.toAmountFiat
		    ,@feeAmountFiat / CONVERT(FLOAT, @splitAmount)
		    ,ABS(@direction - r.v)
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN (SELECT 0 AS v UNION ALL SELECT 1) r ON 1 = 1
        WHERE ct.id = @id
		--if we have @splitAmount = 2, add 2 lines
		AND (r.v < @splitAmount)

    END;
END;
GO

ALTER proc [dbo].[spGetThemes]
as
select t.*, 
	'serviceWallet' = appService.bankID,
	'feeServiceWallet' = appFee.bankID, 
	c.reserveID,
	c.defiReserveID
from theme t 
	inner join customer c on c.id = t.masterCustomerID 
	inner join vCustomerApp appService on appService.groupID = t.serviceAppGroupID 
	inner join vCustomerApp appFee on appFee.groupID = t.feeServiceAppGroupID 
GO

CREATE OR ALTER PROCEDURE [dbo].[spGetBBRestV3]
    @coinCode AS NVARCHAR(10) = NULL,
	@poolId AS INTEGER = 0
AS
BEGIN

;WITH ct AS
(
	SELECT bt.appID, MAX(bt.id) id FROM dbo.customerWalletBalanceTracking bt with (nolock) 
	GROUP BY bt.appID
),
--latest customerWalletBalanceTracking record per customerApp
wbt AS
(
	SELECT t.* FROM dbo.customerWalletBalanceTracking t with (nolock)
	INNER JOIN ct ON ct.id = t.id
),
--find pendingBalance (outgoing BB) amount that is not reflected in blockchainBalance yet
pb AS
(
	SELECT a.id appId, SUM(td.fromAmount / POWER(CAST(10.0 AS DECIMAL(36,18)), et.decimals)) AS amountPending FROM dbo.vCustomerApp a with (nolock)
	INNER JOIN wbt ON wbt.appID = a.id
	INNER JOIN dbo.etherToken et ON et.coinCode=a.bankName AND et.network=a.network
	INNER JOIN dbo.transactionDetails td  with (nolock) ON td.fromWallet=a.bbWallet AND td.fromCoinCode=et.bbCoinCode AND td.blockNumber > wbt.lastBlockNumber -- AND td.status = 2 --exclude this filter, because its not updated!
	INNER JOIN dbo.transactions t  with (nolock) ON t.id = td.transactionID
	WHERE t.customerID = a.customerID
	GROUP BY a.id
)
SELECT bankName AS CoinCode, SUM(blockchainBalance) - SUM(d.AmountPending) AS BalanceRest, SUM(d.AmountPending) AS SumPending, poolId, d.network
FROM (SELECT a.bankName, a.network, wbt.blockchainBalance, ISNULL(pb.amountPending, 0.0) AS AmountPending, CASE WHEN a.providerId = 1 THEN 2 ELSE c.reserveID END AS poolId  FROM dbo.vCustomerApp a with (nolock) 
INNER JOIN wbt ON wbt.appID = a.id
INNER JOIN dbo.customer c ON c.id=a.customerID
LEFT JOIN pb ON pb.appId=a.id
where a.bbWallet IS NOT NULL) d
WHERE (bankName = @coinCode OR @coinCode IS NULL)
	  AND (poolId = @poolId OR @poolId = 0)
GROUP BY bankName, d.network, poolId;


/*
SELECT bankName AS CoinCode, SUM(blockchainBalance) AS BalanceRest, poolId 
FROM ( SELECT a.id,a.bankID,a.bbWallet, a.bankName,t.blockchainBalance, t. dbBalance, t.dbPending, t.isGood, CASE WHEN a.providerId = 1 THEN 2 ELSE 1 END AS poolId 
	   FROM vCustomerApp a
	   INNER JOIN ( SELECT tt.* 
				    FROM customerWalletBalanceTracking tt 
					INNER JOIN ( SELECT MAX(id) maxid, appID 
								 FROM customerWalletBalanceTracking 
								 GROUP BY appid) m 
					ON tt.id=m.maxid) t 
	    ON a.id=t.appID
WHERE bbWallet IS NOT NULL
) d
WHERE (bankName = @coinCode OR @coinCode IS NULL)
	  AND (poolId = @poolId OR @poolId = 0)
GROUP BY bankName, poolId
*/
END

GO

ALTER proc [dbo].[spSaveTransactionDetail]	
@id int = null,
@transactionID int = null,
@intermediateID int = NULL,
@reserveID int = NULL,
@investID int = NULL,
@txID nvarchar(300) = NULL,
@rawTx nvarchar(max) = NULL,
@fromWallet nvarchar(100) = NULL,
@toWallet nvarchar(100) = NULL,
@fromCoinCode nvarchar(20) = NULL,
@fromAmount decimal(38,0) = NULL,
@gasLimit decimal(38, 0) = NULL,
@gasPrice decimal(38, 0) = NULL,
@gasUsed decimal(38, 18) = NULL,
@gasFiat money = null,
@nonce decimal(38, 0) = NULL,
@isGas bit = NULL,
@status int = null,
@groupID nvarchar(50) = null,
@pkID nvarchar(500) = null,
@skID nvarchar(500) = null,
@lastError nvarchar(max) = NULL,
@network NVARCHAR(10) = NULL,
@blockNumber BIGINT = NULL,
@updateOnly BIT = 0,
@allowDecrease BIT = 0,
@signStatus tinyint = 0
as

BEGIN

IF isnull(@id,0) <= 0 AND @txID	IS NOT NULL
BEGIN
	SELECT @id = d.id FROM dbo.transactionDetails d with (nolock) WHERE d.txID = @txID and (isnull(@txID,'') != '' or d.transactionID = @transactionID) AND d.network = @network AND d.toWallet = @toWallet AND d.fromWallet = @fromWallet and isnull(d.status,0) <> 1
	IF @id IS NULL AND @updateOnly = 1
		RETURN
END

if isnull(@id,0) <= 0
begin
	if @rawTx is NULL AND NOT @updateOnly = 1
		THROW 50000,'RawTx must exist',1

	insert into transactionDetails (dt,transactionID,intermediateID,reserveID,investID,txID,rawTx,fromWallet,toWallet,fromCoinCode,fromAmount,gasLimit,gasPrice,gasused,gasFiat,nonce,isGas,groupID,pkID,skID,lastError,network,blockNumber, allowDecrease, signStatus)
	select getdate(),
		@transactionID,
		@intermediateID,
		@reserveID,
		@investID,
		@txID,
		@rawTx, 
		@fromWallet,
		@toWallet,
		@fromCoinCode,
		@fromAmount,
		@gasLimit,
		@gasPrice,
		@gasUsed,
		@gasFiat, 
		@nonce,
		@isGas,
		@groupID,
		@pkID,
		@skID,
		@lastError,
		@network,
		@blockNumber,
		@allowDecrease,
		@signStatus
	set @id = SCOPE_IDENTITY()

	update transactionDetails set
		status = 1 --cancel
		,lastError = null
		,gasPrice = case when gasPrice >= @gasPrice then @gasPrice-1 else gasPrice end
	from transactionDetails
	where fromWallet = @fromWallet 
		and ((nonce = @nonce and nonce>0) or 
			(nonce=0 and transactionID=@transactionID and fromAmount = @fromAmount and fromCoinCode = @fromCoinCode and network = @network and isnull(groupID,'')=isnull(@groupID,''))
			) 
		and status is null 
		and id < @id

	if isnull(@isGas,0) = 0
	begin
		update transactions set
			txID = @txID 
		where id = @transactionID 

		if @reserveID > 0
			update reserveTransactions set
				txID = @txID 
			where id= @reserveID
		if @intermediateID > 0
			update intermediateTransaction set
				txID = @txID 
			where id = @intermediateID 
		if @investID > 0
			update investTransaction set
				txID = @txID 
			where id = @investID 
	end
end
else
	update transactionDetails set 
		status = isnull(@status,status)
		,lastError = @lastError
		,blockNumber = ISNULL(@blockNumber, blockNumber)
		,gasused = isnull(@gasUsed,gasused)
		,gasFiat = isnull(@gasFiat,gasfiat)  
		,gasLimit = isnull(@gaslimit,gasLimit)
		,gasprice = isnull(@gasPrice,gasPrice)
		,rawTx = case when isnull(@signStatus,0)=0 then rawTx else isnull(@rawTx,rawTx) end
		,txID = isnull(@txID,txID) 
		,signStatus = case when isnull(@signStatus,0)=0 then signStatus else @signStatus end
	where id = @id


if @status is not null
begin
	--update transactionDetails set
	--	status = 1,
	--	gasused = isnull(@gasUsed,gasused),
	--	gasFiat = isnull(@gasFiat,gasfiat)  
	--from transactionDetails d inner join (select fromwallet,nonce 
	--										from transactionDetails  with (nolock)
	--										where id = @id) as data on d.fromWallet = data.fromWallet and d.nonce = data.nonce 
	--where d.status is null

	if @status = 2
	begin
		--update transactionDetails set
		--	gasused = isnull(@gasUsed,gasused),
		--	gasFiat = isnull(@gasFiat,gasfiat)  
		--where id = @id and (@gasUsed is not null or @gasFiat is not null)

		declare @tID int, @trID int, @tiID int, @iID int, @newTxID nvarchar(500)
		select @tID = transactionID , @trID = reserveID, @tiID = intermediateID, @iID = investID, @newTxID = txID 
					from transactionDetails d  with (nolock)
					where id = @id
					and isnull(isGas,0)=0

		if isnull(@iID,0) > 0
			update investTransaction set
				txID = @newTxID
			where id = @iID 
		else if isnull(@tiID,0) > 0
			update intermediateTransaction set
				txID = @newTxID,
				confirmStatus = 2
			where id = @tiID 
		else if isnull(@trID,0) > 0
			update reserveTransactions set
				txID = @newTxID,
				confirmStatus = 2 
			where id = @trID 
		else if isnull(@tid,0) > 0
			update transactions set
				txID = @newTxID 
			where id = @tID 
	end
end
--else
--	update transactionDetails set
--		gasLimit = isnull(@gaslimit,gasLimit),
--		gasprice = isnull(@gasPrice,gasPrice)
-- 	where id = @id


select d.*, t.customerID, t.transactionSpeeed, c.fiatCode 
from transactionDetails d with (nolock)
left join transactions t with (nolock) on d.transactionID = t.id
	left join customer c on t.customerID = c.id
where d.id = @id

END
GO

ALTER PROCEDURE [dbo].[spGetReserveWalletsAwaitingRefresh] @network NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
	DECLARE @cutoffDate datetime = DATEADD(DAY, -3, GETDATE())
    
	SELECT DISTINCT
           w.*
    FROM dbo.customerReserveWallet w
        INNER JOIN dbo.transactionDetails d
            ON w.coinCode = d.fromCoinCode
               AND
               (
                   w.address = d.fromWallet
                   OR w.address = d.toWallet
               )
    WHERE d.network = @network
          AND d.dt >= @cutoffDate
          AND ISNULL(d.blockNumber, 0) > ISNULL(w.balanceBlock, 0)
	UNION    
	SELECT w.* FROM dbo.customerReserveWallet w
    	LEFT JOIN dbo.reserveTransactions rt
		ON rt.reserveWalletID = w.id AND rt.confirmDate > w.balanceLastCheck AND rt.confirmDate>=@cutoffDate
    WHERE w.network = @network
		AND (rt.confirmDate > w.balanceLastCheck)
END
GO

create or alter proc spGetArchiveAppsData
	@customerID int,
	@network nvarchar(10) = null,
	@customerAppID int = NULL,
	@fromDate datetime = NULL
as
	SELECT app.id,
       MAX(atr.blockNum) AS maxBlockNum,
       SUM(CASE WHEN t.confirmStatus NOT IN (2, 3) THEN 1 ELSE 0 END) AS unfinishedCount,
	   MAX(t.createDate) as maxCreateDate
	FROM archiveTransactions AS atr
		JOIN transactions AS t ON atr.transactionID = t.ID
		JOIN customerApp as app on atr.customerAppID = app.id
	WHERE app.customerID = @customerID
	  AND (@network IS NULL OR app.network like @network)
	  AND (@customerAppID IS NULL OR atr.customerAppID = @customerAppID)
	  AND (
		(
			@fromDate IS NULL AND t.createDate >= ISNULL(app.archiveLastTransferDate, app.archiveDate)
		)
		OR t.createDate >= @fromDate
	  )
	GROUP BY app.id
GO

create or alter proc spCreateArchiveTransaction
	@customerID int,
	@archAppID int,
	@blockNum bigint,
	@fromWallet nvarchar(50) = null,
	@toWallet nvarchar(600) = null,
	@coinCode nvarchar(20) = null,
	@network nvarchar(10) = null,
	@destinationProfileID int = null,
	@fromWalletBB nvarchar(100) = null, 
	@toWalletBB nvarchar(100) = null
as
begin try
	begin transaction
		declare @confirmDate datetime = getdate()
		EXEC dbo.spSaveTransaction @id = -1
           ,@customerID = @customerID
		   ,@createBy = null
           ,@confirmStatus = 1
           ,@confirmDate = @confirmDate
		   ,@fromWallet = @fromWallet
           ,@toWallet = @toWallet
		   ,@fromCoinCode = @coinCode
           ,@toCoinCode = @coinCode
		   ,@network = @network
		   ,@fromNetwork = @network
		   ,@fromAmount = -100
           ,@fromAmountFixed = 1
		   ,@type = 9
		   ,@destinationProfileID = @destinationProfileID
           ,@transactionSpeeed = 3
           ,@fromWalletBB = @fromWalletBB
           ,@toWalletBB = @toWalletBB

		declare @transactionID int
		select top 1 @transactionID=id from transactions where confirmDate = @confirmDate and fromWallet = @fromWallet
		INSERT INTO archiveTransactions (transactionID, customerAppID, blockNum)
		VALUES (@transactionID, @archAppID, @blockNum);
	commit transaction
end try
begin catch
	rollback;
	throw
end catch
GO

ALTER proc [dbo].[spGetNFTMiningStatsByGroup]
@type int,
@assetIDs nvarchar(max)
as

declare @aids table (id int)
insert into @aids select value from string_split(@assetIDs,',')

if @type=1 --hourly
	select stamp, avg(hashrate) 'hashrate', min(minHashrate) 'minHashrate', sum(activeMiners) 'activeMiners'
		,'rejectRate' = convert(decimal(10,3),max(rejectrate))
		,'kwUsed' = cast(sum(kwUsed) as int)
	from (
		select a.id,
			'stamp' = stamp, 
			'hashrate' = avg(isnull(hourHashratedec,0)), 
			'minHashrate' = min(hourHashratedec),
			'activeMiners' =  min(case when activestatus in (1,2) then 1 else 0 end),
			'rejectRate' = convert(decimal(10,3),max(rejectrate)),
			'kWused' = 
					iif(avg(isnull(hourHashratedec,0)) > avg(a.output),avg(a.output),avg(isnull(hourHashratedec,0))) * 100 / avg(a.output)
					* avg(a.[power]) / 100
		from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) inner join customerNftAsset a on a.id = w.assetID 
			inner join @aids as ids on a.id = ids.id
		where stamp >= dateadd(HOUR,-72,getdate())
		group by a.id,stamp
		) as data
	group by stamp
	order by stamp
else if @type=2 --daily
	select stamp, avg(hashrate) 'hashrate', min(minHashrate) 'minHashrate', sum(activeMiners) 'activeMiners'
		,'rejectRate' = convert(decimal(10,3),max(rejectrate))
		,'kwUsed' = cast(sum(kwUsed) as int) * 24
	from (
		select a.id,
			'stamp' = convert(datetime,convert(date,stamp)), 
			'hashrate' = avg(isnull(hourHashratedec,0)), 
			'minHashrate' = min(hourHashrateDec),
			'activeMiners' =  min(case when activestatus in (1,2) then 1 else 0 end),
			'rejectRate' = convert(decimal(10,3),max(rejectrate)),
			'kWused' = 
					iif(avg(isnull(hourHashratedec,0)) > avg(a.output),avg(a.output),avg(isnull(hourHashratedec,0))) * 100 / avg(a.output)
					* avg(a.[power]) / 100
		from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) inner join customerNftAsset a on a.id = w.assetID 
			inner join @aids as ids on a.id = ids.id
		where stamp >= dateadd(DAY,-72,getdate())
		group by a.id, convert(datetime,convert(date,stamp))
		) as data
	group by stamp
	order by stamp
GO

ALTER proc [dbo].[spGetNFTMiningStats]
@nftID int = null,
@appID int = null,
@customerID int = null,
@type int,
@includeAssets bit = null
as

if @nftID is null
	select @nftID = nftID
	from customerAppNft 
	where customerID = @customerID and appID = @appID 

select top 1 @nftID 'nftID', stamp, hashrate,activeMiners,inactiveWorkers 
	from nftMining.dbo.nftMiningStats with (NOLOCK)
	where nftID = @nftID
	and hashrate is not null
	order by id desc

if @type=1 --hourly
begin
	select stamp, 'hashrate' = isnull(avg(hashrate),0),'activeMiners' = floor(avg(convert(decimal(6,1),activeMiners)))
		,'rejectRate' = isnull(convert(decimal(10,3),max(rejectrate)),0)
		,'kWused' = floor(				
					iif(avg(isnull(hashrate,0)) > max(ot),max(ot),avg(isnull(hashrate,0))) * 100 / max(ot)
					* max(pw) / 100)
	from nftMining.dbo.nftMiningStats as s with (NOLOCK)
		inner join (select nftid, 'pw' = sum([power]), 'ot' = sum(output) 
					from customerNftAsset
					where nftID = @nftID and deleteDate is null group by nftID) as a on s.nftID = a.nftID 	
	where s.nftID = @nftID 
	and stamp >= dateadd(HOUR,-72,getdate())
	--and hashrate is not null
	group by stamp
	order by stamp
end
else if @type=2 --daily
begin
	select 'stamp' = convert(datetime,convert(date,stamp)), 'hashrate' = isnull(avg(hashrate),0),'activeMiners' = floor(avg(convert(decimal(6,1),activeMiners)))
		,'rejectRate' = isnull(convert(decimal(10,3),max(rejectrate)),0)
		,'kWused' = floor(				
					iif(avg(isnull(hashrate,0)) > max(ot),max(ot),avg(isnull(hashrate,0))) * 100 / max(ot)
					* max(pw) / 100) * 24
	from nftMining.dbo.nftMiningStats as s with (NOLOCK)
		inner join (select nftid, 'pw' = sum([power]), 'ot' = sum(output) 
					from customerNftAsset
					where nftID = @nftID and deleteDate is null group by nftID) as a on s.nftID = a.nftID 	
	where s.nftID = @nftID 
	and stamp >= dateadd(month,-2,getdate())
	--and hashrate is not null
	group by convert(datetime,convert(date,stamp))
	order by convert(datetime,convert(date,stamp))
end

--latest hashrates by worker
select w.createDate,a.id,'workerName' = a.internalName,w.minHashrate, w.hourHashrate 
from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK)
	inner join (select assetID, max(id) 'id' 
				from nftMining.dbo.nftMininStatsWorkers with (NOLOCK)
				where nftID = @nftID 
				group by assetID) as wData on w.id = wData.id
	inner join customerNftAsset a on a.id = w.assetID
where a.deleteDate is null
and 1=0

--hashrate by worker
select stamp, a.id, 'workerName' = a.internalName,  'hashrate' = avg(hourHashrate)
from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) inner join customerNftAsset a on a.id = w.assetID 
where w.nftID = @nftID 
and stamp >= dateadd(HOUR,-72,getdate())
and @includeAssets = 1
group by  a.id,a.internalName, stamp
order by  a.internalName, stamp
GO

ALTER proc [dbo].[spGetNFTLocationHeatmap]
@reportType int,
@locationID int,
@fromDt datetime = null,
@toDt datetime = null
as

select @fromDt = isnull(@fromDt, DATEADD(month,-1,getdate())), @toDt = isnull(@toDt, getdate())
if @toDt > getdate()
	select @toDt = getdate()

if @reportType = 1 --hashrate
	select a.address, 'value' = round(avg(isnull(hourHashrate / 1000000000000,0)),3),
		'level' = case 
					when round(avg(isnull(hourHashrate / 1000000000000,0)),3) /a.output >= .9 then 10
					when round(avg(isnull(hourHashrate / 1000000000000,0)),3) /a.output >= .8 then 9
					when round(avg(isnull(hourHashrate / 1000000000000,0)),3) /a.output >= .7 then 7
					when round(avg(isnull(hourHashrate / 1000000000000,0)),3) /a.output >= .5 then 5
					when round(avg(isnull(hourHashrate / 1000000000000,0)),3) /a.output >= .2 then 3
					when round(avg(isnull(hourHashrate / 1000000000000,0)),3) /a.output > 0 then 2
					else 1
				end
	From customerNft n inner join customerNftLocation l on l.id = n.locationID 
		inner join customerNftAsset a on n.id = a.nftID 
		inner join nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) on a.id = w.assetID
	where a.deleteDate is null
	and locationID = @locationID 
	and stamp >= @fromDt and stamp < @toDt 
	and a.address is not null
	group by a.address,a.output 
else if @reportType = 2 --uptime
begin
	;with cte as
	(
		select assetID,'down'= max(uptimeMinutes),'up'=0,stamp
			from nftMining.dbo.nftMininStatsWorkers with (NOLOCK) 
			where stamp >= @fromDt and stamp < @toDt
			and upTimeMinutes <= 0
			group by assetID, stamp
		union
		select assetID,'down'= 0,'up'=max(uptimeMinutes),stamp
			from nftMining.dbo.nftMininStatsWorkers with (NOLOCK) 
			where stamp >= @fromDt and stamp < @toDt
			and upTimeMinutes > 0
			group by assetID, stamp
	)
	select a.address, 'value' = sum(w.uptime),
		'level' = case 
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) >= .9 then 10
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) >= .8 then 9
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) >= .7 then 7
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) >= .5 then 6
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) >= .4 then 5
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) >= .3 then 4
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) >= .15 then 3
					when cast(sum(w.uptime) as decimal(10,3)) / DATEDIFF(minute,@fromDt,@toDt) > 0 then 2
					else 1
				end
	From customerNft n inner join customerNftLocation l on l.id = n.locationID 
		inner join customerNftAsset a on n.id = a.nftID 
		inner join (select assetID, 'uptime' =
					case 
						when min(down) <= -60 then -60 
						when max(up) >= 60 then 60
						when max(up) - min(down) < -60 then -60
						when max(up) - min(down) > 60 then 60
						else max(up) - min(down)
					end , stamp
					from cte  
					group by assetID, stamp) w on a.id = w.assetID
	where a.deleteDate is null
	and locationID = @locationID 
	and a.address is not null
	group by a.address 
end
else if @reportType = 3 --interruptions
	select a.address, 'value' = sum(case when w.activeStatus in(3,4) then 1 else 0 end),
		'level' = case 
					when sum(case when w.activeStatus in(3,4) then 1 else 0 end) = 0 then 10
					when sum(case when w.activeStatus in(3,4) then 1 else 0 end) < 2 then 9
					when sum(case when w.activeStatus in(3,4) then 1 else 0 end) < 5 then 5
					when sum(case when w.activeStatus in(3,4) then 1 else 0 end) < 10 then 3
					else 1
				end
	From customerNft n inner join customerNftLocation l on l.id = n.locationID 
		inner join customerNftAsset a on n.id = a.nftID 
		inner join (select assetID, activeStatus  
					from nftMining.dbo.nftMininStatsWorkers  with (NOLOCK)
					where stamp >= @fromDt and stamp < @toDt 
					group by assetID, stamp,activeStatus ) w on a.id = w.assetID
	where a.deleteDate is null
	and locationID = @locationID 
	and a.address is not null
	group by a.address 
else if @reportType = 4 --tasks
	select a.address, 'value' = count(t.id),
		'level' = case 
					when count(t.id) = 0 then 10
					when count(t.id) < 2 then 9
					when count(t.id) < 5 then 5
					when count(t.id) < 10 then 3
					else 1
				end
	From customerNft n inner join customerNftLocation l on l.id = n.locationID 
		inner join customerNftAsset a on n.id = a.nftID 
		left join helpDeskTasks t on a.id = t.assetID 
	where a.deleteDate is null
	and locationID = @locationID 
	and t.createDate >= @fromDt and t.createDate < @toDt 
	and a.address is not null
	group by a.address 
else if @reportType = 5 --online
	select a.address, 'value' = sum(case when wShort.upTimeMinutes > 0 then 1 else 0 end),
		'level' = case 
					when sum(case when wShort.upTimeMinutes > 0 then 1 else 0 end) = 1 then 10
					else 1
				end
	From customerNft n inner join customerNftLocation l on l.id = n.locationID 
		inner join customerNftAsset a on n.id = a.nftID 
		left join (select assetID, max(createDate) dt from nftMining.dbo.nftMininStatsWorkers with (NOLOCK) where stamp >= @fromDt and stamp < @toDt group by assetID) as wShortPrep on a.id = wShortPrep.assetID
		left join nftMining.dbo.nftMininStatsWorkers wShort with (NOLOCK) on wShort.createDate = wShortPrep.dt and wShort.assetID = wShortPrep.assetID and a.id = wShort.assetID  
	where a.deleteDate is null
	and locationID = @locationID 
	and a.address is not null
	group by a.address 
GO

CREATE or aLTER proc [dbo].[spGetReportNFTIncomeByPO] 
	@startDate datetime,
	@endDate datetime,
	@algorithm nvarchar(20),
	@clientCustomerID int
as

declare @algo table (type nvarchar(20))
insert into @algo select value from string_split(@algorithm,',')


--nft data
declare @nftApps table (id int, coinCode nvarchar(10), algo nvarchar(20))
declare @nftIds table (id int)
insert into @nftApps 
select n.id, appD.bankName, max(a.algorithm) 
from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
	inner join customerNftAsset a on n.id = a.nftID
	inner join customerNftDepositApps d on n.id = d.nftID 
	inner join customerApp appD on appD.id = d.depositAppID 
	inner join @algo as al on al.type = a.algorithm
where appN.customerID = @clientCustomerID
and n.harvestData is not null
and (
		(al.type = 'Scrypt' and appD.bankName in ('LTC','DOGE'))
		or (al.type = 'SHA-256' and appD.bankName in ('BTC'))
		or (al.type = 'Etchash' and appD.bankName in ('ETC','ZIL'))
	)
group by n.id, appD.bankName 


insert into @nftIds select distinct id from @nftApps 


--worker start data
	--select assetID, min(stamp) 'stamp'
	--into #workers
	--from nftMining.dbo.nftMininStatsWorkers w  inner join @nftIds n on w.nftID = n.id 
	--where hourHashrate > 0
	--group by assetID 
select a.id 'assetID', cast(isnull(purchaseDate,createdate) as date) 'stamp'
into #workers
from customerNftAsset a inner join @nftIds n on a.nftID = n.id



declare @prep table (id int identity(1,1), purchaseDate datetime, purchasePO nvarchar(50), outputMax decimal(20,4), outputUsed  decimal(20,4))
insert into @prep (purchaseDate,purchasePO,outputMax,outputUsed) 
select cast( cast(month(a.purchaseDate) as varchar(20)) + '/1/' + cast(year(a.purchaseDate) as varchar(20)) as date)
	,isnull(a.purchasePO,'n/a')  
	,sum(case when a.deleteDate is not null then 0 else a.output end)
	,sum(case when a.deleteDate is not null then 0 else a.output end)
	--,sum(
	--	case 
	--		when a.deleteDate is not null then 0
	--		when YEAR(w.stamp) > year(a.purchaseDate) then output
	--		when YEAR(w.stamp) = year(a.purchaseDate) and MONTH(w.stamp) > MONTH(a.purchaseDate) then output
	--		when YEAR(w.stamp) = year(a.purchaseDate) and MONTH(w.stamp) = MONTH(a.purchaseDate) and day(w.stamp) > day(a.purchaseDate) then output * (1- day(w.stamp) / DAY(EOMONTH(a.purchaseDate)))
	--		else 0
	--	end)
from customerNftAsset as a inner join @nftIds n on n.id = a.nftID 
	inner join @algo l on l.type = a.algorithm 
	left join #workers as w on a.id = w.assetID 
group by cast( cast(month(a.purchaseDate) as varchar(20)) + '/1/' + cast(year(a.purchaseDate) as varchar(20)) as date),isnull(a.purchasePO,'n/a') 

declare @output table (
	dt datetime, 
	purchasePO nvarchar(50),
	income money,
	profit money,
	hosting money,
	maxOutputTH decimal (20,4),
	usedOutputTH decimal(20,4),
	kWUsed decimal(20,2),
	incomeNotMapped money)

declare @dt datetime = cast( cast(month(@startDate) as varchar(20)) + '/1/' + cast(year(@startDate) as varchar(20)) as date)


while @dt <= @endDate 
begin

	declare @invoiced numeric(9,2) = null, @received numeric(9,2) = null, @maxOutput decimal(20,4), @maxOutputUsed decimal(20,4), @kwUsed decimal(20,2), @receivedNotMapped numeric(9,2) = null
	
	select @maxOutput = sum(outputMax), @maxOutputUsed = sum(outputUsed) from @prep where purchaseDate <= dateadd(MONTH,1,@dt)

	select 
		@invoiced = cast(sum(isnull(tFee.fromAmountFiat,0)) as numeric(9,2))
		,@kwUsed = cast(sum(isnull(iItems.kwUsed,0)) as numeric(20,2))
		from customerNFT n inner join @nftApps nn on n.id = nn.id 
			inner join customerAppNft appN on n.id = appN.nftID 
			inner join nftIncome inc on inc.tokenId = n.id
			inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id  
			inner join transactions tDist on tDist.id = incDist.transactionId and tDist.fromCoinCode = nn.coinCode 
			left join nftIncomeDistributionFees incDistFee on incDistFee.distributionID = incDist.id and feeTypeID = 2
			left join transactions tFee on tFee.id = incDistFee.feeTransactionID 
			left join (select invoiceID, sum(indexValue) 'kwUsed'  
						from payoutInvoiceItem 
						where startDate >= @dt and startDate < dateadd(MONTH,1,@dt) and indexValue > 0
						group by invoiceID) as iItems on iItems.invoiceID = tFee.externalPrivateInvoiceID 
		where tFee.createDate >= @dt
			and tFee.createDate < dateadd(MONTH,1,@dt)
			and tFee.confirmStatus = 2
			

	select @received =
		(
		select distinct sum(isnull(toAmountFiat,0))  --forwarded
		from 
			(
				select distinct tFwd.*
				from customerNFT n inner join @nftApps nn on n.id = nn.id 
					inner join customerAppNft appN on n.id = appN.nftID 
					inner join nftIncome inc on inc.tokenId = n.id
					inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id  
					inner join transactions tDist on tDist.id = incDist.transactionId and tDist.fromCoinCode = nn.coinCode 
					inner join transactions tInc on tInc.txIDBB = tDist.txIDBB and tInc.type=1 --and tInc.fromCoinCode = nn.coinCode 
					inner join transactions tFwd on tFwd.customerID = tInc.customerID and tFwd.confirmstatus=2 and tFwd.type=9 and tFwd.fromGroupID = tInc.toGroupID and tFwd.fromCoinCode = tInc.fromCoinCode and tFwd.toCoinCode = 'USDC' and tFwd.createDate > tInc.createDate and  dateadd(day,1,tInc.createDate) > tFwd.createDate        
				where tFwd.createDate >= @dt
					and tFwd.createDate < dateadd(MONTH,1,@dt)
					and tFwd.confirmStatus = 2
					and tFwd.id is not null
			
			) as trans
		)

	select @receivedNotMapped =
		(
		select distinct sum(isnull(toAmountFiat,0))  --not forwarded
		from 
			(
				select distinct tInc.*
				from customerNFT n inner join @nftApps nn on n.id = nn.id 
					inner join customerAppNft appN on n.id = appN.nftID 
					inner join nftIncome inc on inc.tokenId = n.id
					inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id  
					inner join transactions tDist on tDist.id = incDist.transactionId and tDist.fromCoinCode = nn.coinCode 
					inner join transactions tInc on tInc.txIDBB = tDist.txIDBB and tInc.type=1 --and tInc.fromCoinCode = nn.coinCode 
					left join transactions tFwd on tFwd.customerID = tInc.customerID and tFwd.confirmstatus=2 and tFwd.type=9 and tFwd.fromGroupID = tInc.toGroupID and tFwd.fromCoinCode = tInc.fromCoinCode and tFwd.toCoinCode = 'USDC' and tFwd.createDate > tInc.createDate and  dateadd(day,1,tInc.createDate) > tFwd.createDate        
				where tInc.createDate >= @dt
					and tInc.createDate < dateadd(MONTH,1,@dt)
					and tInc.confirmStatus = 2
					and tFwd.id is null
			
			) as trans
		)


	insert into @output select
		@dt,
		purchasePO,
		@received * (outputUsed / @maxOutputUsed) ,
		(@received * (outputUsed / @maxOutputUsed)) - (@invoiced * (outputUsed / @maxOutputUsed)),
		@invoiced * (outputUsed / @maxOutputUsed) ,
		outputMax,
		outputUsed,
		@kwUsed * (outputUsed / @maxOutputUsed),
		null
	from @prep 
	where purchaseDate <= dateadd(MONTH,1,@dt)

	declare @po nvarchar(100) 
	select top 1 @po = purchasePO from @output where dt = @dt 
	update @output set
		incomeNotMapped = @receivedNotMapped
	where dt = @dt and purchasePO = @po 
	


	select @dt = DATEADD(MONTH,1,@dt)  
end

select * from @output order by dt, purchasePO 
drop table #workers

GO

ALTER proc [dbo].[spSaveIntermediateTransaction]
	@id int,
	@customerID int = NULL,
	@destinationProfileID int = NULL,
	@intermediateProfileID int = NULL,
	@parentTransactionID int = NULL,
	@dt datetime = NULL,
	@amount decimal(38, 18) = NULL,
	@txID nvarchar(300) = NULL,
	@confirmStatus tinyint = NULL,
	@accountingSyncDate datetime = NULL,
	@accountingError nvarchar(max) = NULL,
	@accountingID int = NULL,
	@transactionType tinyint = null,
	@intermediateWallet nvarchar(300) = null
as
	if isnull(@intermediateProfileID,0) = 0 and isnull(@intermediateWallet,'') != ''
		select @intermediateProfileID = id from intermediateProfile where entryWallet = @intermediateWallet 

	if @id<=0
	begin
		insert intermediateTransaction(customerID,destinationProfileID,intermediateProfileID,parentTransactionID,dt,amount,txID,confirmStatus,accountingSyncDate,accountingError,accountingID,transactionType,intermediateWallet)
		select @customerID,@destinationProfileID,@intermediateProfileID,@parentTransactionID,@dt,@amount,@txID,@confirmStatus,@accountingSyncDate,@accountingError,@accountingID,@transactionType,@intermediateWallet 
		select SCOPE_IDENTITY() id
	end
	else
		if @customerID is null
		begin
			delete from intermediateTransaction  where id=@id
			select @id id
		end
		else
		begin
			update intermediateTransaction
			set destinationProfileID  = ISNULL(@destinationProfileID,destinationProfileID),
				intermediateProfileID  = ISNULL(@intermediateProfileID,intermediateProfileID),
				parentTransactionID  = ISNULL(@parentTransactionID,parentTransactionID),
				dt  = ISNULL(@dt,dt),
				amount  = ISNULL(@amount,amount),
				txID  = ISNULL(@txID,txID),
				confirmStatus  = ISNULL(@confirmStatus,confirmStatus),
				accountingSyncDate  = ISNULL(@accountingSyncDate,accountingSyncDate),
				accountingError  = @accountingError,
				accountingID  = ISNULL(@accountingID,accountingID),
				transactionType = isnull(@transactionType,transactionType),
				intermediateWallet = isnull(@intermediateWallet,intermediateWallet)
			where id=@id
			select id from intermediateTransaction where id=@id
		end
GO

ALTER    proc [dbo].[spGetTransactionsForAgreement]
as

insert transactionAgreements(dt,agreementID,transactionID,amount)
select t.createDate,tap.agreementID,t.id,-t.fromAmountFiat from transactions t 
inner join transactions tp on t.parentTransactionID =tp.id 
left outer join (select distinct transactionid,agreementid from transactionAgreements) as ta on t.id=ta.transactionID
left outer join (select transactionid,max(agreementid) 'agreementid' from transactionAgreements group by transactionID) as  tap on tp.id=tap.transactionID
where t.type=8 and ta.agreementID is null and t.parentTransactionID >0 and tap.agreementID >0 and t.destinationProfileID>0

/*
select 'createDate' =  convert(date,t.createDate)
	,ca.triggerID 
	,'company' = tr.signerName  --min(ca.company)
	,'emailAddress' = min(ca.emailAddress)
	,'amount' = sum(fromAmountFiat)
	,tr.url
	,tr.rightSignatureAPI 
	,tr.ratio
from transactions t inner join destinationProfile p on t.destinationProfileID = p.id
	inner join customerAddress ca on p.addressID = ca.id 
	inner join agreementTrigger tr on tr.id = ca.triggerID 
	left join agreement a on t.agreementID = a.id 
where t.type in (5,6,7)
	and ca.triggerID is not null
	and a.id is null
	and t.createDate < convert(date,getdate())
	and ca.emailAddress != ''
	and ca.company != ''
	and t.destinationProfileID >0
group by convert(date,t.createDate), ca.triggerID , tr.url, tr.rightSignatureAPI, tr.signerName, tr.ratio   
*/

select t.*, ca.triggerID, ca.emailAddress, tr.url, tr.rightSignatureAPI, tr.signerName, isnull(ta.agreementAmount,0) agreementAmount,tr.ratio 
	,'additionalReserve' = 0
	,'feeStatus' = 0
	,'gasStatus' = 0
	,c.themeID
from transactions t
	inner join destinationProfile p on t.destinationProfileID = p.id
	inner join customerAddress ca on p.addressID = ca.id 
	inner join agreementTrigger tr on tr.id = ca.triggerID 
	left outer join (select transactionID, sum(amount) agreementAmount from transactionAgreements group by transactionID ) ta on t.id = ta.transactionID 
	LEFT JOIN dbo.customer c ON c.id = t.customerID
where t.type in (5,6,7) 
	and t.createDate < convert(date,getdate())
	and t.fromAmountFiat <> isnull(ta.agreementAmount,0)
	and t.createDate >= isnull(tr.startDate, '1/1/2000') 
	and confirmStatus not in (1,3)
	and tr.rightSignatureAPI != ''

select a.triggerID, agreementID, sum(ta.amount) s, min(a.amount) a
from transactionAgreements ta
left outer join agreement a on ta.agreementID = a.id 
group by a.triggerID, ta.agreementID 
having sum(ta.amount) <> min(a.amount)


select 'dt' = min(t.createDate)
	,a.id 
	,a.counterID 
	,a.amount
	,a.triggerID   
	,tr.ratio 
	,tr.rightSignatureAPI 
	,tr.url 
	,tr.signerName
	,'email' = min(ca.emailAddress)
from agreement a inner join agreementTrigger tr on tr.id = a.triggerID 
	inner join transactionAgreements ta on a.id = ta.agreementID 
	inner join transactions t on t.id = ta.transactionID 
	inner join destinationProfile p on t.destinationProfileID = p.id
	inner join customerAddress ca on p.addressID = ca.id 
where a.documentID is null and a.status is null and a.lastError like 'retry%'
	and tr.rightSignatureAPI != ''
group by a.id 
	,a.counterID 
	,a.amount
	,a.triggerID   
	,tr.ratio 
	,tr.rightSignatureAPI 
	,tr.url 
	,tr.signerName
GO

CREATE OR ALTER PROCEDURE [dbo].[spFindFinalizationTransactions]
	@pendingOnly BIT = NULL,
	@parentTransactionId INT = NULL
AS
BEGIN
	SELECT ft.*, t.confirmStatus AS transactionConfirmStatus FROM dbo.finalizationTransactions ft
	INNER JOIN dbo.transactions t ON t.id = ft.parentTransactionId
	WHERE (@pendingOnly IS NULL OR (@pendingOnly = 1 AND ft.status IN (1, 3))) AND
		(@parentTransactionId IS NULL OR (@parentTransactionId IS NOT NULL AND ft.parentTransactionId = @parentTransactionId))
END
GO
CREATE OR ALTER   PROCEDURE [dbo].[spSaveFinalizationTransaction]
	@id INT,
	@parentTransactionId INT = NULL,
	@status TINYINT = NULL,
	@txId NVARCHAR(128) = NULL,
	@coinCode NVARCHAR(10) = NULL,
	@network NVARCHAR(20) = NULL,
	@finalizationTxId NVARCHAR(128) = NULL,
	@finalizationRawTx NVARCHAR(MAX) = NULL
AS
BEGIN
	SET NOCOUNT ON;

	IF @id <=0
    BEGIN
		INSERT INTO dbo.finalizationTransactions
		(
			parentTransactionId,
			status,
			txId,
			coinCode,
			network,
			finalizationTxId,
			finalizationRawTx,
			createDate
		)
		VALUES
		(   @parentTransactionId,
			@status,
			@txId,
			@coinCode,
			@network,
			@finalizationTxId,
			@finalizationRawTx,
			GETDATE()
		)

		SELECT @id = SCOPE_IDENTITY();
	END
	ELSE
	BEGIN
        UPDATE dbo.finalizationTransactions SET
			status = ISNULL(@status, status),
			txId = ISNULL(@txid, txid),
			finalizationTxId = ISNULL(@finalizationTxId, finalizationTxId),
			finalizationRawTx = ISNULL(@finalizationRawTx, finalizationRawTx),
			updateDate = GETDATE()
		WHERE id = @id
    END

	SELECT @id AS id
END
GO

CREATE OR ALTER PROCEDURE [dbo].[spAddUserCredentials]
	@id  NVARCHAR(128),
	@userId INT,
	@name nvarchar(50),
	@userHandle NVARCHAR(128),
	@rawDescriptor NVARCHAR(512),
	@signatureCounter INT,
	@publicKey NVARCHAR(512),
	@credType NVARCHAR(64),
	@aaGuid NVARCHAR(64)
AS
BEGIN
	INSERT INTO dbo.userCredential
	(
	    id,
	    userId,
		name,
	    userHandle,
	    rawDescriptor,
	    signatureCounter,
	    publicKey,
	    credType,
	    regDate,
	    aaGuid
	)
	VALUES
	(   @id,
	    @userId,
		@name, 
	    @userHandle,
	    @rawDescriptor,
	    @signatureCounter,
	    @publicKey,
	    @credType,
	    GETDATE(),
	    @aaGuid
	    )
END
GO

CREATE OR ALTER PROCEDURE [dbo].[spGetUserCredentials]
    @id NVARCHAR(128) = NULL,
	@userId INT = NULL
AS
BEGIN
	SELECT * FROM dbo.userCredential uc
	WHERE (@id IS NOT NULL AND uc.id = @id) OR
		(@userId IS NOT NULL AND uc.userId = @userId)
END
GO

CREATE OR ALTER PROCEDURE [dbo].[spUpdateUserCredentialsCounter]
	@id AS NVARCHAR(128),
	@signatureCounter INT
AS
BEGIN
	UPDATE dbo.userCredential SET signatureCounter = @signatureCounter,lastused=getdate() WHERE id = @id
END
GO

ALTER   proc [dbo].[spSaveTransferEvent]
	@id bigint=-1,
	@amount decimal(38,0)=null,
    @blockDate datetime=null,
    @blockNum bigint=null,
    @coinCode nvarchar(20)=null,
    @network nvarchar(10)=null,
    @fromAddress nvarchar(100)=null,
    @gasLimit bigint=null,
    @gasPrice bigint=null,
    @nonce bigint=null,
    @rawTx nvarchar(max)=null,
    @toAddress nvarchar(max)=null,
	@logIndex int=0,
    @txID nvarchar(300)
as
	if @id<=0
	begin
		if not exists(select * from transferEvents where txID=@txID and toAddress=@toAddress)
		begin
			insert transferEvents(amount,blockDate,blockNum,coinCode,network,fromAddress,gasLimit,gasPrice,nonce,rawTx,toAddress,txID,logIndex)
			select 	@amount,@blockDate,@blockNum,@coinCode,@network,@fromAddress,@gasLimit,@gasPrice,@nonce,@rawTx,@toAddress,@txID,@logIndex

			select SCOPE_IDENTITY() id 
		end
		else select id from transferEvents where txID=@txID
	end
	else
	begin
		if @txID is null
		begin
			delete from transferEvents where id=@id
			select @id id
		end
	end
GO

ALTER   proc [dbo].[spSaveBlockchainInfo]
	@blockchain nvarchar(10),
	@variant int=null,
	@lastblock bigint
as
	if exists(select * from blockchainInfo where blockchain=@blockchain AND ((variant is null and @variant is null) or (@variant is not null and variant=@variant)))
		update blockchainInfo set lastblock=isnull(@lastblock,lastblock) where blockchain=@blockchain and ((variant is null and @variant is null) or (@variant is not null and variant=@variant))
	else
		insert blockchainInfo(blockchain,variant,lastBlock) select @blockchain,@variant,isnull(@lastblock,0)
	select * from blockchainInfo where blockchain=@blockchain
GO

CREATE or alter PROCEDURE [dbo].[spUpdateUserCredentials]
	@id AS NVARCHAR(128),
	@name nvarchar(100)
AS
BEGIN
	if @name = ''
		delete from dbo.userCredential WHERE id = @id
	else
		update userCredential set name = @name WHERE id = @id
END
GO

ALTER proc [dbo].[spSaveReserveTransaction]
	@id int,
	@customerID int=null,
	@reserveWalletID int=null,
	@parentTransactionID int=null,
	@fromWallet nvarchar(100)=null,
	@toWallet nvarchar(100)=null,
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

ALTER proc [dbo].[spSaveAuditSQL]
@sql nvarchar(max),
@params nvarchar(max)=null,
@placeTag nvarchar(max)=null,
@dur int=null
as
	if LEN(@params) > 50000
		select @params = left(@params,50000)
		
	insert into globalStaffingAudit.dbo.AuditSQL(sql, params, dt, placeTag, dur) select @sql, @params, getdate(), @placeTag, @dur;
GO

create or alter proc spGetSpreads
	@transactionID int=-1,
	@entryType smallint=null 
as
	if @transactionID=-1 and @entryType is null
		RAISERROR (N'UVE:Request will return too much data.', 16, 1)
	declare @subj table(id int primary key)
	insert @subj(id) select id from spreadBook
	where (@entryType is null or entryType=@entryType) and
		(@transactionID=-1 or (transactionID=@transactionID and coinAmount>=0))

	select sb.* from spreadBook sb inner join @subj s on sb.id=s.id

	if @entryType=-1
	begin
		select *
		from intermediateTransaction
		where parentTransactionID in (select transactionID from spreadBook sb inner join @subj s on sb.id=s.id)
	end
GO

ALTER proc [dbo].[spGetTransactionApproval] 
@userID int
as

--transaction admin approval
select a.id, a.transactionID, t.fromAmountFiat, t.fromAmount, t.fromCoinCode, c.name, u.fname + ' ' + u.lname 'user'   
	,'classification' = case when t.type = 2 then 'Service Fee'
			when t.type = 3 then 'Tax Fee'
			when t.type = 10 then 'Fee Escrow'
			when t.type = 9 and t.fromWallet like 'invest:%' then 'Stake Open Position'
			when t.type = 9 and t.toWallet like 'invest:%' then 'Stake Close Postion'
			when t.type = 9 then 'Transfer' 
			when t.type != 9 and p.profileType in (1) then 'Payment' 
			when t.type != 9 and p.profileType in (5) then 'Withdraw' 
			when t.type != 9 and p.profileType in (2,4,6,7,8,9) then 'Offramp' 
			else 'unknown'
		end
	,'source' = case when t.fromWallet not like 'invest:%' then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
						else isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4))) end
	,'destination' = case when t.type = 10 then ' Replenishment'
				when t.type != 9 then case when isnull(p.description,'') = '' then p.name else left(p.description,20) end
				when t.type = 9 and t.toWallet like 'invest:%' then case when isnull(p.description,'') = '' then p.name else left(p.description,20) end
				when t.type = 9 and t.fromWallet like 'invest:%' then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
				when t.type = 9 then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
				else ''
			end
	,t.createBy 
	,t.createDate
	,t.confirmDate 
	,a.userNote 
	,'customerID' = t.customerID 
	,'accountID' = case when t.fromWallet not like 'invest:%' then isnull(ca1.id,'')
						else isnull(ca2.id,'') end
	,'coldWallet' = case when t.fromWallet not like 'invest:%' and w1.coldStorageID != ''then 1
						when t.fromWallet like 'invest:%' and w2.coldStorageID != ''then 1
						else 0 end
	,'coldStorageID' = case when t.fromWallet not like 'invest:%' and w1.coldStorageID != '' then w1.coldStorageID
						when t.fromWallet like 'invest:%' and w2.coldStorageID != '' then w2.coldStorageID
						else '' end,
	'appID' = case when t.fromWallet not like 'invest:%' then w1.id
						when t.fromWallet like 'invest:%' then w2.id
						else '' end,
	'bankID' = case when t.fromWallet not like 'invest:%' then w1.bankID 
						when t.fromWallet like 'invest:%' then w2.bankID 
						else '' end,
	'bankName' = case when t.fromWallet not like 'invest:%' then w1.bankName  
						when t.fromWallet like 'invest:%' then w2.bankName 
						else '' end,
	'network' = case when t.fromWallet not like 'invest:%' then w1.network   
						when t.fromWallet like 'invest:%' then w2.network 
						else '' end
from transactionsApproval a inner join transactions t on t.id = a.transactionID  
	inner join customer c on c.id = t.customerID 
	left join users u on u.id = t.createBy
	left join destinationProfile p on t.destinationProfileID = p.id
	left join customerApp w1 on c.id = w1.customerID and w1.archiveDate is null and w1.deleteDate is null and t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName
	left join customerApp w2 on c.id = w2.customerID and w2.archiveDate is null and w2.deleteDate is null and t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName) 
	left join customerAccount ca1 on w1.groupID = ca1.appGroupID and ca1.deleteDate is null
	left join customerAccount ca2 on w2.groupID = ca2.appGroupID and ca2.deleteDate is null
	left join transactionsRecovery r on t.id = r.transactionID
where (
	(@userID in (a.approveBy1aID, a.approveBy1bID,a.approveBy1cID) and a.approveBy1Date is null)
	or (a.approveBy1Date is not null and @userID in (a.approveBy2aID, a.approveBy2bID,a.approveBy2cID) and a.approveBy2Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3ID = @userID and a.approveBy3Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3Date is not null and a.approveBy4ID = @userID and a.approveBy4Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3Date is not null and a.approveBy4Date is not null and a.approveBy5ID = @userID and a.approveBy5Date is null)
	)
	and t.confirmStatus < 0
	and r.id is null


-- transaction cold wallet recovery by admin
select r.*, t.fromAmountFiat, t.fromAmount, t.fromCoinCode, c.name, u.fname + ' ' + u.lname 'user'   
	,'classification' = case when t.type = 2 then 'Service Fee'
			when t.type = 3 then 'Tax Fee'
			when t.type = 10 then 'Fee Escrow'
			when t.type = 9 and t.fromWallet like 'invest:%' then 'Stake Open Position'
			when t.type = 9 and t.toWallet like 'invest:%' then 'Stake Close Postion'
			when t.type = 9 then 'Transfer' 
			when t.type != 9 and p.profileType in (1) then 'Payment' 
			when t.type != 9 and p.profileType in (5) then 'Withdraw' 
			when t.type != 9 and p.profileType in (2,4,6,7,8,9) then 'Offramp' 
			else 'unknown'
		end
	,'source' = case when t.fromWallet not like 'invest:%' then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
						else isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4))) end
	,'destination' = case when t.type = 10 then ' Replenishment'
				when t.type != 9 then case when isnull(p.description,'') = '' then p.name else left(p.description,20) end
				when t.type = 9 and t.toWallet like 'invest:%' then case when isnull(p.description,'') = '' then p.name else left(p.description,20) end
				when t.type = 9 and t.fromWallet like 'invest:%' then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
				when t.type = 9 then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
				else ''
			end
	,t.createBy 
	,t.createDate
	,t.confirmDate 
	,app.secretKeyID
	,'userNote' = null
	,'customerID' = t.customerID 
	,'coldWallet' = case when w1.coldStorageID != '' then 1 else 0 end
from transactionsRecovery r inner join transactions t on t.id = r.transactionID  
	inner join customer c on c.id = t.customerID
	inner join customerapp app on app.id = r.appID 
	left join users u on u.id = t.createBy
	left join destinationProfile p on t.destinationProfileID = p.id
	left join customerApp w1 on c.id = w1.customerID and w1.archiveDate is null and w1.deleteDate is null and t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName
	left join customerApp w2 on c.id = w2.customerID and w2.archiveDate is null and w2.deleteDate is null and t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName) 
	left join customerAccount ca1 on w1.groupID = ca1.appGroupID and ca1.deleteDate is null
	left join customerAccount ca2 on w2.groupID = ca2.appGroupID and ca2.deleteDate is null
where (
	(@userID = r.admin1userID and r.admin1CompleteDate is null)
	or (@userID = r.admin2userID and r.admin2CompleteDate is null and r.admin1CompleteDate is not null)
	)
	and t.confirmStatus < 0


--wallet creation
select a.id, 'parentID'= a.appID, 'object' = 'wallet', c.name, u.fname + ' ' + u.lname 'user'   
	,'classification' = app.name 
	,'source' = app.bankName
	,'createBy' = app.updateBy
	,'createDate' = isnull(app.updateDate,app.createDate)
	,a.userNote 
	,'destination' =''
from transactionsApproval a 
	inner join vCustomerApp app on app.id = a.appID 
	inner join customer c on c.id = app.customerID
	left join users u on u.id = app.updateBy
where (
	(@userID in (a.approveBy1aID, a.approveBy1bID,a.approveBy1cID) and a.approveBy1Date is null)
	or (a.approveBy1Date is not null and @userID in (a.approveBy2aID, a.approveBy2bID,a.approveBy2cID) and a.approveBy2Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3ID = @userID and a.approveBy3Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3Date is not null and a.approveBy4ID = @userID and a.approveBy4Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3Date is not null and a.approveBy4Date is not null and a.approveBy5ID = @userID and a.approveBy5Date is null)
	)

UNION

--transfer rules
select a.id, 'parentID' = r.id, 'object' = 'transferRule', c.name, u.fname + ' ' + u.lname 'user'   
	,'classification' = case when r.typeID = 1 then 'Dust' when r.typeID = 2 then 'Partial' when r.typeID = 3 then 'Split' when r.typeID = 4 then 'Maintain Balance' end
	,'source' = app.name + ' (' + app.bankName + ')' 
	,'createBy' = r.createBy
	,'createDate' = isnull(r.updatedate, r.createDate )
	,a.userNote 
	,'destination' =''
from transactionsApproval a 
	inner join customerTransferRule r on r.id = a.transferRuleID  
	inner join customer c on c.id = r.customerID
	inner join vCustomerApp app on r.appGroupID = app.groupID 
	left join users u on u.id = r.updateBy
where (
	(@userID in (a.approveBy1aID, a.approveBy1bID,a.approveBy1cID) and a.approveBy1Date is null)
	or (a.approveBy1Date is not null and @userID in (a.approveBy2aID, a.approveBy2bID,a.approveBy2cID) and a.approveBy2Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3ID = @userID and a.approveBy3Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3Date is not null and a.approveBy4ID = @userID and a.approveBy4Date is null)
	or (a.approveBy1Date is not null and a.approveBy2Date is not null and a.approveBy3Date is not null and a.approveBy4Date is not null and a.approveBy5ID = @userID and a.approveBy5Date is null)
	)
GO

create or alter proc spGetSystemExchangeID
as
	select top 1 systemExchangeID from config
GO

ALTER proc [dbo].[spGetCustomerNftLocation]
@customerID int
as
	select  loc.id,
		loc.customerID,
		loc.name,
		loc.contactName,
		loc.hostingSpaces,
		loc.phone,
		loc.company,
		loc.address1,
		loc.address2,
		loc.city,
		loc.state,
		loc.zip,
		loc.country,
		loc.powerTypeID,
		loc.basePriceMarketPairID,
		'versionStamp' = convert(bigint,versionstamp),
		'online' = sum(case when wShort.upTimeMinutes > 0 then 1 else 0 end),
		'offline' = sum(case when wShort.upTimeMinutes <= 0 then 1 else 0 end),
		'repair' = sum(case when t.id is not null then 1 else 0 end),
		'avgCost' = avg(n.locationCost),
		'maxCost' = max(n.locationCost),
		'minCost' = min(n.locationCost),
		'totalUnits' = count(a.id)
	from customerNftLocation loc left join customerNft n on loc.id = n.locationID 
		left join customerNftAsset a on n.id = a.nftID 
		left join helpDeskTasks t on a.id = t.assetID and t.closeDate is null
		left join (select assetID, max(createDate) dt from nftMining.dbo.nftMininStatsWorkers group by assetID) as wShortPrep on a.id = wShortPrep.assetID
		left join nftMining.dbo.nftMininStatsWorkers wShort on wShort.createDate = wShortPrep.dt and wShort.assetID = wShortPrep.assetID and a.id = wShort.assetID 
	where loc.customerid = @customerID 
		and a.deleteDate is null
		and loc.hostingSpaces > 0
	group by loc.id,
		loc.customerID,
		loc.name,
		loc.contactName,
		loc.hostingSpaces,
		loc.phone,
		loc.company,
		loc.address1,
		loc.address2,
		loc.city,
		loc.state,
		loc.zip,
		loc.country,
		loc.powerTypeID,
		loc.basePriceMarketPairID,
		convert(bigint,versionstamp)


	select att.* from customerNftAttachment att 
		inner join customerNftLocation loc on loc.id = att.locationID 
	where deleteDate is null and customerid = @customerID 
GO

create or ALTER proc [dbo].[spGetTransactionForProcess]
	@id int = null,
	@type int = null
as
	SET ARITHABORT On

	declare @ids table (id int,themeId int,fiatCode nvarchar(10),customerName nvarchar(100),notificationChatID nvarchar(100), primary key (id))

	if @type is not null
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9) -- exclude negative,0,2,3 and 10
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			and c.inactiveDate is null and c.deleteDate is null
			and t.type = @type 
	else if @id is not null
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID 
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.id = @id
	else
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9)  -- exclude negative,0,2,3 and 10
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			--and t.createDate > DATEADD(day,-2,getdate())
			and c.inactiveDate is null and c.deleteDate is null
			and (t.id in (81701,82227) or t.id>90000)

	SELECT 
      t.[confirmStatus]
      ,t.[type]
	   ,'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
						  when t.confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
						  else t.createDate end
	  ,t.customerID 
	  ,t.[id]
      ,t.[scheduleID]
      ,t.[parentTransactionID]
      ,'destinationProfileID' = p.id
      ,t.[fromWallet]
      ,t.[toWallet]
      ,t.[fromCoinCode]
      ,t.[toCoinCode]
      ,t.[fromAmount]
      ,t.[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
      ,t.[toAmount]
      ,t.[toAmountFiat]
      ,t.[txID]
      ,t.[confirmDate]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[notes]
      ,t.[externalPrivateInvoiceID] 
      ,t.[externalPublicInvoiceID] 
	  ,t.[externalSalesInvoiceID]
      ,t.[internalInvoiceID]
	  ,'name' = ''
	  ,'description' = ''
	  ,'fromAccountName' = ''
	  ,'fromAccountID' = 0
	  ,'toAccountName' = ''
	  ,'toAccountID' = 0
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = null
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
	  ,t.allowedFiatLoss
	  ,t.allowedRetries
	  ,t.maxAmountOverride
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = null 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,'withdrawBankName' = null
	  ,'publicQBcat' = null
	  ,'privateQBcat' = null
	  ,t.archiveDate 
	  --,'createByName' = u.fname
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  --,'additionalReserve' = reserves.amount 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,'activeTransactions' = 0
						/*	is needed for app.ClearGas which is temporary disabled
						case when @status not in (4,8) then 0
									else (select count(1) 
											from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
											where tt.id != t.id
											and tt.confirmStatus not in (2,3)
										)
							  end*/
	  --,'agreement' = aat.name
	  ,'detailID' = null
	  ,'detailError' = null
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = null 
	  ,'feeStatus' = null
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,ids.themeID
	  ,ids.notificationChatID
	  ,ids.CustomerName
	  ,t.estimateCoinAmount
	  ,'versionStamp' = convert(bigint,t.versionStamp) 
	  ,t.investID
	FROM [dbo].[transactions] t WITH(READPAST)
		inner join @ids as ids on t.id = ids.id 
		left join [destinationProfile] p WITH(READPAST) on p.id = t.destinationProfileID
		--inner join customerAddress aPr on aPr.id = p.addressID 
		--left join customerApp app on app.id = p.withdrawAppID 
		--left join customerAddress aPu on apu.id = p.publicAddressID 
		--left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		--left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		--left join (select i.id, 
		--			'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
		--			'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
		--			i.networkFee,
		--			i.exchangeFee,
		--			i.groupNameExists  
		--		   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
		--		   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists 
		--		  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		--left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
		--left join users u on u.id = t.createBy 
		--left join (select transactionID, min(agreementID) 'agreementID' from transactionAgreements group by transactionID)  ta on t.id = ta.transactionID 
		--left join agreement ag on ag.id= ta.agreementID 
		--left join agreementTrigger aat on aat.id = ag.triggerID 
	order by sortOrder desc

	select d.*, ids.fiatCode, ids.themeID 
	from transactionDetails d  WITH(READPAST) inner join @ids ids on ids.id = d.transactionID 
	order by d.id 
GO

ALTER proc [dbo].[spSaveCustomerAccountBankBalance]
	@id int,
	@customerID int,
	@accountID int,
	@createDate datetime,
	@amountFiat money ,
	@amountCoin decimal(38,18),
	@currency nvarchar(10) ,
	@pending bit,
	
	@walletAddress nvarchar(50) = null  --find account based on wallet address
as
	declare @errMes nvarchar(max)

	if @accountID <=0 and @walletAddress != '' and @walletAddress != 'readonly'
		select @accountID = (select min(id) 
								from customerAccount 
								where appGroupID = (select top 1 groupID  
												from vCustomerApp 
												where customerID = @customerID and bankID = @walletAddress and isnull(bankName,'USDC') = @currency and deleteDate is null) and deleteDate is null)
	if isnull(@accountID,0) <= 0
	begin
		
		set @errMes = N'Account ID could not be resolved'
		RAISERROR (@errMes, 16, 1)
		return -1
	end	 
	if isnull(@walletAddress,'') = ''
		select @walletAddress = bankID from vCustomerApp app inner join customerAccount a on app.groupID = a.appGroupID where a.id = @accountID 

	if @walletAddress != '' and @walletAddress != 'readonly' 
	begin
		if exists(select 1 from transactions where customerID = @customerID and confirmStatus in (1,4,5) and (fromWallet = @walletAddress or toWallet = @walletAddress))
		begin
			select @id id, 0 'changed'
			return
		end
	end 

	if @id<=0
	begin
		select @id = id from 
				(select top 1 id, amountFiat, amountCoin
					from customerAccountBankBalance 
					where accountid = @accountID 
					and amountCoin is not null
					order by id desc) as data
			where amountFiat = @amountFiat
				and amountCoin = @amountCoin 
		if @id is not null and @id > 0
			select @id id, 0 'changed'
		else
		begin
			if @amountCoin is null
			begin
				set @errMes = N'@amountCoin cannot be null.  AccountID: ' + cast(@accountID as varchar(50))
				RAISERROR (@errMes, 16, 1)
				return -1
			end

			insert customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
			select @accountID,@createDate,@amountFiat,@amountCoin,@currency,@pending
			select SCOPE_IDENTITY() id, 1 'changed'
		end
	end
	else
	begin
		update customerAccountBankBalance
		set accountID = accountID, 
			createDate = @createDate,
			amountFiat = isnull(@amountFiat,amountFiat),
			amountCoin = isnull(@amountCoin,amountCoin),
			currency = isnull(@currency,currency),
			pending = isnull(@pending,pending)
		where id=@id 
		if @@ROWCOUNT >0 
			select @id id, 1 'changed'
		else
			select 0 id, 0 'changed'
	end
GO

ALTER PROCEDURE [dbo].[spSaveCustomerAppBalance]
    @appId INT,
    @balance DECIMAL(36, 18),
    @balanceFiat MONEY
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS
    (
        SELECT 1
        FROM dbo.customerAppBalance ab WITH (NOLOCK)
        WHERE ab.appId = @appId
    )
    BEGIN
        UPDATE dbo.customerAppBalance
        SET balance = @balance,
            balanceFiat = @balanceFiat,
            updateDate = GETDATE()
        WHERE appId = @appId;
    END;
    ELSE
    BEGIN
        INSERT INTO dbo.customerAppBalance
        (
            appId,
            balance,
            updateDate,
            balanceFiat
        )
        VALUES
        (@appId, @balance, GETDATE(), @balanceFiat);
    END;
END;
GO

ALTER proc [dbo].[spFindOutgoingTransaction]
	@customerID int,
    @txID nvarchar(300) = null,
    @from nvarchar(50) = null,
    @to nvarchar(50) = null,
    @coinCode nvarchar(20) = null,
    @amount decimal (38,18) = null,
    @fromDt datetime = null
AS
select 0 as alert 
	if not exists(select top 1 1 from transactions t with (nolock) inner join destinationProfile p with (nolock) on t.destinationProfileID = p.id where 
		(@txID is not null and txID = @txID) or 
			(t.customerID= @customerID and 
			txID is null and 
			t.createDate >= @fromDt and 
			fromWallet = @from and
			(@amount is null or fromAmount = @amount) and
			(@coinCode is null or fromCoinCode = @coinCode) and 
			confirmStatus in (1,4,5,6)) or
				(t.customerID= @customerID and -- approve tx for bitpay
				p.profileType = 4 and 
				t.createDate >= @fromDt and 
				fromWallet = @from and
				confirmStatus in (6,7,8)))
	  and (@txID is null or not exists(select top 1 1 from intermediateTransaction with (nolock) where txID = @txID))
	  and (@txID is null or not exists(select top 1 1 from transactionDetails with (nolock) where txID = @txID))
	begin
		select 1 as alert
	end
	else
		select 0 as alert
GO

ALTER proc [dbo].[spGetSubTransactions]
	@id int
AS
	select * from reserveTransactions with (nolock) where parentTransactionID =@id
	select * from intermediateTransaction with (nolock) where parentTransactionID =@id
	select * from intermediateProfile with (nolock) where id in (select intermediateProfileID from intermediateTransaction where parentTransactionID =@id)
	select * from investTransaction with (nolock) where parentTransactionID =@id
	select * from bbCoinBook with (nolock) where parentTransactionID =@id
	select d.*, c.fiatCode from transactionDetails d with (nolock) inner join transactions t with (nolock) on d.transactionID = t.id inner join customer c on t.customerID = c.id where transactionID =@id
GO

ALTER proc [dbo].[spGetTransactionDetails]
	@transactionID int=null,
	@status int=-1,
	@txID nvarchar(300)=null,
	@groupID nvarchar(50)=null
as
	select d.*, isnull(t.customerID,c2.id) 'customerID', t.transactionSpeeed, t.exchangeState, 'fiatCode' = isnull(c.fiatCode,c2.fiatCode)
	from transactionDetails d with (nolock)
	left join transactions t with (nolock) on d.transactionID = t.id
	left join customer c on t.customerID = c.id
	left join customer c2 on d.transactionID is null and d.groupID like 'tw-%' and c2.tempWallet = d.fromWallet 
	where (
			(@transactionID is null and dateadd(dd,3,dt)>getdate())
				or @transactionID = transactionID
			)
		and (
			(@status is null and status is null) 
			or @status = status 
			or (@status=-1 and (t.id is null 
								or (t.confirmStatus != 2 and (t.confirmStatus != 3 or d.isGas = 1))
							   )
			)
		)
		and (
			@txID is null
			or (transactionID is not null and transactionID = (select top 1 transactionID from transactionDetails with (nolock) where txid=@txID))
			or (groupID is not null and groupID = (select top 1 groupID from transactionDetails with (nolock) where txID=@txID))
		)
		and (
			@groupID is null or groupID =@groupID 
		)
GO

create or ALTER proc [dbo].[spGetAppBalanceForCheck]
	@appGroupID int=0
as

drop table if exists #t

declare @tCheck table(id int, customerID int, groupID int, bankID nvarchar(200),  
					doGoodnessCheck int, coinCode nvarchar(100), network nvarchar(20), bbWallet nvarchar(200), 
					bbCoinCode nvarchar(100), lastTxID int)


select groupID, 0 doGoodnessCheck 
into #t
from
	(select fromGroupID groupID, count(*) cnt from transactions with(nolock)
	where
		(type in (5,6) and confirmStatus in (4,5,6,7,9))
		or (type in (9) and confirmStatus in (4,5,6,7,8,9))
	group by fromGroupID 
	union all
	select toGroupID groupID, count(*) cnt from transactions with(nolock)
	where
		(type in (5,6) and confirmStatus in (4,5,6,7,9))
		or (type in (9) and confirmStatus in (4,5,6,7,8,9))
	group by toGroupID ) tt where groupID is not null group by groupID 


insert into @tCheck(id,customerID,groupID,bankID,doGoodnessCheck,coinCode,network,bbWallet,bbCoinCode,lastTxID)
select a.id, a.customerID, a.groupID, a.bankID, 
ISNULL((select doGoodnessCheck from #t t where a.groupID =t.groupID ), 1) doGoodnessCheck,
a.bankName as coinCode, a.network, a.bbWallet, tok.bbCoinCode
	,case when tF.lastTxID > tT.lastTxID then tF.lastTxID when tF.lastTxID < tT.lastTxID then tT.lastTxID end lastTxID
from customerApp a with (nolock)
	inner join customer c with(nolock) on a.customerID =c.id and c.deleteDate is null
	left join etherToken tok on a.bankName = tok.coinCode and a.network=tok.network and isnull(a.bbWallet,'') !=''
	left join (SELECT fromGroupID, isnull(max(id),0) lastTxID FROM transactions with (nolock) group by fromGroupID) as tF on tF.fromGroupID = a.groupID 
	left join (SELECT toGroupID, isnull(max(id),0) lastTxID FROM transactions with (nolock) group by toGroupID) as tT on tT.toGroupID = a.groupID 
where (@appGroupID=0 or @appGroupID=a.groupID)
	and a.deleteDate is null
	and a.archiveDate is null
	and apiKey is null
	and plaidID is null
	and (secretKeyID is not null or bbWallet is not null)
	and investTypeID is null
	and bankName != ''
	and a.network != ''
	and exchangeID is null
	and cardExternalID is null

select app.id appID,
    max(app.customerID) customerID,
	app.bankID,
	app.coinCode,
	app.network,
	app.bbWallet,
	app.bbCoinCode,
	'proceed'= min(doGoodnessCheck),
	'amountCoin' = sum(amountCoin),
	'amountCoinPending' = sum(amountCoinPending),
	'toAmountCoinPending' = sum(toAmountCoinPending)
	,max(lastTxID) lastTxID
from @tCheck app
cross apply dbo.ftAvailableBalanaceV2(app.customerID,app.bankID,app.coinCode,1) b
group by app.id, app.bankID,app.coinCode,app.network,app.bbWallet,app.bbCoinCode
GO

ALTER proc [dbo].[spSaveBalanceTracking]
	@id int,
	@appID int,
	@accountID int = null,
	@blockchainBalance decimal(38,18) = null,
	@dbBalance decimal(38,18) = null,
	@dbPending decimal(38,18) = null,
	@lastTxID int = null,
	@lastBlockNumber bigint = null,
	@doGoognessCheck tinyint = null
as
	declare @isGood bit = null

	if isnull(@blockchainBalance,0) = isnull(@dbBalance,0) or isnull(@blockchainBalance,0) = (isnull(@dbBalance,0)+isnull(@dbPending,0))
		select @isGood=1
	else 
		select @isGood=0

	if @id<=0
	begin
		select @id=a.maxid from (select appID, max(id) maxid from customerWalletBalanceTracking where appID=@appID group by appID) a
		if @id>0 and not exists(select * from customerWalletBalanceTracking where @id=id and isGood=isnull(@isGood,isGood))
			select @id=0 -- insert new record if goodness has changed
	end

	if @doGoognessCheck =0
		select @isGood=1

	if @id>0
	begin
		update customerWalletBalanceTracking
		set blockchainBalance = isnull(@blockchainBalance,blockchainBalance),
			dbBalance = @dbBalance,
			dbPending = @dbPending,
			lastTxID = case when isnull(@isGood,isGood)=1 then isnull(@lastTxID,lastTxID) else lastTxID end, -- don't change in update if bad to see very first fail
			lastBlockNumber = case when isnull(@isGood,isGood)=1 then isnull(@lastBlockNumber,lastBlockNumber) else lastBlockNumber end, -- don't change in update if bad to see very first fail
			updateDate =  case when isnull(@isGood,isGood)=1 then getdate() else updateDate end
		where id=@id
		select id, isnull(@isGood,isGood) as isGood,0 changed from customerWalletBalanceTracking where id=@id
	end
	else
	begin
		insert customerWalletBalanceTracking(appID,accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,updatedate)
		select @appID,@accountID,@blockchainBalance,@dbBalance,@dbPending,@lastTxID,@lastBlockNumber,@isGood,getdate()
		select SCOPE_IDENTITY() id, @isGood isGood, 1 changed
	end
GO

create or ALTER proc [dbo].[spGetCustomerAppBalanceTimeline]
@accountID int,
@typeID int
as

declare @startDate datetime, @endDate datetime, @group varchar(200), @stamp varchar(200)
if @typeID = 1 --hourly
	select @startDate = DATEADD(day,-2,cast(getdate() as date)), @endDate = getdate(), @group = 'FORMAT(stamp, N''ddd dd HHtt'')', @stamp = 'convert(datetime,FORMAT(stamp, N''MM/dd/yyyy HH:00''))'
else if @typeID = 2 --daily
	select @startDate = DATEADD(month,-2,cast(getdate() as date)), @endDate = cast(getdate() as date), @group = 'FORMAT(stamp, N''ddd MMM dd'')', @stamp = 'convert(datetime,FORMAT(stamp, N''MM/dd/yyyy''))'
else if @typeID = 3 --monthly
	select @startDate = DATEADD(year,-2,cast(getdate() as date)), @endDate = cast(getdate() as date), @group = 'FORMAT(stamp, N''MMM-yy'')', @stamp = 'convert(datetime,FORMAT(stamp, N''MM/01/yyyy''))'
else if @typeID = 4 --yearly
	select @startDate = DATEADD(year,-10,cast(getdate() as date)), @endDate = cast(getdate() as date), @group = 'FORMAT(stamp, N''MMM-yy'')', @stamp = 'convert(datetime,FORMAT(stamp, N''MM/01/yyyy''))'
else if @typeID = 5 --hourly candles
	select @startDate = DATEADD(month,-2,cast(getdate() as date)), @endDate = cast(getdate() as date), @endDate = cast(getdate() as date), @group = 'FORMAT(stamp, N''ddd dd HHtt'')', @stamp = 'convert(datetime,FORMAT(stamp, N''MM/dd/yyyy HH:00''))'

declare @rateAmount decimal(38,18)
declare @walletAddresss nvarchar(300), @coinCode nvarchar(20), @customerId int

select @walletAddresss = app.bankID, @coinCode = app.bankName, @customerId = app.customerID   
from customerAccount acc inner join vCustomerApp app on app.groupID = acc.appGroupID 
where acc.id = @accountID 

if @coinCode in ('USDT','USDC')
	select @rateAmount = 1
else
	select top 1 @rateAmount = rate 
	from globalStaffingLookup.dbo.coinRateHistoryHourly
	where baseAsset = @coinCode and quoteAsset = 'USDC' 
	order by dt desc


declare @sql nvarchar(max)
set @sql = 
'select ''dt'' =' + @group + ', 
	''amountFiat'' = avg(amountFiat),  
	''coinRate'' = avg(coinRate),
	''stamp'' = ' + @stamp + '
from globalStaffingLookup.dbo.customerAppBalanceTimeline 
where accID = ' + cast(@accountID as varchar(20)) +
'   and stamp >= ''' + FORMAT(@startDate, N'yyyy-MM-dd HH:00') + ''' and stamp < ''' + FORMAT(@endDate, N'yyyy-MM-dd HH:00') + '''
    group by ' + @stamp + ', ' + @group +
'   
UNION

select ' + replace(@group, 'stamp', 'getdate()') + ',
	amountCoin * ' + cast(@rateAmount as varchar(50)) + ',
	' + cast(@rateAmount as varchar(50)) + ',
	''' + cast(DATETIMEFROMPARTS(year(getdate()),month(getdate()),day(getdate()),DATEPART(HOUR, getdate()),0,0,0) as varchar(50)) + '''
from ftAvailableBalanace(' + cast(@customerId as varchar(50)) + ',''' + @walletAddresss + ''',0,''' + @coinCode + ''',0) b
order by ' + @stamp 

print @sql
exec (@sql)
GO

create or alter proc spCheckIntermediateWalletIsBusy
	@wallet nvarchar(50)
as
	select count(*) from intermediateTransaction it inner join transactions t on it.parentTransactionID = t.id
	where it.intermediateWallet = @wallet and t.confirmStatus not in(2,3)
GO

ALTER proc [dbo].[spGetAvailableFeeFunds]
@customerID int
as

select 'amount' = isnull(sum(amount),0)  - (select feeReplenishMin  from customer where id = @customerID ), 
	'pending' = isnull((select sum(estimateFee) from transactions with (NOLOCK) where customerid = @customerID and confirmStatus not in (0,2,3)),0)
from transactionFees  with (NOLOCK) --(readpast)
where customerID = @customerID
GO

create or alter proc spGetReportNFTAssets
as
select a.id
	,a.serialNumber
	,a.name
	,a.output
	,a.purchaseDate
	,a.createDate 'serviceDate'
	,DATEPART(year,a.createDate) 'serviceDateYear'
	,l.name 'location'
	,l.state 'state'
	,c.name 'client'
	,a.poID
	,a.soID
	,a.shipDate
	,a.purchasePO 'distributionPO'
	,a.unitCost 
	,a.unitCostFinal 'allincost'
	,n.name 'packageName'
	,n.id 'packageID'
	,c.id 'clientID'
from customerNft n
	inner join customerNftAsset a on n.id = a.nftID 
	inner join customerNftLocation l on l.id = n.locationID
	left join customerAppNft app on n.id = app.nftID 
	left join customer c on c.id = app.customerID 
where a.deleteDate is null
GO

create or ALTER proc [dbo].[spGetCustomerBalanceTimeline]
@customerID int,
@typeID int,
@coinCodes nvarchar(max) = null,
@appGroupIDs nvarchar(max) = null
as


declare @startDate datetime, @endDate datetime, @innerCols varchar(200), @groupOtter varchar(200), @orderBy varchar(200)
if @typeID = 1 --hourly
	select @startDate = DATEADD(day,-2,cast(getdate() as date)), 
			@endDate = getdate(), 
			@orderBy = 'stamp',
			@innerCols = 'stamp, ''dt''=FORMAT(stamp, N''ddd dd HHtt'')',
			@groupOtter = 'stamp'
else if @typeID = 2 --daily
	select @startDate = DATEADD(month,-2,cast(getdate() as date)), 
		@endDate = cast(getdate() as date), 
		@orderBy = 'year(stamp), month(stamp), day(stamp)',
		@innerCols = '''sy'' = year(stamp), ''sm'' = month(stamp), ''sd''=day(stamp), ''dt''=FORMAT(stamp, N''ddd MMM dd'')',
		@groupOtter = 'sy, sm, sd'
else if @typeID = 3 --monthly
	select @startDate = DATEADD(year,-2,cast(getdate() as date)), 
		@endDate = cast(getdate() as date), 
		@orderBy = 'year(stamp), month(stamp)',
		@innerCols = '''sy'' = year(stamp), ''sm''=month(stamp), ''dt''=FORMAT(stamp, N''MMM-yy'')',
		@groupOtter = 'sy, sm'
else if @typeID = 4 --yearly
	select @startDate = DATEADD(year,-10,cast(getdate() as date)), 
		@endDate = cast(getdate() as date), 
		@orderBy = 'year(stamp), month(stamp)',
		@innerCols = '''sy'' = year(stamp), ''sm''=month(stamp), ''dt''=FORMAT(stamp, N''MMM-yy'')',
		@groupOtter = 'sy, sm'
else if @typeID = 5 --hourly candles
	select @startDate = DATEADD(month,-2,cast(getdate() as date)), 
		@endDate = cast(getdate() as date), 
		@endDate = cast(getdate() as date), 
		@orderBy = 'stamp',
		@innerCols = 'stamp, ''dt''=FORMAT(stamp, N''ddd dd HHtt'')',
		@groupOtter = 'stamp'

declare @sql nvarchar(max)
set @sql = 
'with cte as (
select id from (
	select ''id'' = max(id)
	from globalStaffingLookup.dbo.customerAppBalanceTimeline 
	where customerID = ' + convert(varchar(20),@customerID) + '   
		   and stamp >= ''' + FORMAT(@startDate, N'yyyy-MM-dd HH:00') + ''' and stamp < ''' + FORMAT(@endDate, N'yyyy-MM-dd HH:00') + '''
	  	  ' + case when @coinCodes is null then '' else '	and currency in (''' + replace(@coinCodes,',',''',''') + ''')' end + '	
		  ' + case when @appGroupIDs is null then '' else '	and appGroupID in (' + @appGroupIDs + ')' end + '	
	group by accid,' + @orderBy + '
) as d
UNION 
select id from (
	select ''id'' = max(id)
	from globalStaffingLookup.dbo.customerAppBalanceTimeline 
	where customerID = ' + convert(varchar(20),@customerID) + '   
	  		' + case when @coinCodes is null then '' else '	and currency in (''' + replace(@coinCodes,',',''',''') + ''')' end + '
		    ' + case when @appGroupIDs is null then '' else '	and appGroupID in (' + @appGroupIDs + ')' end + '	
			and stamp > cast(getdate() as date)
	group by accID 
) as dd

)
select dt
	,''amountFiat''= sum(amountFiat)
	,''amountCoin''= sum(amountCoin)
	,''coinCode'' = currency
from 
(
select t.amountFiat,
	t.amountCoin,
	t.currency,
	' + @innerCols + '
from cte inner join globalStaffingLookup.dbo.customerAppBalanceTimeline t on cte.id = t.id 
) as dd
group by  dt, ' + @groupOtter + ', currency
order by ' + @groupOtter + ', currency
'

print @sql
exec (@sql)
GO

ALTER   PROCEDURE [dbo].[spFindNftIncome] @id AS INTEGER = NULL
   ,@status AS INTEGER = NULL
   ,@transactionId AS INTEGER = NULL
AS
BEGIN
    DECLARE @ids TABLE (id INT);

    INSERT INTO @ids (id)
    SELECT n.id
    FROM dbo.nftIncome n
    WHERE (@id IS NOT NULL AND n.id = @id)
          OR
           (   @id IS NULL
               AND ((@status IS NULL OR n.status = @status) AND (@transactionId IS NULL OR n.transactionId = @transactionId)));

    SELECT n.* FROM dbo.nftIncome n INNER JOIN @ids i ON i.id = n.id;

    SELECT d.*, t.confirmStatus txConfirmStatus FROM dbo.nftIncomeDistribution d INNER JOIN @ids i ON i.id = d.nftIncomeId
	LEFT JOIN dbo.transactions t ON t.id = d.transactionId
	;
END;
GO


create or ALTER proc [dbo].[spGetLatestPoolDeposits]
as

select 
	o.nftID,
	'confirmDate' = (select max(transactionDate) 'createDate' from nftMining..poolDeposits where nftID = o.nftID and confirmations > 0),
	'notConfirmDate' = (select max(transactionDate) 'createDate' from nftMining..poolDeposits where nftID = o.nftID and isnull(confirmations,0) = 0 and transactionDate > dateadd(day,-7,getdate())),
	'avgDeposit' = (
					SELECT AVG(DATEDIFF(minute, tran_end_time_lag, transactionDate)) AS diff_avg
					FROM (
						    SELECT transactionDate ,
								LAG(transactionDate) OVER (ORDER BY transactionDate) AS tran_end_time_lag
							FROM nftMining..poolDeposits
							where nftID = o.nftID
							and confirmations > 0
							and coinCode = (select top 1 n.value('(./coinCode/text())[1]','Varchar(50)') FROM n.harvestData.nodes('/ArrayOfNFTHarvestData/NFTHarvestData') as a(n) )
							and createDate > dateadd(day,-8,getdate())
						) as rawdata
					WHERE tran_end_time_lag IS NOT NULL
					),
	'lastDepositProcessed' = (select max(confirmDate)
								from transactions t 
									inner join (select top 1 * from nftMining..poolDeposits where nftID = o.nftID and confirmations > 0 order by id desc) pd on 
								t.txID = pd.txID 
								and t.type = 1 and t.toCoinCode = pd.coinCode and t.toAmount >= pd.coinAmount - 0.1 and t.toAmount < pd.coinAmount + 0.1),
	c.notificationChatID 

from 
	(select nftID from nftMining..poolDeposits group by nftID) as o
	inner join customerNft n on n.id = o.nftID 
	inner join customer c on c.id = n.customerID 
GO

create or ALTER proc [dbo].[spSavePoolDeposit]
@nftID int,
@poolTypeID int = null,
@createDate datetime = null,
@coinCode nvarchar(10) = null,
@coinAmount decimal(38,18) = null,
@fromAddress nvarchar(100) = null,
@toAddress nvarchar(100) = null,
@txID nvarchar(300),
@confirmations int = null,
@fiatAmount money = null,
@minerShare decimal(5, 2) = null
as
begin

	if exists(select 1 from nftMining..poolDeposits where nftID = @nftID and txId = @txID)
	begin
		update nftMining..poolDeposits set
			confirmations = @confirmations,
			fromAddress = CASE 
				WHEN fromAddress IS NULL OR fromAddress = '' THEN @fromAddress 
				ELSE fromAddress 
			END,
			fiatAmount = isnull(@fiatAmount,fiatAmount)
		where nftID = @nftID and txId = @txID and isnull(confirmations,-2) < isnull(@confirmations,0)

		return 0
	end

	if @poolTypeID is not null and @createDate is not null and @coinCode is not null and @coinAmount is not null and @toAddress is not null
	begin
		declare @dID int

		if @fiatAmount is null
			select @fiatAmount = isnull((select top 1 @coinCode * rate from globalStaffingLookup.dbo.coinRateHistoryHourly with(nolock) where quoteAsset in ('USDC','USDT') and baseAsset = @coinCode and dt < @createDate order by dt desc),0)

		declare @locationCost money
		select @locationCost = locationCost from customerNft where id = @nftID 

		INSERT INTO nftMining.[dbo].[poolDeposits]
				   ([nftID]
				   ,[poolTypeID]
				   ,[createDate]
				   ,[transactionDate] 
				   ,[coinCode]
				   ,[coinAmount]
				   ,[fromAddress]
				   ,[toAddress]
				   ,[txID]
				   ,[confirmations]
				   ,[fiatAmount]
				   ,[minerShare]
				   ,[locationCost])
		select @nftID,
			@poolTypeID,
			getdate(),
			@createDate,
			@coinCode,
			@coinAmount,
			@fromAddress,
			@toAddress,
			@txID,
			@confirmations,
			@fiatAmount,
            @minerShare,
			@locationCost 

		select @dID = SCOPE_IDENTITY()

		declare @dIDprev int
		declare @dStamp datetime, @dStampPrev datetime, @hours int
		declare @avgHash decimal(15,5)
		declare @kW decimal(15,4), @totalGh decimal(15,4)
		declare @movingAvg7 money

		select @dIDprev = max(id) from nftMining.dbo.poolDeposits where nftID = @nftID and coinCode = @coinCode and id < @dID
		
		select @dStamp = DATETIMEFROMPARTS(year(@createDate),month(@createDate),day(@createDate),DATEPART(HOUR, @createDate),0,0,0)
		
		select @dStampPrev = isnull((select DATETIMEFROMPARTS(year(transactionDate),month(transactionDate),day(transactionDate),DATEPART(HOUR, transactionDate),0,0,0)),'1/1/2025')
		from nftMining.dbo.poolDeposits
		where id = @dIDprev 

		select @hours = DATEDIFF (hour, @dStampPrev,@dStamp) --hours between deposits

		select @avgHash = cast(avg(hashrate) as decimal(15,5)) --avg hashrate between deposits
								from nftMining.dbo.nftMiningStats with (nolock)
								where stamp>= @dStampPrev and stamp < @dStamp 
								and hashrate is not null
								and nftID = @nftID 

		select @kW = sum(power), @totalGh = sum(output * 1000) --max spec output
		from customerNftAsset 
		where nftID = @nftID 
		and deleteDate is null

		if @avgHash / @totalGh * 100 > 100 --limit kW usage to the hardware spec if miner over-produced
			select @kW = @kW * round(@avgHash / @totalGh * 100,2) / 100

		select @movingAvg7 = avg(fiatAmount)
		from nftMining.dbo.poolDeposits
		where nftID = @nftID
		and createDate > DATEADD(day,-7,cast(getdate() as date))
		and createDate < cast(getdate() as date)

		if @avgHash > 0
			update nftMining.dbo.poolDeposits set 
				avgHashrate = @avgHash,
				kwUsed = @kW  * iif(@hours < 1, 1, @hours),
				hrInterval = iif(@hours < 1, 1, @hours),
				coinPerG = coinAmount / @avgHash,
				fiatPerG = fiatAmount / @avgHash,
				ma7fiat = @movingAvg7 
			where id = @dID

		return 1
	end

	RAISERROR('Missing required parameters for INSERT operation.', 16, 1)
end
GO

create or alter proc spGetPoolDeposit
	@nftID int = null,
	@uncorfirmed bit = 0,
	@fromDate datetime = NULL
as
	SELECT [nftID]
           ,[poolTypeID]
           ,[createDate]
		   ,[transactionDate] 
           ,[coinCode]
           ,[coinAmount]
           ,[fromAddress]
           ,[toAddress]
           ,[txID]
		   ,[confirmations]
	FROM nftMining.[dbo].[poolDeposits]
	WHERE (@nftID IS NULL OR nftID = @nftID)
	  AND (@uncorfirmed = 0 OR isnull(confirmations, 0) = 0)
	  AND (@fromDate IS NULL OR createDate >= @fromDate)
GO

create or alter proc spGetNftPoolDeposits
@ownerCustomerId int,
@fromDt datetime = null,
@toDt datetime = null,
@nftIDs varchar(max) = null,
@poolTypeIDs varchar(max) = null
as
select 
	n.id,
	n.name,
	'pool' = case when poolTypeID = 1 then 'viaBTC' when poolTypeID = 2 then 'eZil' when poolTypeID = 3 then 'Antpool' when poolTypeID = 4 then 'niceHash' when poolTypeID = 5 then 'F2Pool' else 'unknown' end,
	pd.transactionDate,
	pd.coinCode, 
	coinAmount,
	'fiatValue' = isnull((select top 1 pd.coinAmount * rate from globalStaffingLookup.dbo.coinRateHistoryHourly with(nolock) where quoteAsset in ('USDC','USDT') and baseAsset = pd.coinCode and dt < pd.transactionDate order by dt desc),0),
	'received' = t.createDate,
	'receivedID' = t.id,
	'poolURL' = 
			(
				select 
					'ID' =  n.value('(./type/text())[1]','Varchar(50)'),
					'Value' = case 
						when n.value('(./type/text())[1]','Varchar(50)') = 'eZil' then 'https://ezil.me/personal_stats?wallet=' + n.value('(./accessKey/text())[1]','Varchar(50)') + '&coin=etc&selectedPool=etc_zil&path=workers'
						when n.value('(./type/text())[1]','Varchar(50)') = 'viaBTC' then 'https://www.viabtc.net/observer/worker?access_key=' + n.value('(./accessKey/text())[1]','Varchar(50)') + '&coin=' + n.value('(./coinCode/text())[1]','Varchar(50)')
						when n.value('(./type/text())[1]','Varchar(50)') = 'F2Pool' then 'https://www.f2pool.com/mining-user/' + n.value('(./accessKey/text())[1]','Varchar(50)') + '?user_name=' + n.value('(./userID/text())[1]','Varchar(50)')
						when n.value('(./type/text())[1]','Varchar(50)') = 'Antpool' then 'https://www.antpool.com/observer?accessKey=' + n.value('(./accountName/text())[1]','Varchar(50)') + '&coinType=' + n.value('(./coinCode/text())[1]','Varchar(50)') + '&observerUserId=' + n.value('(./userID/text())[1]','Varchar(50)')
					end
				FROM n.harvestData.nodes('/ArrayOfNFTHarvestData/NFTHarvestData') as a(n)
				FOR XML RAW ('DataItem'), ROOT ('ArrayOfDataItem'), ELEMENTS
			),
	pd.id
from nftMining.dbo.poolDeposits pd
	inner join customerNft n on n.id = pd.nftID 
	inner join customerAppNft app on n.id = app.nftID 
	left join transactions t on t.txID = pd.txID and t.type = 1 and t.toCoinCode = pd.coinCode and t.toAmount >= pd.coinAmount - 0.1 and t.toAmount < pd.coinAmount + 0.1
where app.customerID = @ownerCustomerID
	and (@fromDt is null or pd.transactionDate >= @fromDt)
	and (@toDt is null or pd.transactionDate < dateadd(day,1,@toDt)) 
	and (@nftIDs is null or n.id in (select value from string_split(@nftIDs,',')))
	and (@poolTypeIDs is null or pd.poolTypeID in (select value from string_split(@poolTypeIDs,',')))
order by pd.transactionDate desc
GO

create or ALTER proc [dbo].[spGetMiningPerformance]
@ownerCustomerId int,
@fromDt datetime = null,
@toDt datetime = null,
@coinCode varchar(max) = null
as


select @fromDt = cast(@fromDt as date), @toDt = cast(@toDt as date)

if isnull(@toDt, getdate()) > cast(getdate() as date)
	set @toDt = DATEADD (day,-1,cast(getdate() as date))
if @toDt > cast(getdate() as date)
	set @toDt = DATEADD (day,-1,cast(getdate() as date))

if isnull(@fromDt, '1/1/2000') < dateadd(MONTH,-6,@toDt)  and @coinCode is null
	set @fromDt =dateadd(MONTH,-6,@toDt)
if isnull(@fromDt, '1/1/2000') < dateadd(MONTH,-12,@toDt)  and @coinCode is not null
	set @fromDt =dateadd(MONTH,-12,@toDt)

declare @nfts table (id int, coinCode varchar(10), name nvarchar(100))
declare @activeUnits table (nftID int, dt datetime, amount int, primary key (nftID, dt))
declare @profits table (nftID int, coinCode varchar(10), dt datetime, amount numeric(9,2), primary key (coinCode,dt,nftid))
--declare @profitsAvg table (coinCode varchar(10), dt datetime, amount numeric(9,2), primary key (coinCode,dt))
declare @output table (coinCode varchar(10), dt datetime, activeUnits int, profit money, coinPrice money, primary key (coinCode, dt))

insert into @nfts 
select * from 
(	select n.id, 
			(
				select top 1 n.value('(./coinCode/text())[1]','Varchar(50)')
				FROM n.harvestData.nodes('/ArrayOfNFTHarvestData/NFTHarvestData') as a(n)
			) 'coinCode',
		   n.name 
	from customerNft n 
		inner join customerAppNft app on n.id = app.nftID 
	where app.customerID = @ownerCustomerID
	and harvestData is not null
) as d 
where coinCode is not null 

insert into @nfts select id,'DOGE',name from @nfts where coinCode = 'LTC'
insert into @nfts select id,'ETC',name from @nfts where coinCode = 'ZIL'

if @coinCode is not null
	delete from @nfts where coinCode != @coinCode 

insert into @activeUnits
select n.id, stamp, avg(activeMiners) 
from @nfts n inner join nftMining.dbo.nftMiningStats s on n.id = s.nftID
where stamp >= @fromDt and stamp <= @toDt
	and hashrate is not null
group by n.id,stamp 

insert into @profits (nftID, coinCode, dt, amount)
select n.id, n.coinCode, cast(dateadd(hour,-8, inc.createDate) as date), 
cast(sum(isnull(tInc.toAmountFiat,0)) as numeric(9,2)) - cast(sum(isnull(tFee.fromAmountFiat,0)) as numeric(9,2))
					from @nfts n 
						inner join nftIncome inc on inc.tokenId = n.id
						inner join nftIncomeDistribution incDist on incDist.nftIncomeId = inc.id  
						inner join transactions tDist on tDist.id = incDist.transactionId and tDist.fromCoinCode = n.coinCode 
						inner join transactions tInc on tInc.txIDBB = tDist.txIDBB and tInc.type=1
						left join nftIncomeDistributionFees incDistFee on incDistFee.distributionID = incDist.id and feeTypeID = 2
						left join transactions tFee on tFee.id = incDistFee.feeTransactionID 
					where dateadd(hour,-8, inc.createDate) >= @fromDt
						and dateadd(hour,-8, inc.createDate) < dateadd(day,1,@toDt)
group by n.id, n.coinCode, cast(dateadd(hour,-8, inc.createDate) as date)

insert into @output (coincode,dt) 
select n.coinCode, dates.Date 
from 
	(SELECT  TOP (DATEDIFF(DAY, @fromDt, @toDt) + 1)
			Date = DATEADD(DAY, ROW_NUMBER() OVER(ORDER BY a.object_id) - 1, @fromDt)
	FROM    sys.all_objects a
			CROSS JOIN sys.all_objects b
	) dates
		CROSS apply (select distinct coinCode from @nfts) n;



--insert into @profitsAvg 
--select coinCode, dt,avg(dailyusage) 
--							over(partition by coinCode order by coinCode, dt rows between 3 preceding and current row) as rolling_avg
--					from (select coinCode, dt, sum(amount) as dailyusage
--							from @profits
--							group by coinCode, dt) x

declare @d datetime, @c varchar(10)
declare cur CURSOR FORWARD_ONLY FOR select coinCode, dt from @output 
open cur
FETCH NEXT FROM cur into @c, @d
WHILE @@FETCH_STATUS = 0
BEGIN

	update @output set
		activeUnits = (select sum(amount)
					from @activeUnits
					where nftID in (select distinct id from @nfts where coinCode = @c)
					and dt = @d)
		,coinPrice = isnull((select avg(rate) from globalStaffingLookup.dbo.coinRateHistoryHourly with(nolock) where quoteAsset in ('USDC','USDT') and baseAsset = @c and dt < @d),0)
		,profit = (select sum(amount)
					from @profits
					where coinCode = @c and dt = @d)
		--,profit = (select sum(amount)
		--			from @profitsAvg 
		--			where coinCode = @c and dt = @d)

						
	where coinCode = @c and dt = @d

	FETCH NEXT FROM cur into @c, @d
END
close cur
deallocate cur

select * From @output 
GO

create or ALTER proc [dbo].[spSaveMpcSignTransactionStatus]
@transactionID int,
@status int  -- 0:cancel /  1:approve
as
if exists(select 1 from transactions where id=@transactionID and confirmStatus in(2,3))
	THROW 50000,'UVE:Cannot change the status. Transaction already finished',1
if @status = 0 --or exists(select 1 from transactionDetails where transactionID = @transactionID and status is null and signStatus = 1 and dt < dateadd(minute,-10,getdate()))
begin
	if exists(select 1 from transactionDetails where transactionID = @transactionID and signStatus >= 10 and isGas=0 and status is null)
		THROW 50000,'UVE:Signature process already started. Reset not allowed',1
	
	update transactions set confirmStatus = -2, exchangeState = 201, lastError = null, lastErrorDate = null, cancelBy = null where id = @transactionID 
end
else
begin
	if exists(select 1 from transactions where id = @transactionID and confirmStatus > 1)
		THROW 50000,'UVE:Cannot change the status. Transaction in progress',1

	update transactionDetails set status=1 where transactionID = @transactionID and status is null and signStatus = 1 and dt < dateadd(minute,-5,getdate())
	update transactions set confirmStatus = 1, exchangeState = 202, confirmDate = getdate() where id = @transactionID 
end

select id,customerID 
from transactions
where id = @transactionID 
go

create or ALTER proc [dbo].[spGetTransactionForSign]
@customerID int,
@userID int = null
as

select 'id'=case when t.fromWallet not like 'invest:%' then isnull(ca1.id,0)
				else isnull(ca2.id,0) end
	,'transactionID' = t.id, t.fromAmountFiat, t.fromAmount, t.fromCoinCode, c.name, u.fname + ' ' + u.lname 'user'   
	,'classification' = case when t.type = 2 then 'Service Fee'
			when t.type = 3 then 'Tax Fee'
			when t.type = 10 then 'Fee Escrow'
			when t.type = 9 and t.fromWallet like 'invest:%' then 'Stake Close Position'
			when t.type = 9 and t.toWallet like 'invest:%' then 'Stake Open Postion'
			when t.type = 9 then 'Transfer' 
			when t.type != 9 and p.profileType in (1) then 'Payment' 
			when t.type != 9 and p.profileType in (5) then 'Withdraw' 
			when t.type != 9 and p.profileType in (2,4,6,7,8,9) then 'Offramp' 
			else 'unknown'
		end
	,'source' = case when t.fromWallet not like 'invest:%' then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
						else isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4))) end
	,'destination' = case when t.type = 10 then ' Replenishment'
				when t.type != 9 then case when isnull(p.description,'') = '' then p.name else left(p.description,20) end
				when t.type = 9 and t.toWallet like 'invest:%' then case when isnull(p.description,'') = '' then p.name else left(p.description,20) end
				when t.type = 9 and t.fromWallet like 'invest:%' then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
				when t.type = 9 then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
				else ''
			end
	,t.createBy
	,t.createDate
	,t.confirmDate 
	,'customerID' = t.customerID 
	,'accountID' = case when t.fromWallet not like 'invest:%' then isnull(ca1.id,'')
						else isnull(ca2.id,'') end
	,'coldWallet' = case when t.fromWallet not like 'invest:%' and w1.coldStorageID != ''then 1
						when t.fromWallet like 'invest:%' and w2.coldStorageID != ''then 1
						else 0 end
	,'coldStorageID' = case when t.fromWallet not like 'invest:%' and w1.coldStorageID != '' then w1.coldStorageID
						when t.fromWallet like 'invest:%' and w2.coldStorageID != '' then w2.coldStorageID
						else '' end,
	'appID' = case when t.fromWallet not like 'invest:%' then w1.id
						when t.fromWallet like 'invest:%' then w2.id
						else '' end,
	'bankID' = case when t.fromWallet not like 'invest:%' then w1.bankID 
						when t.fromWallet like 'invest:%' then w2.bankID 
						else '' end,
	'bankName' = case when t.fromWallet not like 'invest:%' then w1.bankName  
						when t.fromWallet like 'invest:%' then w2.bankName 
						else '' end,
	'network' = case when t.fromWallet not like 'invest:%' then w1.network   
						when t.fromWallet like 'invest:%' then w2.network 
						else '' end
from transactions t
	inner join customer c on c.id = t.customerID 
	left join users u on u.id = t.createBy
	left join destinationProfile p on t.destinationProfileID = p.id
	left join customerApp w1 on c.id = w1.customerID and w1.archiveDate is null and w1.deleteDate is null and t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName
	left join customerApp w2 on c.id = w2.customerID and w2.archiveDate is null and w2.deleteDate is null and t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName) 
	left join customerAccount ca1 on w1.groupID = ca1.appGroupID and ca1.deleteDate is null
	left join customerAccount ca2 on w2.groupID = ca2.appGroupID and ca2.deleteDate is null
	left join transactionsRecovery r on t.id = r.transactionID
where t.confirmStatus = -2
and (c.id = @customerID 
	or (@userID is not null and 
		(
		c.masterUserID = @userID 
		or c.id in (select customerID from userCustomer where userid = @userID and allowTransfer =1)))
)
and r.id is null
GO

create or ALTER proc [dbo].[spSaveCustomerAccountBankBalanceV2]
	@data nvarchar(max) = null
as

declare @newIds table (id int) 

declare @input table (
	customerID int,
	accountID int,
	amountFiat money ,
	amountCoin decimal(38,18),
	currency nvarchar(10) ,
	lastError nvarchar(max) null,

	internalID int identity(1,1),
	changed bit null)

insert into @input (customerID, accountID, amountFiat, amountCoin, currency, lastError)
select * 
FROM OPENJSON(@data)
	WITH
		(customerID int,
		accountID int,
		amountFiat money ,
		amountCoin decimal(38,18),
		currency nvarchar(10) ,
		lastError nvarchar(max))


update @input set
	changed = 1
from @input i 
	left join (select b.accountID, b.amountFiat, b.amountCoin
					from customerAccountBankBalance b
						inner join (select max(id) id from customerAccountBankBalance where amountCoin is not null group by accountID) as bIDs on b.id = bIDs.id 
				) as bb on bb.accountID = i.accountID 
where (bb.accountID is null or (i.amountFiat != bb.amountFiat or i.amountCoin != bb.amountCoin))
	and isnull(lastError,'') = ''


insert customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
output inserted.id INTO @newIds (id)
select accountID,getdate(),amountFiat,amountCoin,currency,0
from @input 
where changed = 1 

update customerAccount 
set balanceLastCheckDt = getdate(), 
	balanceLastError = case when isnull(lastError,'') = '' then null else i.lastError end
from @input i 
where customerAccount.id = i.accountID 

select * from @input where changed = 1
GO

ALTER proc [dbo].[spProcessConfirmingTransaction]
@id int = null,
@transationID int = null,
@userID int = null,
@confirmed bit
as

declare @affected int, @waiting int, @customerID int 

declare @appID int, @transferRuleID int

if @transationID is not null and @id is null
	select @id = min(a.id) 
	from transactionsApproval a 
		inner join transactions t on t.id = a.transactionID 
	where a. transactionID = @transationID 
	and t.confirmStatus = -1
else if @id is not null
	select @appID = appID,
		@transationID = transactionID,
		@transferRuleID = transferRuleID 
	from transactionsApproval 
	where id = @id

select @customerID = customerID from transactionsApproval where id = @id

if @confirmed = 1
begin
	if exists(select 1 from transactionsApproval where id = @id and @userID in (approveBy1aID,approveBy1bID,approveBy1cID) and approveBy1Date is null)
		update transactionsApproval 
		set approveBy1Date = getdate()
			,approveBy1aID = case when approveBy1aID = @userID then approveBy1aID else null end
			,approveBy1bID = case when approveBy1bID = @userID then approveBy1bID else null end
			,approveBy1cID = case when approveBy1cID = @userID then approveBy1cID else null end
		where id = @id and @userID in (approveBy1aID,approveBy1bID,approveBy1cID)
	else if exists(select 1 from transactionsApproval where id = @id and @userID in (approveBy2aID,approveBy2bID,approveBy2cID) and approveBy2Date is null)
		update transactionsApproval 
		set approveBy2Date = getdate()
			,approveBy2aID = case when approveBy2aID = @userID then approveBy2aID else null end
			,approveBy2bID = case when approveBy2bID = @userID then approveBy2bID else null end
			,approveBy2cID = case when approveBy2cID = @userID then approveBy2cID else null end
		where id = @id and @userID in (approveBy2aID,approveBy2bID,approveBy2cID)
	else if exists(select 1 from transactionsApproval where id = @id and approveBy3ID = @userID and approveBy3Date is null)
		update transactionsApproval 
		set approveBy3Date = getdate()
		where id = @id and approveBy3ID = @userID
	else if exists(select 1 from transactionsApproval where id = @id and approveBy4ID = @userID and approveBy4Date is null)
		update transactionsApproval 
		set approveBy4Date = getdate()
		where id = @id and approveBy4ID = @userID
	else if exists(select 1 from transactionsApproval where id = @id and approveBy5ID = @userID and approveBy5Date is null)
		update transactionsApproval 
		set approveBy5Date = getdate()
		where id = @id and approveBy5ID = @userID

	if exists(select 1 from transactionsApproval 
				where id = @id and
					( ((approveBy1aID > 0 or approveBy1bID > 0 or approveBy1cID > 0) and approveBy1Date is null)
					or ((approveBy2aID > 0 or approveBy2bID > 0 or approveBy2cID > 0) and approveBy2Date is null)
					or (approveBy3ID > 0 and approveBy3Date is null)
					or (approveBy4ID > 0 and approveBy4Date is null)
					or (approveBy5ID > 0 and approveBy5Date is null)))
		select @waiting = isnull(ruleID,0) from transactionsApproval where id = @id
	else
	begin
		select @waiting = 0

		if @transationID is not null
		begin
			if exists(select 1 From vCustomerApp where groupID = (select fromgroupid from transactions where id = @transationID) and isnull(coldStorageID,'') = '')
				update transactions 
				set confirmStatus = 1, lastError = null, lastErrorDate = null
				where id = @transationID and confirmStatus = -1
			else
			begin
				if exists(select 1 from transactionDetails where transactionID = @transationID and signStatus > 1)
					THROW 50000,'Signature process already started. Reset not allowed',1
				else
					update transactions 
					set confirmStatus = -2
					where id = @transationID and confirmStatus = -1
			end
		end
		else if @appID is not null
			update customerApp 
			set approveDate = getdate()
			where id = @appID and approveDate is null
		else if @transferRuleID is not null
			update customerTransferRule 
			set approveDate = getdate()
			where id = @transferRuleID and approveDate is null
	end

	select @affected = @@ROWCOUNT 
end

else if  isnull(@confirmed,0) = 0 and isnull(@transferRuleID,0) > 0
begin
	update customerTransferRule set deleteDate = getdate() where id = @transferRuleID 
	delete from transactionsApproval where transferRuleID = @transferRuleID  
end

else if isnull(@confirmed,0) = 0 and isnull(@appID,0) > 0
begin
	update customerApp set deleteDate = getdate() where id = @appID 
	update customerAccount set deleteDate = getdate() where appGroupID = (select groupID from customerApp where id = @appID )
end

else if isnull(@confirmed,0) = 0 --transactions
begin
	declare @ids table (id int)

	insert into @ids
	select id 
	from transactions 
	where confirmStatus = -1
	and (
		(@transationID is not null and id = @transationID)
		or
		(@transationID is null and dateadd(HOUR,15,createDate) < getdate())
		)

	select @affected = @@ROWCOUNT 

	delete from customerAccountBalance where transactionID in (select id from @ids)
	delete from reserveTransactions where parentTransactionID in (select id from @ids)
	delete from transactionsApproval where transactionID in (select id from @ids) 
	delete from transactions where id in (select id from @ids)
end

select 'affected' = @affected, 'waiting' = @waiting , 'customerID' = @customerID , 'transationID' = @transationID, 'appID' = @appID, 'ruleID' = @transferRuleID 
select * from transactionsApproval where ruleid = @waiting and id = id 
GO


create or ALTER proc [dbo].[spSaveBalanceTrackingV2]
@data nvarchar(max) = null
as

declare @newIds table (id int) 

create table #input  (id int, 
		appID int, 
		customerID int, 
		accountID int null, 
		blockchainBalance decimal(38,18) null,
		dbBalance decimal(38,18) null,
		dbPending decimal(38,18) null,
		lastTxID int null,
		lastBlockNumber bigint null,
		doGoognessCheck tinyint null,
	
		internalID int identity(1,1),
		isGood bit null)


insert into #input (id, appID, customerID, accountID, blockchainBalance, dbBalance, dbPending, lastTxID, lastBlockNumber, doGoognessCheck)
select * 
FROM OPENJSON(@data)
	WITH
		(id int, 
		appID int, 
		customerID int, 
		accountID int, 
		blockchainBalance decimal(38,18),
		dbBalance decimal(38,18),
		dbPending decimal(38,18),
		lastTxID int,
		lastBlockNumber bigint,
		doGoognessCheck tinyint)

update #input set
	isGood = case when isnull(blockchainBalance,0) = isnull(dbBalance,0) or isnull(blockchainBalance,0) = (isnull(dbBalance,0)+isnull(dbPending,0)) then 1 else 0 end


update #input set 
	accountID = acc.id
from #input i
	inner join customerApp app on i.appID =app.id 
	left outer join customerAccount acc on app.groupID = acc.appGroupID 

--force new record if isGood changed
update #input set
	id = case when c.isGood<>isnull(i.isGood,c.isGood) then 0 when isnull(i.id,0)=0 then c.id else i.id end
from #input as i inner join
	(
		select * 
		from customerWalletBalanceTracking 
		where id in (
					select 'maxID' = max(id)

					from customerWalletBalanceTracking
					group by appID)
	) as c on i.appID = c.appID 

update #input set 
	isGood = 1
where doGoognessCheck = 0


update t    --  customerWalletBalanceTracking
set blockchainBalance = isnull(i.blockchainBalance,t.blockchainBalance),
	dbBalance = i.dbBalance,
	dbPending = i.dbPending,
	lastTxID = case when isnull(i.isGood,t.isGood)=1 then isnull(i.lastTxID,t.lastTxID) else t.lastTxID end, -- don't change in update if bad to see very first fail
	lastBlockNumber = case when isnull(i.isGood,t.isGood)=1 then isnull(i.lastBlockNumber,t.lastBlockNumber) else t.lastBlockNumber end, -- don't change in update if bad to see very first fail
	updateDate =  case when isnull(i.isGood,t.isGood)=1 then getdate() else updateDate end
from customerWalletBalanceTracking t inner join #input i on t.id = i.id 
where i.id > 0


insert customerWalletBalanceTracking(appID,accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,updatedate)
output inserted.id INTO @newIds (id)

select appID,accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,getdate()
from #input 
where isnull(id,0) <= 0


select t.id, 
	'isGood' = isnull(i.isGood,t.isGood),
	'changed' = 0,
	a.customerID,
	t.appID,
	t.accountID,
	'address' = a.bankID,
	'coinCode' = a.bankName,
	t.blockchainBalance 
from customerWalletBalanceTracking t inner join #input i on t.id = i.id 
	inner join vCustomerApp a on t.appID = a.id  
where t.id= i.id
UNION
select t.id, 
	'isGood' = t.isGood,
	'changed' = 1,
	a.customerID,
	t.appID,
	t.accountID,
	'address' = a.bankID,
	'coinCode' = a.bankName,
	t.blockchainBalance 
from customerWalletBalanceTracking t inner join @newIds i on t.id = i.id 
	inner join vCustomerApp a on t.appID = a.id  
where t.id= i.id
GO

create or ALTER proc [dbo].[spGetCustomerAppMpcAdmins]
as
select userid, publicKey, u.fname, u.lname, a.active 
from customerAppMpcAdmins a 
inner join users u on u.id = a.userID 
order by a.id
GO

create or ALTER proc [dbo].[spSaveTransactionsRecovery]
@id int,
@appID int = NULL,
@transactionID int = NULL,
@createBy int = NULL,
@admin1userID int = NULL,
@admin2userID int = NULL,
@admin1result nvarchar(MAX) = NULL,
@admin1CompleteDate datetime = NULL,
@admin2CompleteDate datetime = NULL
as

if @id <= 0
begin
	insert into transactionsRecovery (appID,transactionID,createDate,createBy,admin1userID,admin2userID)
	select @appID,@transactionID,getdate(),@createBy,@admin1userID,@admin2userID 

	select @id = SCOPE_IDENTITY()
end
else
	update transactionsRecovery set
		admin1result = isnull(@admin1result,admin1result),
		admin1CompleteDate = isnull(@admin1CompleteDate,admin1CompleteDate),
		admin2CompleteDate = isnull(@admin2CompleteDate,admin2CompleteDate)
	where id = @id

select customerID from transactions where id = (select transactionID from transactionsRecovery where id = @id)
GO

CREATE OR ALTER PROC [dbo].[spSaveBlockchainInfos]
    @jsonData NVARCHAR(MAX)
AS
BEGIN
    -- Example JSON:
    -- [
    --     {"blockchain": "eth", "variant": 1, "lastblock": 100, "oldLastblock": 50},
    --     {"blockchain": "btc", "variant": 2, "lastblock": 200, "oldLastblock": 100}
    -- ]
    
    DECLARE @BlockchainInfoTable TABLE (
        blockchain NVARCHAR(10),
        variant INT,
        lastblock BIGINT,
        oldLastblock BIGINT
    );

    INSERT INTO @BlockchainInfoTable (blockchain, variant, lastblock, oldLastblock)
    SELECT 
        JSON_VALUE(value, '$.blockchain') AS blockchain,
        JSON_VALUE(value, '$.variant') AS variant,
        JSON_VALUE(value, '$.lastblock') AS lastblock,
        JSON_VALUE(value, '$.oldLastblock') AS oldLastblock
    FROM OPENJSON(@jsonData);

    MERGE blockchainInfo AS target
    USING @BlockchainInfoTable AS source
    ON target.blockchain = source.blockchain
       AND ((target.variant IS NULL AND source.variant IS NULL) 
            OR (source.variant IS NOT NULL AND target.variant = source.variant))
    WHEN MATCHED AND target.lastblock = source.oldLastblock THEN
        UPDATE SET target.lastblock = ISNULL(source.lastblock, target.lastblock)
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (blockchain, variant, lastblock)
        VALUES (source.blockchain, source.variant, ISNULL(source.lastblock, 0));

    SELECT * 
    FROM blockchainInfo 
    INNER JOIN @BlockchainInfoTable AS tempTable 
    ON blockchainInfo.blockchain = tempTable.blockchain 
        AND ((blockchainInfo.variant IS NULL AND tempTable.variant IS NULL) 
            OR (tempTable.variant IS NOT NULL AND blockchainInfo.variant = tempTable.variant));
END
GO

create or alter function dbo.fGetKDAChain
(
	@txID nvarchar(300)
)
returns nvarchar(10)
as
begin
	declare @ind int = charindex(':',@txID)
	if @ind=0 return NULL
	return substring(@txID,@ind+1,LEN(@txID)-@ind)
end
GO

create or alter proc spGetKDAChains
as
	select distinct dbo.fGetKDAChain(txID) from (
		select txID, createDate dt, toCoinCode code,type from transactions
		union all
		select txID, confirmDate dt, coinCode code, 1 type from reserveTransactions) t
		where type=1 and code = 'KDA' and dt > DATEADD(w,-2,GETDATE()) and dbo.fGetKDAChain(txID) is not null
GO

create or alter proc spGetReportConversionLosses
	@fromCoin nvarchar(50) = null ,
	@fromDt datetime,
	@toDt datetime,
	@customerID int
as
select id,createDate, fromCoinCode, toCoinCode, fromAmountFiat, toAmountFiat, 
	'Loss $' = cast(fromAmountFiat - toAmountFiat as decimal(7,2) ), 
	'Loss %' = cast((fromAmountFiat - toAmountFiat) *100 / fromAmountFiat as decimal(7,2))
from transactions
where customerID = @customerID 
and createDate > @fromDt 
and createDate < dateadd(day,1,@todt)
and fromCoinCode != toCoinCode 
and fromAmountFiat > 0
and confirmStatus = 2
and (@fromCoin is null or fromCoinCode in (select value from string_split(@fromCoin,',')))
order by fromCoinCode, id
GO

create or alter proc spGetTransactionsForConsistencyCheck
	@fromDt datetime = null,
	@afterTx int = null
as
	declare @ids table (id int,themeId int,fiatCode nvarchar(10),customerName nvarchar(100),notificationChatID nvarchar(100), primary key (id))
	insert into @ids 
		select distinct t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
	where (@fromDt is null or t.confirmDate >= @fromDt) and
		  (@afterTx is null or t.id>@afterTx) and
		  t.confirmStatus in (2,3)
	-- 0
	SELECT 
      t.[confirmStatus]
      ,t.[type]
	   ,'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
						  when t.confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
						  else t.createDate end
	  ,t.customerID 
	  ,t.[id]
      ,t.[scheduleID]
      ,t.[parentTransactionID]
      ,'destinationProfileID' = p.id
      ,t.[fromWallet]
      ,t.[toWallet]
      ,t.[fromCoinCode]
      ,t.[toCoinCode]
      ,t.[fromAmount]
      ,t.[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
      ,t.[toAmount]
      ,t.[toAmountFiat]
      ,t.[txID]
      ,t.[confirmDate]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[notes]
      ,t.[externalPrivateInvoiceID] 
      ,t.[externalPublicInvoiceID] 
	  ,t.[externalSalesInvoiceID]
      ,t.[internalInvoiceID]
	  ,'name' = ''
	  ,'description' = ''
	  ,'fromAccountName' = ''
	  ,'fromAccountID' = 0
	  ,'toAccountName' = ''
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = null
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
	  ,t.allowedFiatLoss
	  ,t.allowedRetries
	  ,t.maxAmountOverride
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = null 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,'withdrawBankName' = null
	  ,'publicQBcat' = null
	  ,'privateQBcat' = null
	  ,t.archiveDate 
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,'activeTransactions' = 0
	  ,'detailID' = null
	  ,'detailError' = null
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = null 
	  ,'feeStatus' = null
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,ids.themeID
	  ,ids.notificationChatID
	  ,ids.CustomerName
	  ,t.estimateCoinAmount
	  ,'versionStamp' = convert(bigint,t.versionStamp) 
	FROM [dbo].[transactions] t WITH(READPAST)
		inner join @ids as ids on t.id = ids.id 
		left join [destinationProfile] p WITH(READPAST) on p.id = t.destinationProfileID
	order by sortOrder desc

	-- 1
	select t.* from reserveTransactions t
		inner join @ids as ids on t.parentTransactionID = ids.id

	-- 2
	select t.* from intermediateTransaction t
		inner join @ids as ids on t.parentTransactionID = ids.id

	-- 3
	select * from intermediateProfile where id in (select intermediateProfileID from intermediateTransaction t
													inner join @ids as ids on t.parentTransactionID = ids.id)

	-- 4
	select t.* from investTransaction t
		inner join @ids as ids on t.parentTransactionID = ids.id

	-- 5
	select b.* from bbCoinBook b
		inner join @ids as ids on b.parentTransactionID = ids.id

	-- 6
	select d.*, ids.fiatCode, ids.themeID 
	from transactionDetails d  WITH(READPAST) inner join @ids ids on ids.id = d.transactionID 
	order by d.id 

	-- 7
	select * from transactionFees f
		inner join @ids as ids on f.transactionID = ids.id

	-- 8
	select * from transactionFeeDetails d
		inner join @ids as ids on d.transactionID = ids.id

	-- 9
	select b.* from spreadBook b
		inner join @ids as ids on b.transactionID = ids.id 
GO

create or alter proc spGetCustomView
@userId int
as

select * from customView where userid = @userId and deletedate is null
GO

create or ALTER proc [dbo].[spSaveCustomView]
@id int,
@name nvarchar(50),
@userID int,
@customerID int = null,
@viewType int,
@viewData xml
as

if @viewType = 0
	update customView set deleteDate = getdate() where id = @id
else if @id < 0
begin
	insert into customView (name,userID,customerID,viewType,viewData,createDate)
	select @name,@userid,@customerID,@viewType,@viewData,getdate()

	select @id = SCOPE_IDENTITY()
end
else
	update customView set
		name = @name,
		viewData = @viewData 
	where id = @id

select 'id' = @id
GO

create or alter proc spGetNftAvailView
as
select c.id
	,'manager' = case when man.customerID > 0 then 1 else 0 end
	,'owner' = case when own.customerID  > 0 then 1 else 0 end
from customer c
	left join (select distinct customerID 
				from customerNft n 
				inner join customerNftAsset a on n.id = a.nftID
				where n.startDate <= getdate()
				and n.harvestData is not null
				and a.deleteDate is null) as man on c.id = man.customerID 
	left join (
				select distinct app.customerID 
				from customerNft n 
				inner join customerNftAsset a on n.id = a.nftID	
				inner join customerAppNft app on n.id = app.nftID
				where n.startDate <= getdate()
				and n.harvestData is not null
				and a.deleteDate is null) as own on c.id = own.customerID 
where man.customerID > 0 or own.customerID  > 0
GO

create or alter proc spFindCustomerByApp
@userID int,
@bankId NVARCHAR(100),
@bankName NVARCHAR(50)
as

select c.id, 'name' = case when uc.customerID is not null then c.name else 'known account' end
from customerApp a
	inner join customer c on c.id = a.customerID 
	left join userCustomer uc on uc.customerID = c.id and uc.userID = @userID  
where bankID = @bankId and bankName = @bankName
GO

ALTER proc [dbo].[spGetCustomerApprovalRule]
@customerID int
as

select
	r.id,
	r.createDate,
	r.createBy,
	r.ruletypeID,
	triggerBy,
	'triggerByName' = ut.fname + ' ' + ut.lname,
	approveBy1a,
	'approveBy1aName' = u1a.fname + ' ' + u1a.lname, 
	'approveBy1aMobile' = case when u1a.phoneMobile != '' and u1a.phoneMobileVerified = 1 then '+' + c1a.countryPhoneCode + u1a.phoneMobile else '' end,
	'approveBy1aEmail' = u1a.emailAddress, 
	approveBy1b,
	'approveBy1bName' = u1b.fname + ' ' + u1b.lname, 
	'approveBy1bMobile' = case when u1b.phoneMobile != '' and u1b.phoneMobileVerified = 1 then '+' + c1b.countryPhoneCode + u1b.phoneMobile else '' end,
	'approveBy1bEmail' = u1b.emailAddress, 
	approveBy1c,
	'approveBy1cName' = u1c.fname + ' ' + u1c.lname, 
	'approveBy1cMobile' = case when u1c.phoneMobile != '' and u1c.phoneMobileVerified = 1 then '+' + c1c.countryPhoneCode + u1c.phoneMobile else '' end,
	'approveBy1cEmail' = u1c.emailAddress, 
	approveBy2a,
	'approveBy2aMobile' = case when u2a.phoneMobile != '' and u2a.phoneMobileVerified = 1 then '+' + c2a.countryPhoneCode + u2a.phoneMobile else '' end,
	'approveBy2aEmail' = u2a.emailAddress, 
	'approveBy2aName' = u2a.fname + ' ' + u2a.lname, 
	approveBy2b,
	'approveBy2bMobile' = case when u2b.phoneMobile != '' and u2b.phoneMobileVerified = 1 then '+' + c2b.countryPhoneCode + u2b.phoneMobile else '' end,
	'approveBy2bEmail' = u2b.emailAddress, 
	'approveBy2bName' = u2b.fname + ' ' + u2b.lname, 
	approveBy2c,
	'approveBy2cMobile' = case when u2c.phoneMobile != '' and u2c.phoneMobileVerified = 1 then '+' + c2c.countryPhoneCode + u2c.phoneMobile else '' end,
	'approveBy2cEmail' = u2c.emailAddress, 
	'approveBy2cName' = u2c.fname + ' ' + u2c.lname, 
	approveBy3,
	'approveBy3Mobile' = case when u3.phoneMobile != '' and u3.phoneMobileVerified = 1 then '+' + c3.countryPhoneCode + u3.phoneMobile else '' end,
	'approveBy3Email' = u3.emailAddress, 
	'approveBy3Name' = u3.fname + ' ' + u3.lname, 
	approveBy4,
	'approveBy4Mobile' = case when u4.phoneMobile != '' and u4.phoneMobileVerified = 1 then '+' + c4.countryPhoneCode + u4.phoneMobile else '' end,
	'approveBy4Email' = u4.emailAddress, 
	'approveBy4Name' = u4.fname + ' ' + u4.lname, 
	approveBy5,
	'approveBy5Mobile' = case when u5.phoneMobile != '' and u5.phoneMobileVerified = 1 then '+' + c5.countryPhoneCode + u5.phoneMobile else '' end,
	'approveBy5Email' = u5.emailAddress, 
	'approveBy5Name' = u5.fname + ' ' + u5.lname, 
	fromAccountID,
	'fromAccountName' = fa.name, 
	toID,
	toType,
	'toName' = case toType when 1 then 'Gift Card' when 2 then ft.name when 3 then tp.name end,
	amountFiat,
	dayInterval
from customerApprovalRule r
	left join users uT on r.triggerBy = uT.id 
	left join users u1a on r.approveBy1a > 0 and r.approveBy1a = u1a.id
	left join country c1a on u1a.phoneMobileCountryCode != '' and c1a.countryCode = u1a.phoneMobileCountryCode 
	left join users u1b on r.approveBy1b > 0 and r.approveBy1b = u1b.id
	left join country c1b on u1b.phoneMobileCountryCode != '' and c1b.countryCode = u1b.phoneMobileCountryCode 
	left join users u1c on r.approveBy1c > 0 and r.approveBy1c = u1c.id
	left join country c1c on u1c.phoneMobileCountryCode != '' and c1c.countryCode = u1c.phoneMobileCountryCode 
	left join users u2a on r.approveBy2a > 0 and r.approveBy2a = u2a.id
	left join country c2a on u2a.phoneMobileCountryCode != '' and  c2a.countryCode = u2a.phoneMobileCountryCode 
	left join users u2b on r.approveBy2b > 0 and r.approveBy2b = u2b.id
	left join country c2b on u2b.phoneMobileCountryCode != '' and  c2b.countryCode = u2b.phoneMobileCountryCode 
	left join users u2c on r.approveBy2c > 0 and r.approveBy2c = u2c.id
	left join country c2c on u2c.phoneMobileCountryCode != '' and  c2c.countryCode = u2c.phoneMobileCountryCode 
	left join users u3 on r.approveBy3 > 0 and r.approveBy3 = u3.id
	left join country c3 on u3.phoneMobileCountryCode != '' and  c3.countryCode = u3.phoneMobileCountryCode 
	left join users u4 on r.approveBy4 > 0 and r.approveBy4 = u4.id
	left join country c4 on u4.phoneMobileCountryCode != '' and  c4.countryCode = u4.phoneMobileCountryCode 
	left join users u5 on r.approveBy5 > 0 and r.approveBy5 = u5.id
	left join country c5 on u5.phoneMobileCountryCode != '' and  c5.countryCode = u5.phoneMobileCountryCode 
	left join customerAccount fA on r.fromAccountID > 0 and fa.id = r.fromAccountID 
	left join customerAccount fT on r.toType = 2 and fT.id = r.toID 
	left join destinationProfile tP on r.toType = 3 and tP.id = r.toID
where r.customerID = @customerID 
and r.deleteDate is null
GO

create or alter proc spSaveTransactionsApproval 
@id int,
@userNote nvarchar(200)
as

update transactionsApproval set
	userNote = @userNote 
where id = @id 
GO

create or ALTER proc [dbo].[spGetLatestPoolDepositsByPoolsAndCoins]
	@daysBeforeLastTx int = 3
as
begin
	SELECT 
		p1.nftID, 
		p1.poolTypeID, 
		p1.coinCode,
		transactionDate,
		txID,
		confirmations
	FROM nftMining..poolDeposits AS p1
		JOIN (
			SELECT
				nftID, 
				poolTypeID, 
				coinCode, 
				MAX(transactionDate) AS lastTxDate
			FROM nftMining..poolDeposits
			GROUP BY nftID, poolTypeID, coinCode
		) as pt on p1.nftID = pt.nftID and p1.poolTypeID = pt.poolTypeID and p1.coinCode = pt.coinCode
	WHERE transactionDate >= dateadd(day,-@daysBeforeLastTx,pt.lastTxDate)
end;
GO
create or alter proc spGetBlockInfo
AS
	select * from blockInfo
GO
create or ALTER proc [dbo].[spSaveBlockInfos]
	@network as nvarchar(20),
	@chain as int,
	@removeOlder as bigint,
	@json AS NVARCHAR(MAX)
as

SET NOCOUNT ON

DROP TABLE IF EXISTS #JSON

select n blockNum, h blockHash, d blockDate, a UpdateAction
INTO #JSON
from OPENJSON(@json)
with (n bigint,
	h nvarchar(128),
	d datetime2,
	a tinyint) j

--declare @Network nvarchar(20)
--declare @chain int

	--select top 1 @Network = Network, @Chain = Chain from #JSON

	--DELETE bi
	--FROM  blockInfo bi WITH (NOLOCK) join #JSON b
	--	ON bi.network = @network and bi.chain = @chain and bi.blockNum = b.n
	--WHERE b.a=2

	delete from blockInfo
	where network=@network and chain=@chain and blockNum<=@removeOlder

	merge blockInfo bi
	using (select blockNum, blockHash, blockDate
		from #JSON 	where UpdateAction=1) b
	on (bi.network = @network and bi.chain = @chain and bi.blockNum = b.blockNum)
	when MATCHED and bi.blockHash <> b.blockHash then
		update set blockHash = b.blockHash, blockDate = b.blockDate
	when NOT MATCHED THEN
		insert (network, chain, blockNum, blockHash, blockDate)
		values (@network, @chain, b.blockNum, b.blockHash, b.blockDate) ;

SET NOCOUNT OFF

	SELECT [blockNum], [blockHash], [blockDate]
	FROM blockInfo WITH (NOLOCK) where network=@Network and chain=@Chain;
GO
create or alter proc spSaveBlockInfo
	@network nvarchar(20),
	@chain int = NULL,
	@blockNum bigint,
	@blockHash nvarchar(128),
	@blockDate datetime
AS
	if exists(select top 1 1 from blockInfo where network=@network and isnull(chain,-1)=isnull(@chain,-1) and blockNum=@blockNum)
		update blockinfo
		set blockHash = @blockHash,
			blockDate = @blockDate
		where network=@network and
			isnull(chain,-1)=isnull(@chain,-1) and
			blockNum=@blockNum;
	else
		insert blockInfo(network,chain,blockNum,blockHash,blockDate)
		select @network,@chain,@blockNum,@blockHash,@blockDate;
	select *
	from blockinfo
	where network=@network and
		isnull(chain,-1)=isnull(@chain,-1) and
		blockNum=@blockNum
GO
create or alter proc spUpdateRolledBackTransactions
	@blockHash nvarchar(300)
as
begin
	if len(@blockHash)=0
	begin
		RAISERROR ('Error: Block hash is empty', 16, 1)
		return -1
	end
	delete from transferEvents where blockHash = @blockHash
	if exists(select * from transactions where confirmStatus=2 and type=1 and blockHash=@blockHash)
		update transactions set confirmStatus = 10 where confirmStatus=2 and type=1 and blockHash=@blockHash
end
GO

CREATE OR alter PROC [dbo].[spSaveMissedWorkers]
    @nftID INT,
    @poolURL NVARCHAR(200) = NULL,
    @workers NVARCHAR(MAX) = NULL
AS
SET NOCOUNT ON;
	
	IF @workers is null return

	declare @workerTable table (workerName nvarchar(50))
	insert @workerTable 
	select value from string_split(@workers,',')

	-- adding missing workers if it isn't in assets
	insert into customerNftAssetMissing (nftID, poolURL, workerName, createDate)
	select
		@nftID,
		@poolURL,
		wt.workerName,
		getdate()
	from @workerTable as wt
		left join customerNftAsset as cna on cna.internalName = wt.workerName and cna.nftID = @nftID
		left join customerNftAssetMissing as cnam on cnam.workerName = wt.workerName and cnam.nftID = @nftID
	where cna.id is null and cnam.id is null

	-- In case the worker was inactive for 24 hours but was not added to assets and then appears again, reset the deleteDate
	UPDATE customerNftAssetMissing
    SET deleteDate = NULL
    FROM customerNftAssetMissing AS cnam
		JOIN @workerTable AS wt ON wt.workerName = cnam.workerName
		LEFT JOIN customerNftAsset AS cna ON cna.internalName = wt.workerName AND cna.nftID = @nftID
    WHERE cnam.nftID = @nftID AND cna.id IS NULL AND cnam.deleteDate IS NOT NULL;

	-- Set the deleteDate if the worker appears in assets or is missing from the actual @workerTable (which means it is either absent from the pool or has been inactive for 24 hours).
	UPDATE customerNftAssetMissing
	SET deleteDate = getdate()
	FROM customerNftAssetMissing as cnam
		left join customerNftAsset as cna on cna.internalName = cnam.workerName and cna.nftID = @nftID
		left join @workerTable as wt on wt.workerName = cnam.workerName
	WHERE cnam.nftID = @nftID
		AND (cnam.deleteDate is null and (cna.id is not null or wt.workerName is null))
GO

create or alter proc spGetMissingWorkers
@nftIDs nvarchar(max),
@fromDt datetime,
@toDt datetime
as

select nftID 'ID', workerName, createDate 'Detected', poolURL
from customerNftAssetMissing m
	inner join string_split(@nftIds,',') ids on m.nftID = cast(ids.value as int)
where deleteDate is null and createDate > = @fromDt and createDate < dateadd(day,1,@toDt )
order by nftID, createDate desc
GO

create or ALTER proc [dbo].[spGetActiveCustomer]
@customerID int,
@userID int
as

--running account balances
declare @balances table (customerID int, accountID int, balanceType tinyint, 
						amountFiat money, amountCoin decimal(38, 18), 
						startAmountFiat money, startAmountCoin decimal(38, 18), 
						endAmountFiat money, endAmountCoin decimal(38, 18) 
						primary key (customerID, accountID, balanceType))
insert into @balances 
select grouped.customerID,grouped.accID,1,avgFiat,avgCoin,tMin.amountFiat,tMin.amountCoin ,tMax.amountFiat,tMax.amountCoin 
from
(
	select t.customerID,t.accID,'avgCoin' = avg(t.amountCoin), 'avgFiat' = avg(t.amountFiat), 'minID'= min(t.id), 'maxID' = max(t.id) 
	from globalStaffingLookup.dbo.customerAppBalanceTimeline t 
		inner join customer c on c.id = t.customerid
	where c.id = @customerID and t.stamp > cast(dateadd(hour,-26,getdate()) as date) 
	group by t.customerID,t.accID
) as grouped
	inner join globalStaffingLookup.dbo.customerAppBalanceTimeline tMin on grouped.minID = tMin.id 
	inner join globalStaffingLookup.dbo.customerAppBalanceTimeline tMax on grouped.maxID = tMax.id 

insert into @balances 
select grouped.customerID,grouped.accID,2,avgFiat,avgCoin,tMin.amountFiat,tMin.amountCoin ,tMax.amountFiat,tMax.amountCoin 
from
(
	select t.customerID,t.accID,'avgCoin' = avg(t.amountCoin), 'avgFiat' = avg(t.amountFiat), 'minID'= min(t.id), 'maxID' = max(t.id) 
	from globalStaffingLookup.dbo.customerAppBalanceTimeline t 
		inner join customer c on c.id = t.customerid
	where c.id = @customerID and t.stamp > cast(dateadd(MONTH,-1,getdate()) as date) 
	group by t.customerID,t.accID
) as grouped
	inner join globalStaffingLookup.dbo.customerAppBalanceTimeline tMin on grouped.minID = tMin.id 
	inner join globalStaffingLookup.dbo.customerAppBalanceTimeline tMax on grouped.maxID = tMax.id 



declare @accountIDs table (accID int primary key, customerID int, groupID int, typeID int, lastBlock bigint, lastTransDt datetime)
insert into @accountIDs
select id,w.customerid,appGroupID,typeid,b.storageLastBlock,null 
from customerAccount w 
	left join walletBlocks b on w.customerID = b.customerID and blockchain ='ETH'
	--inner join userCustomer uc on w.customerID = uc.customerID and uc.userID = @userID 
where w.customerID = @customerID 
and w.deletedate is null
and typeID != 7 --internal use

update @accountIDs set 
	lastTransDt = dd.dt 
from @accountIDs ids 
	inner join 
	(
		select id.accID, max(confirmDate) dt
		from @accountIDs id inner join transactions t on fromGroupID = id.groupID
		where id.typeID in (1,2) and t.type not in (1)
		group by id.accID 
	) as dd on ids.accID = dd.accID 

--update @accountIDs set 
--	lastTransDt = case when lastTransDt < dd.dt then dd.dt else lastTransDt end 
--from @accountIDs ids 
--	inner join 
--	(
--		select id.accID, max(confirmDate) dt
--		from @accountIDs id inner join transactions t on toGroupID = id.groupID
--		where id.typeID in (1,2) and t.type in (1,9)
--		group by id.accID 
--	) as dd on ids.accID = dd.accID 



select
	c.id,
	'feeServiceWallet' = appFee.bankID,
	'avgPayment' = avgPayment.amount,
	'giftCards' = giftCards.ct,
	'newProfiles' = profiles.ct
from customer c 
	inner join theme th on th.id = c.themeID 
	inner join vCustomerApp appFee on appFee.groupID = th.feeServiceAppGroupID 
	left join (select customerID, avg(fromAmountFiat) 'amount'
					from transactions 
					where customerID = @customerID 
					and createDate > dateadd(month,-1,getdate())
					and type in (5,6)
					and createBy = @userID
					group by customerID) as avgPayment on c.id = avgPayment.customerID 
	left join (select t.customerID, count(*) 'ct'
					from destinationProfile p inner join transactions t on p.id = t.destinationProfileID 
					where p.customerID = @customerID 
					and t.createBy = @userID
					and t.createDate > dateadd(day,-1,getdate())
					and p.name like 'Gift Card %'
					group by t.customerID) as giftCards on c.id = giftCards.customerID  
	left join (select customerID, count(*) 'ct'
					from destinationProfile 
					where customerID = @customerID 
					and createBy = @userID 
					and createDate > dateadd(day,-1,getdate())
					group by customerID) as profiles on c.id = profiles.customerID 
where c.id = @customerID 


select distinct cc.*, et.decimals ,et.contractAddress,  cc.customerID, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID, et.coldStorage 
from customerCoinCode cc 
	--inner join userCustomer uc on cc.customerID = uc.customerID and uc.userID = @userID 
	left outer join etherToken et on cc.coinCode = et.coinCode and et.network = cc.network 
where cc.customerID = @customerID 

select 
	w.[id]
	,w.[customerID]
	,w.[typeID]
	,w.[name]
	,w.[investAPR]
	,w.[autoInvest]
	,w.[autoInvestStartDate]
	,ids.lastBlock 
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
	,app.lockedType
	,app.isCredit
	,app.providerId
	,app.coldStorageID 
	,app.coldStorageApproveBy
	,app.gasReplenishAppGroupID
	,'gasReplenishAppID' = gas.id 
	,'coinAmount1day' = b1.amountCoin 
	,'fiatAmount1day' = b1.amountFiat 
	,'startAmountFiat1day' = b1.startAmountFiat 
	,'startAmountCoin1day' = b1.startAmountCoin
	,'endAmountFiat1day' = b1.endAmountFiat
	,'endAmountCoin1day' = b1.endAmountCoin
	,'coinAmount1month' = b30.amountCoin 
	,'fiatAmount1month' = b30.amountFiat 
	,'startAmountFiat1month' = b30.startAmountFiat 
	,'startAmountCoin1month' = b30.startAmountCoin
	,'endAmountFiat1month' = b30.endAmountFiat
	,'endAmountCoin1month' = b30.endAmountCoin
	,'lastTransDt' = ids.lastTransDt
from customerAccount w 
	inner join @accountIDs ids on w.id = ids.accID 
	inner join vCustomerApp app on app.groupID = w.appGroupID 
	left join vCustomerApp gas on app.gasReplenishAppGroupID = gas.groupID  
	left join @balances as b1 on b1.accountID = w.id and b1.balanceType = 1
	left join @balances as b30 on b30.accountID = w.id and b30.balanceType = 2
	left join proxyZoneitem zi on app.proxyID = zi.id 
GO

create or alter proc spSaveInvestBook
	@id int,
	@dt datetime=null,
	@investID int=null,
	@transactionID int=null,
	@direction tinyint=null,
	@coinCode nvarchar(20)=null,
	@network nvarchar(10)=null,
	@amount decimal(38,18),
	@amountFiat decimal(38,18)
as
begin
	if @id<=0 and exists(select top 1 1 from investBook where @investID=investID and @transactionID=transactionID and @coinCode=coinCode and @network=network)
		select @id=id from investBook where @investID=investID and @transactionID=transactionID and @coinCode=coinCode and @network=network	

	if @id<=0
	begin
		if @dt is null or @investID is null or @transactionID is null or @direction is null or @coinCode is null or @network is null
			RAISERROR ('All parameters must be filled in', 16, 1)
		insert investBook(dt,investID,transactionID,direction,coinCode,network,amount,amountFiat)
		select @dt,@investID,@transactionID,@direction,@coinCode,@network,@amount,@amountFiat
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investBook
		set amount=@amount, amountFiat=@amountFiat
		where id=@id
		select id from investBook where id=@id
	end
end
go

create or alter proc spGetInvestBook
	@customerID int,
	@investID int = null,
	@transactionID int = null,
	@fromDt datetime = null,
	@toDt datetime = null
as
	select *
	from investBook l
	inner join invest i on l.investID=i.id
	where i.customerID = @customerID and
		(@investID is null or investID=@investID) and
		(@fromDt is null or dt>=@fromDt) and
		(@toDt is null or dt<=@toDt) and
		(@transactionID is null or l.transactionID=@transactionID)
go
create or alter proc spSaveInvestPosition
	@id int,
	@investID int,
	@coinCode nvarchar(20),
	@network nvarchar(10),
	@balance decimal(38, 18) = NULL,
	@earned decimal(38, 18) = NULL
as
begin
	if @id<=0 and exists(select * from investPosition where investID=@investID and coinCode=@coinCode and network=@network)
		select @id=id from investPosition where investID=@investID and coinCode=@coinCode and network=@network
	if @id<=0
	begin
		
		insert investPosition(investID,coinCode,network,balance,earned,updateDate)
		select @investID,@coinCode,@network,@balance,@earned, getdate()
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investPosition
		set balance = isnull(@balance,balance),
			earned = isnull(@earned,earned),
			updateDate = getdate()
		where id = @id
		select id from investPosition where id=@id
	end
end
go
create or alter proc spGetInvestPosition
	@customerID int,
	@investID int = null
as
	select *
	from investPosition p
	inner join invest i on p.investID=i.id
	where i.customerID=@customerID and
		(@investID is null or i.id=@investID)
go
create or ALTER proc [dbo].[spSaveInvestOffer]
	@id int,
	@providerID int, -- set this to 0 to mark deleted
	@poolKey nvarchar(100), -- set this to empty string to mark deleted
	@name nvarchar(20) = NULL,
	@network nvarchar(20) = NULL,
	@protocol nvarchar(20) = NULL,
	@feeTier decimal(8, 3) = NULL,
	@tvl decimal(18, 0) = NULL,
	@apy decimal(8, 3) = NULL,
	@rewardAPY decimal(8, 3) = NULL,
	@vol1 decimal(18, 0) = NULL,
	@vol30 decimal(18, 0) = NULL,
	@coinCode1 nvarchar(10) = NULL,
	@coinCode2 nvarchar(10) = NULL
as
begin
	if @id<=0 and exists(select * from investOffer where poolKey=@poolKey)
		select @id = id from investOffer where poolKey=@poolKey
	if @id<=0
	begin
		insert investOffer(providerID,poolKey,name,network,protocol,feeTier,tvl,apy,rewardAPY,vol1,vol30,createDate,coinCode1,coinCode2)
		select @providerID,@poolKey,@name,@network,@protocol,@feeTier,@tvl,@apy,@rewardAPY,@vol1,@vol30,getdate(),@coinCode1,@coinCode2
		select SCOPE_IDENTITY() id
	end
	else
	begin
		if @providerID=0 and datalength(@poolKey)=0
		begin
			update investOffer
			set deleteDate = getdate()
			where id=@id
			select * from investOffer where id=@id
		end
		else
		begin
			if not exists(select 1 from investOfferTVL where offerID = @id and createDate > DATEADD(hour,-1,getdate()))
				insert into investOfferTVL (offerID,tvl,createDate) 
				select @id, tvl, createDate from investOffer where id = @id and tvl > 0

			update investOffer
			set name=isnull(@name,name),
				network=isnull(@network,network),
				protocol=isnull(@protocol,protocol),
				feeTier=isnull(@feeTier,feeTier),
				tvl=isnull(@tvl,tvl),
				apy=isnull(@apy,apy),
				rewardAPY=isnull(@rewardAPY,rewardAPY),
				vol1=isnull(@vol1,vol1),
				vol30=isnull(@vol30,vol30),
				deleteDate = null,
				createDate=getdate(),
				coinCode1=isnull(@coinCode1,coinCode1),
				coinCode2=isnull(@coinCode2,coinCode2),
				tvl3 = (select avg(tvl) from investOfferTVL where offerID = @id and createDate > DATEADD(day,-4,getdate())),
				tvl30 = (select avg(tvl) from investOfferTVL where offerID = @id and createDate > DATEADD(day,-31,getdate()))
			where id=@id

			select * from investOffer where id=@id
		end
	end
end
go
create or ALTER proc [dbo].[spGetInvestOffer]
	@providerID int=null,
	@poolKey nvarchar(100)=null,
	@includeDeleted bit=0
as
	select * from investOffer
	where (@includeDeleted>0 or deleteDate is null) 
		and (
			(@providerID is null or providerID=@providerID) or
			(@poolKey is null or poolKey=@poolKey)
		)
		and (
			providerID !=2 or (apy > 0 and name in (select code from coin))
		)
go
create or alter proc spSaveInvestBalance
	@id int,
	@investID int,
	@principalBalanceCoin decimal(38, 18) = NULL,
	@principalBalanceFiat money = NULL,
	@deposits decimal(38, 18) = NULL,
	@depositsFiat money = NULL,
	@withdrawals decimal(38, 18) = NULL,
	@withdrawalsFiat money = NULL,
	@principalRunningBalanceCoin decimal(38, 18) = NULL,
	@principalRunningBalanceFiat money = NULL,
	@earnBalanceCoin decimal(38, 18) = NULL,
	@earnBalanceFiat money = NULL
AS
begin
	if @deposits is null
		select @deposits = sum (amount), @depositsFiat = sum (amountFiat) from investbook where investID=@investID and direction=1
	if @withdrawals is null
		select @withdrawals = sum (amount), @withdrawalsFiat = sum (amountFiat) from investbook where investID=@investID and direction=2
	if @principalBalanceCoin is null
	begin
		select @principalBalanceCoin = 0
		select @principalBalanceFiat = 0
		declare @dir tinyint, @am decimal(38, 18), @af money
		declare c1 cursor for select direction,amount,amountFiat from investBook where investID=@investID order by dt
		open c1
		fetch next from c1 into @dir,@am,@af
		while @@fetch_status=0
		begin
			if @dir=1
				select @principalBalanceCoin += @am, @principalBalanceFiat += @af
			else if @dir=2
			begin
				if @principalBalanceCoin >= @am
					select @principalBalanceCoin -= @am
				else
					select @principalBalanceCoin = 0

				if @principalBalanceFiat >= @af
					select @principalBalanceFiat -= @af
				else
					select @principalBalanceFiat = 0
			end
			fetch next from c1 into @dir,@am,@af
		end
		close c1;
		deallocate c1;
	end

	if @id<=0
	begin
		insert investBalance(investID,principalBalanceCoin,principalBalanceFiat,deposits,depositsFiat,withdrawals,withdrawalsFiat,
			principalRunningBalanceCoin,principalRunningBalanceFiat,earnBalanceCoin,earnBalanceFiat,createDate)
		select @investID,@principalBalanceCoin,@principalBalanceFiat,@deposits,@depositsFiat,@withdrawals,@withdrawalsFiat,
			@principalRunningBalanceCoin,@principalRunningBalanceFiat,@earnBalanceCoin,@earnBalanceFiat,getdate()
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investBalance
		set principalBalanceCoin=isnull(@principalBalanceCoin,principalBalanceCoin),
			principalBalanceFiat=isnull(@principalBalanceFiat,principalBalanceFiat),
			deposits=@deposits,
			depositsFiat=@depositsFiat,
			withdrawals=@withdrawals,
			withdrawalsFiat=@withdrawalsFiat,
			principalRunningBalanceCoin=isnull(@principalRunningBalanceCoin,principalRunningBalanceCoin),
			principalRunningBalanceFiat=isnull(@principalRunningBalanceFiat,principalRunningBalanceFiat),
			earnBalanceCoin=isnull(@earnBalanceCoin,earnBalanceCoin),
			earnBalanceFiat=isnull(@earnBalanceFiat,earnBalanceFiat)
		where id=@id
		select * from investBalance where id=@id
	end
end
go
create or alter proc spGetInvestBalance
	@customerID int=null,
	@investID int=null,
	@fromDt datetime=null,
	@toDt datetime=null
as
begin
	if @customerID is null and @investID is null and @fromDt is null and @toDt is null
		raiserror ('Need search criteria', 16, 1)
	select *
	from investBalance b
	inner join invest i on b.investID=i.id
	where (@customerID is null or i.customerID=@customerID) and
		(@investID is null or investID=@investID) and
		(@fromDt is null or b.createDate>=@fromDt) and
		(@toDt is null or b.createDate<=@toDt)
end
go
create or alter proc spSaveInvestment
	@id int,
	@status int,
	@customerID int = NULL,
	@transactionID int = NULL,
	@appID int = null,
	@providerID int = NULL,
	@offerID int = NULL,
	@providerAccountID nvarchar(256) = NULL,
	@createBy int = NULL,
	@expectedTx int = NULL
as
begin
	if @id<=0 and exists(select top 1 1 from invest where transactionID=@transactionID)
		select @id= id from invest where transactionID=@transactionID
	if @id<=0
	begin

		insert invest(customerID,transactionID,appID,providerID,offerID,providerAccountID,createBy,createDate,status,expectedTx)
		select @customerID,@transactionID,@appID,@providerID,@offerID,@providerAccountID,@createBy,getdate(),@status,@expectedTx
		select @id = SCOPE_IDENTITY()
	end
	else
	begin
		update invest
		set status = @status,
			expectedTx = isnull(@expectedTx,expectedTx),
			providerAccountID = isnull(@providerAccountID,providerAccountID)
		where id=@id	
	end
	select * from invest where id=@id
end
go
create or alter proc spGetInvestment
	@customerID int = 0,
	@investID int = 0,
	@includeCompleted bit = 0
as
begin
	declare @ids as table(id int)

	insert @ids(id) select id from invest
	where (@customerID = 0 or customerID=@customerID) and
		(@investID = 0 or id=@investID) and
		(@includeCompleted = 1 or status not in(2,3));

	select i.*
	from invest i
	inner join @ids as ids on i.id = ids.id;

	if @customerID = 0 and @investID = 0 and @includeCompleted = 0
	begin
		select p.*
		from investPosition p
		inner join @ids as ids on p.investID = ids.id;

		select b.*
		from investBalance b
		inner join (
			select investID, max(createDate) dt
			from investBalance b1
			inner join @ids as ids on b1.investID = ids.id
			group by investID) a on b.investID = a.investID and b.createDate=a.dt;
	end
end
go

create or ALTER proc [dbo].[spGetInvest]
@customerID int 
as

drop table if exists #ids;

create  table #ids(id int, appID int, coinCode nvarchar(10), startDt datetime, lastDt datetime,yestDt datetime,monthDt datetime, prevMonthDt datetime)

insert into #ids 
select 
	i.id,
	i.appID,
	app.bankName,
	min(b.createDate) [min_createDate],
	max(b.createDate) [max_createDate]
	,isnull(case when min(b.createDate) < max(b2.createDate) then max(b2.createDate) else  min(b.createDate) end ,max(b.createDate))
	,NULL
	,NULL
from invest i
	inner join investOffer o on i.offerID = o.id 
	inner join customerApp app on i.appID = app.id 
	inner join investBalance b on i.id =   b.investID 
	left join investBalance b2 on i.id = b2.investID and b2.createDate < cast(getdate() as date) and b2.earnBalanceCoin > 0
where i.customerid = @customerID
	and i.status != 3
group by i.id, i.appID, app.bankName
--having --max(b.createDate) > DATEADD(day,-3,getdate()) 
--	isnull(max(b.createDate),getdate()) >= isnull(max(b2.createDate),'1/1/2000')
	--and isnull(max(b.createDate),getdate()) >= isnull(max(b3.createDate),'1/1/2000')

; WITH CTE AS
(
select 
	i.id,
	monthDt=isnull(case when min(b.createDate) < max(b3.createDate) then max(b3.createDate) else  max(b.createDate) end ,max(b.createDate))
from invest i
	inner join investOffer o on i.offerID = o.id 
	inner join customerApp app on i.appID = app.id 
	left join investBalance b on i.id = b.investID 
	left join investBalance b3 on i.id = b3.investID and b3.createDate < dateadd(day,-30,cast(getdate() as date)) and b3.earnBalanceCoin > 0
where i.customerid = @customerID
	and i.status != 3
group by i.id, i.appID, app.bankName 
)
UPDATE #ids
SET monthDt = i.monthDt
FROM  #ids join CTE i on #ids.id = i.id

; WITH CTE AS
(
select 
	i.id,
	prevMonthDt=isnull(case when min(b.createDate) < max(b4.createDate) then max(b4.createDate) else  max(b.createDate) end ,max(b.createDate))
from invest i
	inner join investOffer o on i.offerID = o.id 
	inner join customerApp app on i.appID = app.id 
	left join investBalance b on i.id = b.investID 
	left join investBalance b4 on i.id = b4.investID and b4.createDate < dateadd(day,-60,cast(getdate() as date)) and b4.earnBalanceCoin > 0
where i.customerid = @customerID
	and i.status != 3
group by i.id, i.appID, app.bankName 
)
UPDATE #ids
SET prevMonthDt = i.prevMonthDt
FROM  #ids join CTE i on #ids.id = i.id

--SELECT * FROM #ids


select 
	i.id,
	i.appID,
	i.offerID,
	i.providerAccountID,
	i.createDate,
	o.name,
	o.protocol,
	o.feeTier, 
	o.coinCode1,
	o.coinCode2,
	o.providerID,
	o.apy,
	o.rewardAPY,

	'todayDepositFiat' =  isnull((select depositsFiat from investBalance where investID = ids.id and createDate = ids.lastDt ),0),
	'todayWithdrawFiat' =  isnull((select withdrawalsFiat from investBalance where investID = ids.id and createDate = ids.lastDt ),0),
	'monthDepositFiat' =  isnull((select depositsFiat from investBalance where investID = ids.id and createDate = ids.monthDt ),0),
	'monthWithdrawFiat' =  isnull((select withdrawalsFiat from investBalance where investID = ids.id and createDate = ids.monthDt ),0),
	'todayBalanceFiat' = isnull((select principalRunningBalanceFiat + isnull(earnBalanceFiat,0) from investBalance where investID = ids.id and createDate = ids.lastDt ),0),
	'monthBalanceFiat' = isnull((select principalRunningBalanceFiat + isnull(earnBalanceFiat,0) from investBalance where investID = ids.id and createDate = ids.monthDt ),0),
	'todayEarnFiat' = isnull((select earnBalanceFiat from investBalance where investID = ids.id and createDate = ids.lastDt ),0),
	'yestEarnFiat' = isnull((select earnBalanceFiat from investBalance where investID = ids.id and createDate = ids.yestDt ),0),
	'monthEarnFiat' = isnull((select earnBalanceFiat from investBalance where investID = ids.id and createDate = ids.monthDt ),0)
from #ids ids inner join invest i on i.id = ids.id 
	inner join investOffer o on i.offerID = o.id 


select p.* 
from investPosition p inner join #ids ids on p.investID = ids.id
Go


create or ALTER proc [dbo].[spGetInvestTimeline]
@customerID int,
@type int
as

declare @ids table (id int)

insert into @ids
select max(b.id) 
from invest i inner join investBalance b on i.id = b.investID 
where i.customerID = @customerID 
and b.createDate > DATEADD(DAY,-90,getdate())
group by i.id, cast(b.createDate as date)


if @type=1  --total
	select 'label' = FORMAT(b.createDate, 'ddd MMM dd')
		, 'dt' = convert(datetime,FORMAT(b.createDate, 'MM/dd/yyyy'))
		, 'principal' = sum(principalRunningBalanceFiat)
		, 'earn' = sum(earnBalanceFiat)
		, 'name' = 'Total'
		, 'id' = 0
	from @ids i inner join investBalance b on i.id = b.id 
	group by FORMAT(b.createDate, 'ddd MMM dd'), convert(datetime,FORMAT(b.createDate, 'MM/dd/yyyy'))
	order by convert(datetime,FORMAT(b.createDate, 'MM/dd/yyyy'))
else if @type = 2  --specific
	select 'label' = FORMAT(b.createDate, 'ddd MMM dd')
		, 'dt' = convert(datetime,FORMAT(b.createDate, 'MM/dd/yyyy'))
		, 'principal' = sum(principalRunningBalanceFiat)
		, 'earn' = sum(earnBalanceFiat)
		, 'name' = o.name 
		, 'id' = b.investID 
	from invest i 
		inner join investBalance b on i.id = b.investID 
		inner join @ids ids on ids.id = b.id 
		left join investOffer o on o.id = i.offerID 
	where customerid = @customerID 
	and b.createDate > DATEADD(month,-3,getdate())
	group by b.investID, o.name, FORMAT(b.createDate, 'ddd MMM dd'), convert(datetime,FORMAT(b.createDate, 'MM/dd/yyyy'))
	order by convert(datetime,FORMAT(b.createDate, 'MM/dd/yyyy'))
GO

ALTER proc [dbo].[spSaveTransactionCancelBy]
@id int,
@cancelBy int,
@ticketID int
as

if @ticketID = 0 and 
	(
	exists(select 1 from transactions where id = @id and isnull(exchangeTicketID,0) > 0)
	or
	exists(select 1 from reserveTransactions where parentTransactionID = @id and confirmStatus in (2,4,7,8))
	)
begin
	select 'result'= 0, id, exchangeTicketID 
	from transactions 
	where id = @id
end
else
begin
	update transactions set
		cancelBy = @cancelBy,
		confirmStatus = case when confirmStatus =-2 then 1 else confirmStatus end,
		exchangeState = 202
	where id = @id

	select 'result'= 1, id, exchangeTicketID 
	from transactions 
	where id = @id
end
GO

create or alter proc spGetReportInvestOfferTVL
as
select o.protocol, o.name, t.createDate, t.tvl 
from invest i 
	inner join investOffer o on i.offerID = o.id
	inner join investOfferTVL t on o.id = t.offerID 
where i.status != 3
order by o.id, t.createDate 
GO

create or ALTER proc [dbo].[spGetPoolPackages]
@customerID int,
@filterClientID int
as

declare @ids table (id int, managerID int, clientID int, managerName nvarchar(50), clientName nvarchar(50))

insert @ids (id, managerID,clientID,managerName,clientName)
select n.id, n.customerID, max(app.customerID), max(cM.name), max(cC.name) 
from customerNft n
	inner join customerAppNft app on n.id = app.nftID 
	inner join customer cC on app.customerID = cC.id
	inner join customer cM on n.customerID = cM.id
where n.startDate <= getdate() and n.harvestData is not null and n.pauseDate is null
and (n.customerID = @customerID or app.customerID = @customerID)
and (@filterClientID = 0 or app.customerID = @filterClientID)
group by n.id,n.customerID 

select n.id 'nftID', max(w.createDate) 'dt', stat.poolTypeID  
into #workerstats
from @ids n 
	inner join nftMining.dbo.nftMininStatsWorkers w  with (NOLOCK) on n.id = w.nftID 
	inner join 
	(
		select n.id 'nftID', max(s.poolTypeID) 'poolTypeID'
		from @ids n
			inner join nftMining.dbo.nftMiningStats s with (NOLOCK) on n.id = s.nftID 
		where  s.createdate > dateadd(day,-3,getdate()) and s.hashrate is not null
		group by n.id
	) as stat on n.id = stat.nftID 
where w.createdate > dateadd(day,-3,getdate()) 
group by n.id, stat.poolTypeID


select n.id, n.name, ids.managerID,ids.clientID,ids.managerName,ids.clientName, 
	n.locationID, l.name 'location', l.state, l.country, n.vendorFees, n.harvestData, 
	n.locationCost, n.locAdminCost, n.locHostingCost, n.locOnsiteCost, n.locRemoteCost,
	algorithm,ctAll,ctActive, ctPartial, currentHashrate, hourHashrate, daily.hashrate 'dailyHashrate', poolTypeId     
from customerNft n 
	inner join @ids ids on n.id = ids.id 
	inner join customerNftLocation l on l.id = n.locationID  
	left join 
	(
		select n.id, count(*)  'ctAll', max(a.algorithm) 'algorithm'
		from customerNft n 
			inner join customerNftAsset a on n.id = a.nftID
		where n.startDate <= getdate()
			and n.harvestData is not null
			and a.deleteDate is null
		group by n.id
	) as a1 on n.id = a1.id
	left join 
	(
		select n.id, count(*)  'ctActive', sum(w.minHashrateDec) 'currentHashrate', sum(w.hourHashrateDec) 'hourHashrate', max(dts.poolTypeId) 'poolTypeId'
		from @ids n 
			inner join customerNftAsset a on n.id = a.nftID
			inner join #workerstats as dts on n.id = dts.nftID 
			inner join nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) on w.assetID = a.id and w.createDate = dts.dt 
		where a.deleteDate is null
			and w.activeStatus = 1
		group by n.id
	) as a2 on n.id = a2.id
	left join 
	(
		select n.id, count(*)  'ctPartial'
		from @ids n 
			inner join customerNftAsset a on n.id = a.nftID
			inner join #workerstats as dts on n.id = dts.nftID 
			inner join nftMining.dbo.nftMininStatsWorkers w with (NOLOCK) on w.assetID = a.id and w.createDate = dts.dt 
		where a.deleteDate is null
			and w.activeStatus in (2,3)
		group by n.id
	) as a3 on n.id = a3.id
	left join
	(
		select nftID, 'hashrate' = avg(hashrate)
		from nftMining.dbo.nftMiningStats with (NOLOCK)
		where stamp >= dateadd(DAY,-72,getdate())
			and hashrate is not null
		group by nftID
	) as daily on n.id = daily.nftID 

select b.* 
From @ids n 
	inner join customerNftPendingBalance b on n.id = b.nftID 
where balance > 0

select d.nftID, d.coinCode, 'fiatAmount' = sum(d.fiatAmount), 'coinAmount' = sum(d.coinAmount) 
From @ids n 
	inner join nftMining.dbo.poolDeposits d on n.id = d.nftID 
where d.createDate > dateadd(day,-30,getdate())
group by d.nftID , d.coinCode 

select d.nftID, d.coinCode, 'fiatAmount' = sum(d.fiatAmount), 'coinAmount' = sum(d.coinAmount) 
From @ids n 
	inner join nftMining.dbo.poolDeposits d on n.id = d.nftID 
group by d.nftID, d.coinCode

select app.id,app.groupID,a.id 'accountID', app.customerID, appD.nftID, app.bankID, app.bankName, app.network, 
	isnull(appD.createDate,app.createDate) 'createDate',
	tt.createDate 'transactionDate',
	tt.toAmount 'transactionAmount',
	t.toAmountTotal 'transactionAmount3m',
	t.ct 'transactionCount'
from @ids n
	inner join customerNftDepositApps appD on n.id = appD.nftID 
	inner join vCustomerApp app on app.id = appD.depositAppID 
	inner join customerAccount a on app.groupID = a.appGroupID 
	left join 
		(
			select t.toGroupID, max(t.id) 'id' , sum(toAmount) 'toAmountTotal', count(1) 'ct'
			from transactions t with (nolock) 
				inner join @ids ids on t.customerID = ids.clientID 
			where t.createDate > DATEADD(month,-3,getdate()) and t.type = 1
			group by t.toGroupID 
		) as t on app.groupID = t.toGroupID 
	left join transactions tt on tt.id = t.id 

drop table #workerstats
go

create or ALTER proc [dbo].[spGetPoolDepoits]
@customerID int = null,
@nftID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@includeDeposit bit = null,
@includeChart bit = null
as

declare @ids table (id int, managerID int, clientID int, locationID int, 
					algo varchar(20), assetCount int, maxOutput decimal(12,6), maxPower decimal(38,6),
					ratio numeric(38,0), presentation char(1))

insert @ids (id, managerID,clientID,locationID,algo,assetCount,maxOutput,maxPower,ratio,presentation)
select n.id, n.customerID, max(app.customerID),n.locationID, 
	asset.algorithm, asset.ct, asset.output,asset.power,
	'ratio' = case 
					when asset.algorithm = 'Scrypt' then 1
					when asset.algorithm = 'SHA-256' then 1000
					when asset.algorithm = 'KHeavyHash' then 1000
					when asset.algorithm = 'Etchash' then .001
					when asset.algorithm = 'Kadena' then 1000
			end,
	'presentation' = case 
					when asset.algorithm = 'Scrypt' then 'G'
					when asset.algorithm = 'SHA-256' then 'T'
					when asset.algorithm = 'KHeavyHash' then 'T'
					when asset.algorithm = 'Etchash' then 'M'
					when asset.algorithm = 'Kadena' then 'T'
			end
from customerNft n
	inner join customerAppNft app on n.id = app.nftID 
	inner join (select nftId, 'output' = sum(a.output), 'power' = sum(a.power), 'algorithm' = max(a.algorithm) , 'ct' = count(a.id) 
					from customerNftAsset a where a.deleteDate is null 
					group by nftID
				) as asset on asset.nftID = n.id 
where n.startDate <= getdate() and n.harvestData is not null and n.pauseDate is null
and (
		(@nftID is not null and n.id = @nftID)
		or (@nftID is null and (n.customerID = @customerID or app.customerID = @customerID))
    )
group by n.id,n.customerID, n.locationID,asset.algorithm, asset.ct, asset.output,asset.power 


select top 1000 
	d.* 
from nftMining.dbo.poolDeposits d
	inner join @ids ids on ids.id = d.nftid
where (@fromDt is null or createDate > @fromDt)
and (@toDt is null or createDate < dateadd(day,1,@toDt))
and @includeDeposit = 1
order by createDate desc


select top 1000
	'label' = FORMAT(cast(d.createDate as date), 'ddd MMM dd'),
	nftid,
	coinCode,
	'fiatPerG' = avg(d.fiatPerG),
	'coinPerG' = avg(d.coinPerG),
	'avghashrate' = avg(avghashrate),
	'kwUsed' = sum(kwUsed),
	'costPerG' = sum(kwUsed) * max(d.locationCost) / avg(avghashrate),
	'fiatTotalGross' = sum(d.fiatAmount),
	'fiatTotalCost' = sum(kwUsed) * max(d.locationCost)
from nftMining.dbo.poolDeposits d
	inner join @ids as ids on d.nftID = ids.id
where (@fromDt is null or d.createDate > @fromDt)
	and (@toDt is null or d.createDate < dateadd(day,1,@toDt))
	and avgHashrate > 0
	and @includeChart = 1
group by cast(d.createDate as date), nftid, coinCode 
order by cast(d.createDate as date)


if @nftID is null --dashboard view
begin
	declare @movingAvg table (dt datetime, fiatAmount money)
	
	insert into @movingAvg
	SELECT
		createDate as dt,
		AVG(fiatAmount) OVER (
			ORDER BY createDate
			ROWS BETWEEN 6 PRECEDING AND CURRENT ROW
		) AS moving_avg_7day
	FROM
		(select  'createDate'=cast(createDate as date),
			'fiatAmount' = sum(fiatAmount)
			from  nftMining.dbo.poolDeposits d
				inner join @ids as ids on d.nftID = ids.id
			where (@fromDt is null or d.createDate > dateadd(day,-7,@fromDt))
				and (@toDt is null or d.createDate < dateadd(day,1,@toDt))
			group by cast(createDate as date)) as p
	ORDER BY
		createDate

	select top 1000
		'label' = FORMAT(d.createDate, 'ddd MMM dd'),
		'name' = '',
		'fiatPerG' = 0,
		'coinPerG' = 0,
		'avghashrate' = avg(avghashrate),
		'kwUsed' = sum(kwUsed),
		'costPerG' = 0,
		'fiatTotalGross' = sum(d.fiatAmount),
		'fiatTotalCost' = sum(kwUsed) *  max(locationCost),
		'ratio' = max(ratio),
		'presentation' = max(presentation),
		'ma7fiat' = avg(ma.fiatAmount)
	from (
			select 'createDate' = cast(d.createDate as date),
				ids.algo,d.fiatPerG,d.coinPerG,avghashrate,fiatAmount,ratio,presentation,locationCost,
				'kwUsed' = case when coinCode in ('LTC','PEP','LKY','BEL','JKC') then 0 else kwUsed end

			from nftMining.dbo.poolDeposits d
				inner join @ids as ids on d.nftID = ids.id
			where (@fromDt is null or d.createDate > @fromDt)
				and (@toDt is null or d.createDate < dateadd(day,1,@toDt))
				and avgHashrate > 0
		 ) as d
		 left join @movingAvg as ma on cast(d.createDate as date) = ma.dt 
	group by d.createDate
	order by d.createDate

	select top 1000
		'label' = FORMAT(cast(d.createDate as date), 'ddd MMM dd'),
		'name' = coinCode,
		'fiatPerG' = avg(d.fiatPerG),
		'coinPerG' = avg(d.coinPerG),
		'avghashrate' = avg(avghashrate),
		'kwUsed' = case when coinCode in ('LTC','PEP','LKY','BEL','JKC') then 0 else sum(kwUsed) end,
		'costPerG' = case when coinCode in ('LTC','PEP','LKY','BEL','JKC') then 0 else sum(kwUsed) *  max(d.locationCost) / avg(avghashrate) end,
		'fiatTotalGross' = sum(d.fiatAmount),
		'fiatTotalCost' = case when coinCode in ('LTC','PEP','LKY','BEL','JKC') then 0 else sum(kwUsed) *  max(d.locationCost) end,
		'ratio' = max(ratio),
		'presentation' = max(presentation),
		'dt' = cast(d.createDate as date)
	from nftMining.dbo.poolDeposits d
		inner join @ids as ids on d.nftID = ids.id
	where (@fromDt is null or d.createDate > @fromDt)
		and (@toDt is null or d.createDate < dateadd(day,1,@toDt))
		and avgHashrate > 0
	group by cast(d.createDate as date), coinCode
	order by cast(d.createDate as date)

	select top 1000
		'label' = FORMAT(d.createDate, 'ddd MMM dd'),
		'name' = d.algo,
		'fiatPerG' = avg(d.fiatPerG),
		'coinPerG' = avg(d.coinPerG),
		'avghashrate' = avg(avghashrate),
		'kwUsed' = sum(kwUsed),
		'costPerG' = sum(kwUsed) *  max(locationCost) / avg(avghashrate),
		'fiatTotalGross' = sum(d.fiatAmount),
		'fiatTotalCost' = sum(kwUsed) *  max(locationCost),
		'ratio' = max(ratio),
		'presentation' = max(presentation),
		'dt' = d.createDate
	from (
			select 'createDate' = cast(d.createDate as date),
				ids.algo,d.fiatPerG,d.coinPerG,avghashrate,fiatAmount,ratio,presentation,locationCost,
				'kwUsed' = case when coinCode in ('LTC','PEP','LKY','BEL','JKC') then 0 else kwUsed end

			from nftMining.dbo.poolDeposits d
				inner join @ids as ids on d.nftID = ids.id
			where (@fromDt is null or d.createDate > @fromDt)
				and (@toDt is null or d.createDate < dateadd(day,1,@toDt))
				and avgHashrate > 0
		 ) as d
	group by d.createDate, algo
	order by d.createDate

	select top 1000
		'label' = FORMAT(d.createDate, 'ddd MMM dd'),
		l.name,
		'fiatPerG' = avg(d.fiatPerG),
		'coinPerG' = avg(d.coinPerG),
		'avghashrate' = avg(avghashrate),
		'kwUsed' = sum(kwUsed),
		'costPerG' = sum(kwUsed) *  max(locationCost) / avg(avghashrate),
		'fiatTotalGross' = sum(d.fiatAmount),
		'fiatTotalCost' = sum(kwUsed) *  max(locationCost),
		'ratio' = max(ratio),
		'presentation' = max(presentation),
		'totalMiners' = totalMiners,
		'activeMiners' = activeMiners,
		'production' = case when isnull(activeMiners,0) = 0 or isnull(maxOutput,0) = 0 then 0 else round(avg(avghashrate) /  (maxOutput * (cast(activeMiners as decimal(38,2)))  / activeMiners) / 10,2) end,
		'upTime' = case when isnull(totalMiners,0) = 0 then 0 else activeMiners * 100 / totalMiners end
	from (
			select 'createDate' = cast(d.createDate as date),
				ids.algo,d.fiatPerG,d.coinPerG,avghashrate,fiatAmount,ratio,presentation,locationCost,locationID,ids.maxOutput,totalMiners,activeMiners,
				'kwUsed' = case when coinCode in ('LTC','PEP','LKY','BEL','JKC') then 0 else kwUsed end

			from nftMining.dbo.poolDeposits d
				inner join @ids as ids on d.nftID = ids.id
				left join (select nftID, 'createDate' = cast(createDate as date), 'totalMiners' = floor(avg(totalMiners)), 'activeMiners' = floor(avg(activeMiners)) 
							from nftMining.dbo.nftMiningStats where (@fromDt is null or createDate > @fromDt) and (@toDt is null or createDate < dateadd(day,1,@toDt))
							group by nftID, cast(createDate as date)
						) as production on production.nftid = d.nftID and production.createDate = cast(d.createDate as date)
			where (@fromDt is null or d.createDate > @fromDt)
				and (@toDt is null or d.createDate < dateadd(day,1,@toDt))
				and avgHashrate > 0
		 ) as d
		inner join customerNftLocation l on locationID = l.id 
	group by d.createDate, l.id,l.name, maxOutput,totalMiners,activeMiners 
	order by d.createDate

	select top 1000
		'label' = FORMAT(d.createDate, 'ddd MMM dd'),
		aa.name,
		'fiatPerG' = 0,
		'coinPerG' = 0,
		'avghashrate' = avg(avghashrate),
		'kwUsed' = 0,
		'costPerG' = 0,
		'fiatTotalGross' = (avg(aa.pw) * 100 / sum(kwUsed)) * sum(d.fiatAmount) / 100,
		'fiatTotalCost' =  (avg(aa.pw) * 100 / sum(kwUsed)) * (sum(kwUsed) *  max(locationCost)) / 100  ,
		'ratio' = max(ratio),
		'presentation' = max(presentation),
		'workingMiners' = floor(sum(kwUsed) / 24 / avg(aa.pw))
	from (
			select 'createDate' = cast(d.createDate as date),ids.id,
				ids.algo,d.fiatPerG,d.coinPerG,avghashrate,fiatAmount,ratio,presentation,locationCost,
				'kwUsed' = case when coinCode in ('LTC','PEP','LKY','BEL','JKC') then 0.01 else kwUsed end

			from nftMining.dbo.poolDeposits d
				inner join @ids as ids on d.nftID = ids.id
			where (@fromDt is null or d.createDate > @fromDt)
				and (@toDt is null or d.createDate < dateadd(day,1,@toDt))
				and avgHashrate > 0
		 ) as d
		inner join (
			select ids.id, name, 'pw' = avg(power) 
			from customerNftAsset a
				inner join @ids as ids on a.nftID = ids.id
			where a.deleteDate is null group by ids.id,name
		) as aa on aa.id = d.id
	group by d.createDate, aa.name
	order by d.createDate

	select d.avgHashrate, d.avgPresentation, s.avgHashrate 'currentHashrate', s.avgPresentation 'currentPresentation'
	from 
	(
		select 'avgHashrate' = case 
								when avg(hashrate) > 1000000 then avg(hashrate) / 1000000
								when avg(hashrate) > 1000 then avg(hashrate) / 1000
								else avg(hashrate)
								end,
				'avgPresentation' = case 
								when avg(hashrate) > 1000000 then 'P'
								when avg(hashrate) > 1000 then 'T'
								else 'G'
								end
			from nftMining.dbo.nftMiningStats s with (NOLOCK)  
				inner join @ids as ids on s.nftID = ids.id
		where (@fromDt is null or s.createDate > @fromDt)
					and (@toDt is null or s.createDate < dateadd(day,1,@toDt))
					and hashrate is not null
		
	) as d
	, 
	(
		select 'avgHashrate' = case 
								when sum(w.minHashrateDec) > 1000000 then sum(w.minHashrateDec) / 1000000
								when sum(w.minHashrateDec) > 1000 then sum(w.minHashrateDec) / 1000
								else sum(w.minHashrateDec)
								end ,
				'avgPresentation' = case 
								when sum(w.hourHashrateDec) > 1000000 then 'P'
								when sum(w.hourHashrateDec) > 1000 then 'T'
								else 'G'
								end
		from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK)  
			inner join (select max(w.id) 'id'
				from nftMining.dbo.nftMininStatsWorkers w with (NOLOCK)  
				inner join @ids as ids on w.nftID = ids.id
				where w.createDate > dateadd(hour,-6,getdate())
				group by assetID ) as x on x.id = w.id

	) as s
end
GO

create or ALTER proc [dbo].[spGetblockchainStats]
@coinCode nvarchar(20) = null,
@fromDt datetime = null,
@toDt datetime = null
as

declare @data table (code nvarchar(20), dt datetime, diff decimal(38,8), profit decimal(38,8),
	ratioD numeric, measureD varchar(1), ratioP numeric, measureP varchar(1))

insert @data 
select code, cast(createdate as date), avg(difficulty) 'diff', avg(dailyProfit) 'profit' 
	,ratioD = case 
				when code in ('BTC') then 1000000000000
				when code in ('LTC','DOGE') then 1000000
				when code in ('ETC') then 1000000000000000
				when code in ('KDA', 'KAS') then 1000000000000000
			end
	,measureD = case 
				when code in ('BTC') then 'T'
				when code in ('LTC','DOGE') then 'M'
				when code in ('ETC') then 'P'
				when code in ('KDA', 'KAS') then 'P'
			end
	,ratioP = case 
				when code in ('BTC') then 1000000000000
				when code in ('LTC','DOGE') then 1000000000
				when code in ('ETC') then 1000000
				when code in ('KDA', 'KAS') then 1000000000000
			end
	,measureD = case 
				when code in ('BTC') then 'T'
				when code in ('LTC','DOGE') then 'G'
				when code in ('ETC') then 'M'
				when code in ('KDA', 'KAS') then 'T'
			end
from globalStaffingLookup.dbo.blockchainStats 
where (@coincode is null or code = @coinCode)
and (@fromDt is null or createDate > @fromDt)
and (@toDt is null or createDate < dateadd(day,1,@toDt))
group by code, cast(createdate as date)
order by 1,2 desc


select code, d.dt,
		'label' = FORMAT(d.dt, 'ddd MMM dd'),
		'diff' = diff / ratioD,
		'diffMeasure' = measureD,
		'profit' = profit / ratioP, 
		'profitMeasure' = measureP,
		rates.rate
from @data d
	left join 
	(select top 2000 cast(dt as datetime) 'dt', baseAsset, avg(rate) 'rate' 
	from globalStaffingLookup..coinRateHistoryHourly  
	where quoteAsset = 'usdc' 
		and (@coinCode is null or baseAsset = @coinCode)
		and (@fromDt is null or dt > @fromDt)
		and (@toDt is null or dt < dateadd(day,1,@toDt))
	group by cast(dt as datetime), baseAsset
	order by cast(dt as datetime) desc) as rates on d.code = rates.baseAsset and d.dt = rates.dt
order by d.dt
go

CREATE OR ALTER PROC [dbo].[spSavePoolEarnings]
    @nftID int,
    @coinCode nvarchar(10),
    @earningsJson nvarchar(MAX)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @createDate datetime = GETDATE();

    INSERT INTO [nftMining].[dbo].[poolEarnings] 
        (nftID, poolTypeID, coinCode, coinAmount, blockTxId, createDate)
    SELECT 
        @nftID,
        PoolTypeID,
        @coinCode,
        Amount,
        BlockTxId,
        ISNULL(CreatedAt, @createDate)
    FROM OPENJSON(@earningsJson)
    WITH (
        PoolTypeID int,
        Amount decimal(18,8),
        BlockTxId nvarchar(120),
        CreatedAt datetime
    ) AS earnings
    WHERE NOT EXISTS (
        SELECT 1 
        FROM [nftMining].[dbo].[poolEarnings] pe 
        WHERE pe.nftID = @nftID 
          AND pe.coinCode = @coinCode 
          AND pe.blockTxId = earnings.BlockTxId
          AND pe.poolTypeID = earnings.poolTypeID
    )
END
GO

create or ALTER proc [dbo].[spGetPoolEarnings]
@nftID int,
@fromDt datetime = null,
@toDt datetime = null
as
select top 200 e.* 
,'coinRate' = isnull((select top 1 rate from globalStaffingLookup.dbo.coinRateHistoryHourly with(nolock) where quoteAsset in ('USDC','USDT') and baseAsset = e.coinCode and dt < e.createDate order by dt desc),0)
,'fiatAmount' = isnull((select top 1 e.coinAmount * rate from globalStaffingLookup.dbo.coinRateHistoryHourly with(nolock) where quoteAsset in ('USDC','USDT') and baseAsset = e.coinCode and dt < e.createDate order by dt desc),0)

from nftMining.dbo.poolEarnings e
where nftid = @nftID 
and (@fromDt is null or e.createDate > @fromDt)
and (@toDt is null or e.createDate < dateadd(day,1,@toDt))
order by createDate desc
GO

create or ALTER proc [dbo].[spSaveCustomerNftInvoice]
	@id int,
	@clientID int = null,
	@managerID int = NULL,
	@locationID int = NULL,
	@nftID int = NULL,
	@typeID int = NULL,
	@memo nvarchar(MAX) = NULL,
	@approveDate datetime = NULL,
	@approveBy int = NULL,
	@payoutInvoiceID int = NULL,
	@startDate datetime = NULL,
	@endDate datetime = NULL,
	@distributionIDs varchar(max) = null
as

if @nftID <= 0
	update customerNftInvoice set deleteDate = getdate() where id = @id 
else if @id <= 0
begin
	insert into customerNftInvoice 
		(clientID,
		managerID,
		locationID,
		nftID,
		typeID,
		memo,
		startDate,
		endDate,
		createDate,
		distributionIDs)
	select @clientID,
		@managerID,
		@locationID,
		@nftID,
		@typeID,
		@memo,
		@startDate,
		@endDate,
		GETDATE(),
		@distributionIDs

	select @id = SCOPE_IDENTITY()
end
else
	update customerNftInvoice  set
		approveBy = isnull(@approveBy,approveBy),
		approveDate = isnull(@approveDate,approveDate),
		payoutInvoiceID = isnull(@payoutInvoiceID,payoutInvoiceID)
	where id = @id 

select 'id' = @id
GO

create or ALTER proc [dbo].[spSaveCustomerNftInvoiceItem]
	@id int,
	@nftInvoiceID int = NULL,
	@description nvarchar(500) = NULL,
	@qty int = NULL,
	@note nvarchar(500) = NULL,
	@amountFiat money = NULL,
	@groupName nvarchar(100) =NULL,
	@startDate datetime = NULL,
	@endDate datetime = NULL,
	@indexValue decimal(12, 2) =NULL,
	@indexValue2 decimal(20, 4) =NULL,
	@indexValue3 decimal(20, 4) =NULL,
	@indexValue4 decimal(20, 4) =NULL
as

if @nftInvoiceID <= 0
	delete from customerNftInvoiceItem where id = @id 
else if @id <= 0
begin
	insert into customerNftInvoiceItem (
		nftInvoiceID,
		description,
		qty,
		note,
		amountFiat,
		groupName,
		startDate,
		endDate,
		indexValue,
		indexValue2,
		indexValue3,
		indexValue4)
	select @nftInvoiceID,
		@description,
		@qty,
		@note,
		@amountFiat,
		@groupName,
		@startDate,
		@endDate,
		@indexValue,
		@indexValue2,
		@indexValue3,
		@indexValue4

	select @id = SCOPE_IDENTITY()
end

select 'id' = @id 
GO

create or ALTER proc [dbo].[spGetCustomerNftInvoice]
@managerID int,
@typeID int = null,
@locationID int = null,
@clientID int = null,
@nftID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@approved bit = null,
@processed bit = null
as

declare @ids table (id int, invoiceID int, settleDate datetime, transactionID int, transactionDate datetime)

insert @ids
select i.id, inv.id, inv.settleDate, t.id, t.createDate 
from customernftinvoice i
	left join payoutInvoice inv on i.payoutInvoiceID = inv.id  and inv.deleteDate is null
	left join transactions t on t.externalPrivateInvoiceID = inv.id and t.type != 1 and t.confirmStatus !=3
where managerID = @managerID 
and i.deleteDate is null
--and payoutInvoiceID is null
and (@typeID is null or typeID = @typeID or (@typeID = 5 and typeID !=0))
and (@locationID is null or locationID = @locationID)
and (@clientID is null or clientID = @clientID)
and (@nftID is null or nftID = @nftID)
and (@fromDt is null or startDate >= @fromDt)
and (@toDt is null or startDate < @toDt)
and (@approved is null or (@approved = 0 and i.approveDate is null) or (@approved = 1 and i.approveDate is not null))
and (@processed is null or (@processed = 0 and i.typeID = 0 and inv.settleDate is null) or (@processed = 0 and i.typeID > 0 and t.id is null) or (@processed = 1 and (inv.settleDate is not null or t.id is not null)))

select i.id,i.clientID,i.managerID,i.locationID,i.nftID,i.typeID,i.memo,i.createDate
	,approveDate, 'approveBy' = u.fname + ' ' + u.lname 
	,startDate,endDate
	, 'ruleID' = r.id 
	, invoiceID, settleDate, transactionID,transactionDate
from customernftinvoice i
	inner join @ids ids on i.id = ids.id 
	left join customerNftInvoiceRule r on i.managerID = r.customerID and i.typeID = r.typeID and i.locationID = r.locationID 
	left join users u on u.id = i.approveBy

select i.* 
from customernftinvoiceitem i
	inner join @ids ids on i.nftInvoiceID = ids.id 
GO

create or alter proc spGetCustomerNftInvoiceRule
@customerID int
as

select * from customerNftInvoiceRule
where customerID = @customerID 
GO

create or alter proc spSaveCustomerNftInvoiceRule
@id int,
@customerID int,
@typeID int,
@locationID int,
@sourceAccountID int,
@destinationAccountID int
as

if @customerID = 0
	delete from customerNftInvoiceRule where id = @id 
else if @id <=0 
begin
	insert into customerNftInvoiceRule (customerID,typeID,locationID,sourceAccountID,destinationAccountID)
	select @customerID,
		@typeID,
		@locationID,
		@sourceAccountID,
		@destinationAccountID 
	
	select @id = SCOPE_IDENTITY()
end
else
	update customerNftInvoiceRule set
		sourceAccountID = @sourceAccountID,
		destinationAccountID = @destinationAccountID 
	where id = @id

select 'id' = @id
GO

create or ALTER proc [dbo].[spGetCustomerForCompliance] 
@userID int,
@name nvarchar(50) = null,
@tag nvarchar(50) = null
as

select c.id
	,c.name
	,c.startdate
	,c.feeReplenishMin
	,c.feeExchangeSpread
	,c.activeStatus
	,c.tag
	,c.tierID
	,c.allowSystemExchange 
	,c.allowGasReplenish
	,c.allowHotWallet 
	,c.allowReserve 
	,c.themeID
	,'versionStamp' = isnull(convert(bigInt,c.versionStamp),-1)
	,'themeName' = th.name 
	,'reserveName' = r.name 
	,'masterUsername' = uc.fname + ' ' + uc.lname 
from customer c
	inner join theme th on th.id = c.themeID 
	left join customerReserve r on r.id = c.reserveID 
	left join users uC on uC.id = c.masterUserID 
where c.deleteDate is null
and (
	exists(select 1 from users where id = @userID and superUser = 1)
	or 
	th.masterCustomerID in (select customerID from userCustomer where userid = @userID)
	)
and (@name is null or c.name like @name +'%')
and (@tag is null or c.tag like @tag +'%')
go

create or ALTER proc [dbo].[spSaveCustomerForCompliance] 
@id int,
@name nvarchar(50),
@feeReplenishMin decimal(38,8),
@feeExchangeSpread decimal(38,8),
@activeStatus int,
@tag nvarchar(50)=null,
@tierID int,
@allowSystemExchange bit,
@allowGasReplenish bit,
@allowHotWallet bit,
@allowReserve bit,
@versionStamp bigint
as

	declare @errMes varchar(200)

	update customer set
		name = @name,
		feeReplenishMin = @feeReplenishMin,
		feeExchangeSpread = @feeExchangeSpread,
		activeStatus = @activeStatus,
		tag = @tag,
		tierID = @tierID,
		allowSystemExchange = @allowSystemExchange,
		allowGasReplenish = @allowGasReplenish,
		allowHotWallet = @allowHotWallet,
		allowReserve = @allowReserve
	WHERE id = @id
	 and (@versionStamp is null or versionStamp = @versionStamp)

	if @@ROWCOUNT = 0
	begin
		set @errMes = N'Customer information is outdated. ID:' + convert(varchar(20),@id)
		RAISERROR (@errMes, 16, 1)
		return -1
	end

	select 'id' = id, convert(bigint,versionStamp) 'timeStamp'
	from [customer] where id = @id 
GO

create or alter proc spSaveCustomerAppNftDeposit
@nftID int,
@appID int
as
insert into customerNftDepositApps (nftID,depositAppID)
select @nftID,@appID 
GO

create or alter proc spGetCoinRateHistory
@coinCode varchar(20),
@dt datetime
as
select top 1 rate 
from globalStaffingLookup.dbo.coinRateHistoryHourly with(nolock) 
where quoteAsset in ('USDC','USDT') 
and baseAsset = @coinCode 
and dt <= @dt 
order by dt desc
GO

ALTER proc [spCleanExpiredTransactions]
as
	update transactions set
		confirmStatus = 1,
		cancelBy = 1,
		lastError = 'Expired Transaction',
		exchangeState = 202
	where confirmStatus = -1 and dateadd(day,7,createDate) < getdate() 
GO

create or ALTER proc [dbo].[spGetAllUserWallets]
@nonZeroBalance bit = 1,
@onlyBB bit = 0,
@onlyMpc bit = 0,
@onlyReadOnly bit = 0
as
select 'account' = c.name, app.bankName, app.bankID 
	,'name' = a.name 
	,'coinBalance' = case when secretKeyID is null then ab.amountCoin else b.balance end
	,'fiatBalance' = case when secretKeyID is null then ab.amountCoin else b.balance end * isnull(r.rate,1)
	,c.tag
	, 'isBB' = case when app.bbWallet is not null then 1 else 0 end, isMPC
	, 'readonly' = case when secretKeyID is null then 1 else 0 end
	, 'balanceChanged' = case when secretKeyID is null then ab.createDate else b.updateDate end
	, 'last login' = v.max 
	, 'cid' = c.id
	, 'appID' = app.id 
	, reserveID 
from (select * ,'isMPC' = case when coldStorageID is not null then 1 else 0 end from customerapp) app 
	inner join customer c on c.id = app.customerID 
	left join customerAppBalance b on b.appId = app.id
	left join customerAccount a on app.groupID = a.appGroupID and a.deleteDate is null
	left join customerAccountBankBalance ab on a.id = ab.accountID  
	left join (select customerid, max(dt) 'max' from userCustomerVisit group by customerid) as v on c.id = v.customerID 
	left join coinRate r on  r.baseAsset = app.bankName and r.quoteAsset = 'USDC'
where c.name not in ('bcdpay','bcdpay-2')
	and app.exchangeID is null and app.plaidID is null and app.cardExternalID is null
	and app.deleteDate is null
	and isnull(app.investTypeID,0) != 2 --wyre reward
	and c.deleteDate is null
	and (@nonZeroBalance = 0 or isnull(b.balance,0) != 0 or isnull(ab.amountCoin,0) !=0 )
	and (@onlyBB = 0 or app.bbWallet is not null)
	and (@onlyMpc = 0 or isMPC = 1)
	and (@onlyReadOnly = 0 or secretKeyID is null)
order by 5 desc
GO