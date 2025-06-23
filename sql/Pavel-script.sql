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
		[network] [nvarchar](20) NULL,
		[protocol] [nvarchar](20) NULL,
		[feeTier] [decimal](8, 3) NULL,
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
	ALTER TABLE [dbo].[investTransferLog]  WITH CHECK ADD  CONSTRAINT [FK_investTransferLog_transactions] FOREIGN KEY([transactionID]) REFERENCES [dbo].[transactions] ([id])
	ALTER TABLE dbo.transactions ADD CONSTRAINT FK_transactions_invest FOREIGN KEY (investID) REFERENCES dbo.invest (id)
	
end
go

create or alter proc spSaveInvestTransferLog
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
	if @id<=0
	begin
		if @dt is null or @investID is null or @transactionID is null or @direction is null or @coinCode is null or @network is null
			RAISERROR ('All parameters must be filled in', 16, 1)
		insert investTransferLog(dt,investID,transactionID,direction,coinCode,network,amount,amountFiat)
		select @dt,@investID,@transactionID,@direction,@coinCode,@network,@amount,@amountFiat
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investTransferLog
		set amount=@amount, amountFiat=@amountFiat
		where id=@id
		select id from investTransferLog where id=@id
	end
end
go
create or alter proc spGetInvestTransferLog
	@customerID int,
	@investID int = null,
	@transactionID int = null,
	@fromDt datetime = null,
	@toDt datetime = null
as
	select *
	from investTransferLog l
	inner join invest i on l.investID=i.id
	where i.customerID = @customerID and
		(@investID is null or investID=@investID) and
		(@fromDt is null or dt>=@fromDt) and
		(@toDt is null or dt<=@toDt) and
		(@transactionID is null or transactionID=@transactionID)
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
		(@investID is null or l.investID=@investID)
go
create or alter proc spSaveInvestOffer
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
	@vol30 decimal(18, 0) = NULL
as
begin
	if @id<=0 and exists(select * from investOffer where poolKey=@poolKey)
		select @id = id from investOffer where poolKey=@poolKey
	if @id<=0
	begin
		insert investOffer(providerID,poolKey,name,network,protocol,feeTier,tvl,apy,rewardAPY,vol1,vol30,createDate)
		select @providerID,@poolKey,@name,@network,@protocol,@feeTier,@tvl,@apy,@rewardAPY,@vol1,@vol30,getdate()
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
				deleteDate = null
			where id=@id
			select * from investOffer where id=@id
		end
	end
end
go
create or alter proc spGetInvestOffer
	@providerID int=null,
	@poolKey nvarchar(100)=null,
	@includeDeleted bit=0
as
	select * from investOffer
	where (includeDeleted>0 or deleteDate is null) and (
		(@providerID is null or providerID=@providerID) or
		(@poolKey is null or poolKey=@poolKey)
		)
go
create or alter proc spSaveInvestBalance
	@id int,
	@investID int,
	@principalBalanceCoin decimal(38, 18) = NULL,
	@principalBalanceFiat money = NULL,
	@principalRunningBalanceCoin decimal(38, 18) = NULL,
	@principalRunningBalanceFiat money = NULL,
	@earnBalanceCoin decimal(38, 18) = NULL,
	@earnBalanceFiat money = NULL
AS
begin
	if @id<0
	begin
		insert investBalance(investID,principalBalanceCoin,principalBalanceFiat,principalRunningBalanceCoin,
			principalRunningBalanceFiat,earnBalanceCoin,earnBalanceFiat,createDate)
		select @investID,@principalBalanceCoin,@principalBalanceFiat,@principalRunningBalanceCoin,
			@principalRunningBalanceFiat,@earnBalanceCoin,@earnBalanceFiat,getdate()
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investBalance
		set principalBalanceCoin=isnull(@principalBalanceCoin,principalBalanceCoin),
			principalBalanceFiat=isnull(@principalBalanceFiat,principalBalanceFiat),
			principalRunningBalanceCoin=isnull(@principalRunningBalanceCoin,principalRunningBalanceCoin),
			principalRunningBalanceFiat=isnull(@principalRunningBalanceFiat,principalRunningBalanceFiat),
			earnBalanceCoin=isnull(@earnBalanceCoin,earnBalanceCoin),
			earnBalanceFiat=isnull(@earnBalanceFiat,earnBalanceFiat),
			createDate = getdate()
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
		(@fromDt is null or dt>=@fromDt) and
		(@toDt is null or dt<=@toDt)
end
go
create or alter proc spSaveInvestment
	@id int,
	@status int,
	@customerID int = NULL,
	@appGroupID int = NULL,
	@providerID int = NULL,
	@offerID int = NULL,
	@providerAccountID nvarchar(100) = NULL,
	@createBy int = NULL
as
begin
	if @id<=0
	begin
		insert invest(customerID,appGroupID,providerID,offerID,providerAccountID,createBy,createDate,status)
		select @customerID,@appGroupID,@providerID,@offerID,@providerAccountID,@createBy,getdate(),@status
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update invest
		set status = @status
		where id=@id
	end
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
		(@investID = 0 or investID=@investID) and
		(@includeCompleted = 1 or status not in(2,3));

	select i.*
	from invest i
	inner join @ids on i.id = @ids.id;

	if @customerID is null and @investID is null and @includeCompleted=0
	begin
		select p.*
		from investPosition p
		inner join @ids on p.investID = @ids.id;

		select b.*
		from investBalance b
		inner join (
			select investID, max(createDate) dt
			from investBalance b1
			inner join @ids on b1.investID = @ids.id
			group by investID) a on b.investID = a.investID and b.createDate=a.dt;
	end
end
go
create or ALTER proc [dbo].[spSaveMpcSignTransactionStatus]
@transationID int,
@status int  -- 0:cancel /  1:approve
as
if exists(select 1 from transactions where id=@transactionID and confirmStatus in(2,3))
	THROW 50000,'UVE:Cannot change the status. Transaction already finished',1
if @status = 0 or exists(select 1 from transactionDetails where transactionID = @transationID and status != 1 and signStatus = 1 and dt < dateadd(minute,-10,getdate()))
begin
	if exists(select 1 from transactionDetails where transactionID = @transationID and signStatus >= 10 and isGas=0 and status<>1)
		THROW 50000,'UVE:Signature process already started. Reset not allowed',1

	update transactionDetails set status=1 where transactionID = @transationID and status != 1 and signStatus = 1
	update transactions set confirmStatus = -2, exchangeState = 201, lastError = null, lastErrorDate = null where id = @transationID 

	if @status = 1
		THROW 50000,'UVE:Signature process expired.  Need to restart',1
end
else
begin
	if exists(select 1 from transactions where id = @transationID and confirmStatus > 1)
		THROW 50000,'UVE:Cannot change the status. Transaction in progress',1

	update transactions set confirmStatus = 1, exchangeState = 202 where id = @transationID 
end
go

