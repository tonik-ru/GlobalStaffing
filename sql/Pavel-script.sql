declare @investments as bit
select @investments=0
if @investments=1
begin
	if not exists (select * from sys.tables where name='investments')
		CREATE TABLE investments(
			[id] [int] IDENTITY(1,1) NOT NULL,
			[customerID] [int] NOT NULL,
			[accountID] [int] NOT NULL,
			[providerID] [int] NOT NULL,
			[poolID] [nvarchar](100) NULL,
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
			[coinCode] [nvarchar](20) NOT NULL,
			[network] [nvarchar](10) NOT NULL,
			[invested] [decimal](38, 18) NULL,
			[investedFiat] [money] NULL,
			[balance] [decimal](38, 18) NULL,
			[balanceFiat] [money] NULL,
			[earned] [decimal](38, 18) NULL,
			[earnedFiat] [money] NULL,
			[updated] [datetime] NULL
		) ON [PRIMARY];

	if not exists (select * from sys.tables where name='investPools')
		CREATE TABLE investPools(
			[id] [int] IDENTITY(1,1) NOT NULL,
			[providerID] [int] NOT NULL,
			[poolID] [nvarchar](100) NOT NULL,
			[name] [nvarchar](20) NULL,
			[protocol] [nvarchar](20) NULL,
			[feeLevel] [decimal](8, 3) NULL,
			[tvl] [decimal] NULL,
			[apr] [decimal](8, 3) NULL,
			[extraAPR] [decimal](8, 3) NULL,
			[vol1] [decimal] NULL,
			[vol30] [decimal] NULL
		) ON [PRIMARY]
end