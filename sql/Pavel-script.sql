declare @investments as bit
select @investments=0
if @investments=1
begin
	if not exists (select * from sys.tables where name='investments')
		CREATE TABLE investments(
			[id] [int] IDENTITY(1,1) NOT NULL,
			[customerID] [int] NOT NULL,
			[appGroupID] [int] NOT NULL,
			[providerID] [int] NOT NULL,
			[poolID] int NULL,
			[providerAccountID] nvarchar(100) null,
			[createDate] [datetime] NULL,
			[createBy] [int] NULL,
			[status] [int] NOT NULL
		) ON [PRIMARY];

	if not exists (select * from sys.tables where name='investProviders')
		CREATE TABLE investProviders(
			[id] [int] IDENTITY(1,1) NOT NULL,
			[name] [nvarchar](50) NULL
		) ON [PRIMARY];

	if not exists (select * from sys.tables where name='investBalances')
		CREATE TABLE investBalances(
			[id] [int] IDENTITY(1,1) NOT NULL,
			[investID] [int] NOT NULL,
			[principalBalance] [decimal](38, 18) NULL,
			[principalRunningBalance] [decimal](38, 18) NULL,
			[earnBalance] [decimal](38, 18) NULL,
			[updateDate] [datetime] NULL
		) ON [PRIMARY];

	if not exists (select * from sys.tables where name='investBalances')
		CREATE TABLE investBalances(
			[id] [int] IDENTITY(1,1) NOT NULL,
			[investID] [int] NOT NULL,
			[coinCode] [nvarchar](20) NOT NULL,
			[network] [nvarchar](10) NOT NULL,
			[balance] [decimal](38, 18) NULL,
			[earned] [decimal](38, 18) NULL,
			[updateDate] [datetime] NULL
		) ON [PRIMARY];

	if not exists (select * from sys.tables where name='investPools')
		CREATE TABLE investPools(
			[id] [int] IDENTITY(1,1) NOT NULL,
			[providerID] [int] NOT NULL,
			[poolKey] [nvarchar](100) NOT NULL,
			[name] [nvarchar](20) NULL,
			[protocol] [nvarchar](20) NULL,
			[feeLevel] [decimal](8, 3) NULL,
			[tvl] [decimal] NULL,
			[apy] [decimal](8, 3) NULL,
			[rewardAPY] [decimal](8, 3) NULL,
			[vol1] [decimal] NULL,
			[vol30] [decimal] NULL,
			[createDate] [datetime] NULL,
			[deleteDate] [datetime] NULL
		) ON [PRIMARY]
end