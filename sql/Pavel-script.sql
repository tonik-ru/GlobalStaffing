if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name = 'investID')
begin
	alter table transactions add investID int null

	CREATE TABLE [dbo].[invest](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[customerID] [int] NOT NULL,
		[appGroupID] [int] NOT NULL,
		[providerID] [int] NOT NULL,
		[offerID] [int] NULL,
		[providerAccountID] [nvarchar](100) NULL,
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
	 CONSTRAINT [PK_investBalanceLog] PRIMARY KEY CLUSTERED 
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

	CREATE TABLE [dbo].[investTransferLog](
		[id] [int] IDENTITY(1,1) NOT NULL,
		[dt] [datetime] NULL,
		[investID] [int] NOT NULL,
		[transactionID] [int] NOT NULL,
		[direction] [tinyint] NOT NULL,
		[coinCode] [nvarchar](20) NOT NULL,
		[network] [nvarchar](10) NOT NULL,
		[amount] [decimal](38, 18) NULL,
		[amountFiat] [money] NULL,
	 CONSTRAINT [PK_investTransferLog] PRIMARY KEY CLUSTERED 
	([id] ASC )WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]) ON [PRIMARY]

	ALTER TABLE [dbo].[invest]  WITH CHECK ADD  CONSTRAINT [FK_invest_customer] FOREIGN KEY([customerID]) REFERENCES [dbo].[customer] ([id])
	ALTER TABLE [dbo].[invest]  WITH CHECK ADD  CONSTRAINT [FK_invest_customerAppGroup] FOREIGN KEY([appGroupID]) REFERENCES [dbo].[customerAppGroup] ([id])
	ALTER TABLE [dbo].[invest]  WITH CHECK ADD  CONSTRAINT [FK_invest_investProvider] FOREIGN KEY([providerID]) REFERENCES [dbo].[investProvider] ([id])
	ALTER TABLE [dbo].[invest]  WITH CHECK ADD  CONSTRAINT [FK_invest_users] FOREIGN KEY([createBy]) REFERENCES [dbo].[users] ([id])
	ALTER TABLE [dbo].[investBalanceLog]  WITH CHECK ADD  CONSTRAINT [FK_investBalanceLog_invest] FOREIGN KEY([investID]) REFERENCES [dbo].[invest] ([id])
	ALTER TABLE [dbo].[investOffer]  WITH CHECK ADD  CONSTRAINT [FK_investOffer_investProvider] FOREIGN KEY([providerID]) REFERENCES [dbo].[investProvider] ([id])
	ALTER TABLE [dbo].[investPosition]  WITH CHECK ADD  CONSTRAINT [FK_investPosition_invest] FOREIGN KEY([investID]) REFERENCES [dbo].[invest] ([id])
	ALTER TABLE [dbo].[investTransferLog]  WITH CHECK ADD  CONSTRAINT [FK_investTransferLog_invest] FOREIGN KEY([investID]) REFERENCES [dbo].[invest] ([id])
	ALTER TABLE dbo.transactions ADD CONSTRAINT FK_transactions_invest FOREIGN KEY (investID) REFERENCES dbo.invest (id)
	
end