ALTER proc [dbo].[spInsertIncomingTransaction]
	@id int,
	@customerID int,
	@fromWallet nvarchar(50),
	@toWallet nvarchar(50),
	@coinCode nvarchar(20),
	@amount decimal(38,18),
	@amountFiat money,
	@txID nvarchar(128),
	@confirmStatus tinyint=null,
	@confirmDate datetime=null,
	@createBy int=null,
	@notes nvarchar(max)=null,
	@agreementID int=null
AS
	if @id<=0 and not exists(select top 1 1 from transactions where customerID = @customerID and txID =@txid)
	begin
		declare @profileID int
		select @profileID=id from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1

		if @agreementID is null 
			select @agreementID = id from agreement where entryWalletTxID = @txID 

		insert transactions (
			customerID,
			destinationProfileID,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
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
			notes.
			agreementID)
		select @customerID,
			@profileID,
			@fromWallet,
			@toWallet,
			@coinCode,
			@coinCode,
			@amount,
			@amountFiat,
			@amount,
			@amountFiat,
			@txID,
			@confirmStatus,
			@confirmDate,
			1,
			getdate(),
			@createBy,
			@notes,
			@agreementID 

		select SCOPE_IDENTITY() id, @id oldID
	end
	else
	begin
		select id, id oldID from transactions where customerID = @customerID and txID =@txid
		update transactions
		set confirmStatus =@confirmStatus, 
			confirmDate = @confirmDate,
			createBy = @createBy,
			notes = @notes,
			agreementID = isnull(@agreementID,agreementID)
		where customerID = @customerID and txID =@txid
	end
