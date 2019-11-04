if exists(select top 1 1 from sys.procedures where name='spGetBalanceTrakers')
	drop proc spGetBalanceTrakers
GO
create proc spGetBalanceTrakers
	@customerID int
as
	select * from balanceTracker where customerID=@customerID
GO
if exists(select * from sys.procedures where name='spSaveBalanceTracker')
	drop proc spSaveBalanceTracker
GO
create proc spSaveBalanceTracker
	@id int,
	@customerID int=null,
	@lastCheckDt dateTime=null,
	@lastError nvarchar(max),
	@sendwyreID int=null,
	@plaidID int=null,
	@name nvarchar(50)=null,
	@wallet nvarchar(50)=null
as
	if @id<=0
	begin
		insert balanceTracker(customerID,lastCheckDt,lastError,sendWyreID,plaidID,name,wallet)
		select @customerID,@lastCheckDt,@lastError,@sendwyreID,@plaidID,@name,@wallet 
		select SCOPE_IDENTITY() id
	end
	else if @customerID =0
	begin
		delete from balanceTracker where id=@id
		select @id id
	end
	else
	begin
		update balanceTracker 
		set lastCheckDt = isNULL(@lastCheckDt,lastCheckDt),
			lastError = isnull(@lastError,lastError),
			sendWyreID = isnull(@sendWyreID,sendwyreID),
			plaidID = isnull(@plaidID,plaidID),
			name = isnull(@name,name),
			wallet = isnull(@wallet,wallet)
		where id=@id
		select id from balanceTracker where id=@id
	end
GO