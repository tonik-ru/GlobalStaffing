if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name='transactionID')
	ALTER TABLE invest ADD transactionID int null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('invest') and name='expectedTx')
	ALTER TABLE invest ADD expectedTx int null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('investBalance') and name='deposits')
	ALTER TABLE investBalance ADD deposits decimal null, withdrawals decimal null
go
create or alter proc spSaveInvestment
	@id int,
	@status int,
	@customerID int = NULL,
	@transactionID int = NULL,
	@appGroupID int = NULL,
	@providerID int = NULL,
	@offerID int = NULL,
	@providerAccountID nvarchar(100) = NULL,
	@createBy int = NULL,
	@expectedTx int = NULL
as
begin
	if @id<=0 and exists(select top 1 1 from invest where transactionID=@transactionID)
		select @id= id from invest where transactionID=@transactionID
	if @id<=0
	begin
		insert invest(customerID,transactionID,appGroupID,providerID,offerID,providerAccountID,createBy,createDate,status,expectedTx)
		select @customerID,@transactionID,@appGroupID,@providerID,@offerID,@providerAccountID,@createBy,getdate(),@status,@expectedTx
		select @id = SCOPE_IDENTITY()
	end
	else
	begin
		update invest
		set status = @status,
			expectedTx = isnull(@expectedTx,expectedTx)
		where id=@id	
	end
	select * from invest where id=@id
end
go
create or alter proc spSaveInvestBalance
	@id int,
	@investID int,
	@principalBalanceCoin decimal(38, 18) = NULL,
	@principalBalanceFiat money = NULL,
	@deposits decimal(38, 18) = NULL,
	@withdrawals decimal(38, 18) = NULL,
	@principalRunningBalanceCoin decimal(38, 18) = NULL,
	@principalRunningBalanceFiat money = NULL,
	@earnBalanceCoin decimal(38, 18) = NULL,
	@earnBalanceFiat money = NULL
AS
begin
	if @id<0
	begin
		insert investBalance(investID,principalBalanceCoin,principalBalanceFiat,deposits,withdrawals,
			principalRunningBalanceCoin,principalRunningBalanceFiat,earnBalanceCoin,earnBalanceFiat,createDate)
		select @investID,@principalBalanceCoin,@principalBalanceFiat,@deposits,@withdrawals,
			@principalRunningBalanceCoin,@principalRunningBalanceFiat,@earnBalanceCoin,@earnBalanceFiat,getdate()
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investBalance
		set principalBalanceCoin=isnull(@principalBalanceCoin,principalBalanceCoin),
			principalBalanceFiat=isnull(@principalBalanceFiat,principalBalanceFiat),
			deposits=isnull(@deposits,deposits),
			withdrawals=isnull(@withdrawals,withdrawals),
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