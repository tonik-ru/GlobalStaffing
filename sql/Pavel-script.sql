ALTER proc [dbo].[spInsertIncomingTransaction]
	@id int,
	@customerID int,
	@fromWallet nvarchar(50)=null,
	@toWallet nvarchar(50)=null,
	@coinCode nvarchar(20),
	@amount decimal(38,18),
	@amountFiat money,
	@txID nvarchar(128)=null,
	@confirmStatus int=null,
	@confirmDate datetime=null,
	@createBy int=null,
	@notes nvarchar(max)=null,
	@agreementID int=null,
	@createDate datetime=null,
	@fromWalletBB nvarchar(50)=null,
	@toWalletBB nvarchar(50)=null,
	@txIDBB nvarchar(128)=null,
	@confirmStatusBB int=null
AS
	if @id<=0 and @fromWallet = @toWallet 
	begin
		--ignore transactions to itself
		select 0 id, @id oldID
	end
	else if @id<=0 
		and not exists(select top 1 1 from transactions where customerID = @customerID and ((txID =@txid and toWallet=@toWallet) or (txIDBB = @txIDBB and toWalletBB = @toWalletBB )))
		and not exists(select top 1 1 from reserveTransactions where customerID = @customerID and txID = @txID and toWallet = @toWallet)
	begin
		if @createDate is null
			set @createDate = getdate()

		declare @newid int
		declare @profileID int, @incomingName nvarchar(100)
		declare @type int, @toGroupID int

		select @profileID=id, @incomingName = name from destinationProfile where customerID= @customerID and profileType = 1 and deleteDate is null and incomingWallet = @fromWallet 
		if @profileID is null
			select @profileID=id, @incomingName = @fromWallet from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null

		if @agreementID is null 
			select @agreementID = id from agreement where entryWalletTxID = @txID 

		select @type = 1, @toGroupID = groupID
		from customerApp app 
		where app.customerID = @customerID 
			and exchangeID is null 
			and bankID = @toWallet
			and deleteDate is null

		declare @msg nvarchar(max) = 'Incoming Wallet cannot be resolved toWallet: ' + @toWallet + ' txID: ' + @txid
		if isnull(@type,0) != 1
			THROW 50000,@msg,1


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
			notes,
			agreementID,
			toGroupID,
			fromWalletBB,
			toWalletBB,
			txIDBB,
			confirmStatusBB
			)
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
			@type,
			@createDate,
			@createBy,
			@notes,
			@agreementID,
			@toGroupID,
			@fromWalletBB,
			@toWalletBB,
			@txIDBB,
			@confirmStatusBB
		   	

		select @newid = SCOPE_IDENTITY()

		declare @depositWalletID int = null
		--declare @withdrawWalletID int = null
		select @depositWalletID = (select top 1 id from customerAccount where appGroupID = (select top 1 groupID from vCustomerApp where customerID = @customerID and bankID = @toWallet) and deleteDate is null)
		--select @withdrawWalletID = (select id from customerAccount where appid = (select top 1 id from customerApp where customerID = @customerID and bankID = @fromWallet))
		if @depositWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @depositWalletID,@newid, dbo.fAvailableBalanace(@customerID,@toWallet, 0, '') --+ isnull(@amountFiat,0)   
		/*if @withdrawWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @withdrawWalletID,@newid, dbo.fAvailableBalanace(@customerID,@fromWallet, 0) - isnull(@amountFiat,0) 
		*/
		select @newid id, @id oldID


		select @incomingName 'incomename', t.url
		from  customer c inner join theme t on c.themeID = t.id 
		where c.id = @customerID 

	end
	else
	begin
		select @newid = id  from transactions where customerID = @customerID and (txID =@txid or txIDBB = @txIDBB)

		if @newid is not null
			update transactions
			set confirmStatus =@confirmStatus, 
				confirmDate = @confirmDate,
				createBy = isnull(createBy,@createBy),
				notes = isnull(@notes,notes),
				agreementID = isnull(@agreementID,agreementID),
				createDate = isnull(@createDate,createDate),
				fromWalletBB = isnull(@fromWalletBB,fromWalletBB),
				toWalletBB = isnull(@toWalletBB,toWalletBB),
				txIDBB = isnull(@txIDBB,txIDBB),
				confirmStatusBB = isnull(@confirmStatusBB,confirmStatusBB)
			where id = @newid
		else
			select @newid = parentTransactionID from reserveTransactions where customerid = @customerID and txID = @txID 

		select @newid 'id', @newid 'oldID'
	end
