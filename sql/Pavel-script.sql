if not exists(select top 1 1 from sys.tables where name='customerWalletBalanceTracking')
	create table customerWalletBalanceTracking(
		id int IDENTITY(1,1) PRIMARY KEY,
		accountID int NOT NULL,
		updateDate datetime NOT NULL,
		blockchainBalance decimal(38,18) NULL,
		dbBalance decimal(38,18) NULL,
		dbPending decimal(38,18) NULL,
		lastTxID int NULL,
		lastBlockNumber bigint NULL,
		isGood bit NULL)
go
if exists(select top 1 1 from sys.procedures where name='spSaveBalanceTracking')
	drop proc spSaveBalanceTracking
go
create proc spSaveBalanceTracking
	@id int,
	@accountID int,
	@blockchainBalance decimal(38,18) = null,
	@dbBalance decimal(38,18) = null,
	@dbPending decimal(38,18) = null,
	@lastTxID int = null,
	@lastBlockNumber bigint = null
as
	declare @isGood bit = 0
	if isnull(@blockchainBalance,0) = (isnull(@dbBalance,0)+isnull(@dbPending,0))
		select @isGood=1
	if @id<=0
	begin
		select @id=a.maxid from (select accountiD, max(id) maxid from customerWalletBalanceTracking where accountID=@accountID group by accountID) a
		if @id>0 and not exists(select * from customerWalletBalanceTracking where @id=id and isGood=@isGood)
			select @id=0 -- insert new record if goodness has changed
	end

	if @id>0
	begin
		update customerWalletBalanceTracking
		set blockchainBalance = isnull(@blockchainBalance,blockchainBalance),
			dbBalance = @dbBalance,
			dbPending = @dbPending,
			lastTxID = case when @isGood=1 then isnull(@lastTxID,lastTxID) else lastTxID end, -- don't change in update if bad to see very first fail
			lastBlockNumber = case when @isGood=1 then isnull(@lastBlockNumber,lastBlockNumber) else lastBlockNumber end, -- don't change in update if bad to see very first fail
			updateDate =  case when @isGood=1 then getdate() else updateDate end
		where id=@id
		select id from customerWalletBalanceTracking where id=@id
	end
	else
	begin
		insert customerWalletBalanceTracking(accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,updatedate)
		select @accountID,@blockchainBalance,@dbBalance,@dbPending,@lastTxID,@lastBlockNumber,@isGood,getdate()
		select SCOPE_IDENTITY() id
	end
go
if exists(select top 1 1 from sys.procedures where name='spGetLastBalanceTracking')
	drop proc spGetLastBalanceTracking
go
create proc spGetLastBalanceTracking
as
	select * from customerWalletBalanceTracking b
	inner join (select accountID, max(updateDate) lastUpdate from customerWalletBalanceTracking group by accountID) d on b.accountID=d.accountID and b.updateDate=d.lastUpdate
go
