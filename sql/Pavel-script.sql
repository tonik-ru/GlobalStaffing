ALTER proc [dbo].[spSaveBalanceTracking]
	@id int,
	@appID int,
	@accountID int = null,
	@blockchainBalance decimal(38,18) = null,
	@dbBalance decimal(38,18) = null,
	@dbPending decimal(38,18) = null,
	@lastTxID int = null,
	@lastBlockNumber bigint = null
as
	declare @isGood bit = 0
	if isnull(@blockchainBalance,0) = isnull(@dbBalance,0) or isnull(@blockchainBalance,0) = (isnull(@dbBalance,0)+isnull(@dbPending,0))
		select @isGood=1
	if @id<=0
	begin
		select @id=a.maxid from (select appID, max(id) maxid from customerWalletBalanceTracking where appID=@appID group by appID) a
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
		select id, @isGood isGood,0 changed from customerWalletBalanceTracking where id=@id
	end
	else
	begin
		insert customerWalletBalanceTracking(appID,accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,updatedate)
		select @appID,@accountID,@blockchainBalance,@dbBalance,@dbPending,@lastTxID,@lastBlockNumber,@isGood,getdate()
		select SCOPE_IDENTITY() id, @isGood isGood, 1 changed
	end