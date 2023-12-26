
ALTER TABLE dbo.reserveTransactions ALTER COLUMN fromWallet NVARCHAR(100)
ALTER TABLE dbo.reserveTransactions ALTER COLUMN toWallet NVARCHAR(100)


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
