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
	else if @id<=0 and not exists(select top 1 1 from transactions where customerID = @customerID and (txID =@txid or txIDBB = @txIDBB) )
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
		select @newid = id  from transactions where customerID = @customerID and txID =@txid
		select @newid 'id', @newid 'oldID' from transactions where customerID = @customerID and txID =@txid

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
	end
GO
ALTER proc [dbo].[spSaveFakeRefund]
	@parentTransactionID int
AS
	if not exists(select * from transactions where parentTransactionID =@parentTransactionID and type=8 and txID ='N/A' and confirmStatus =2)
	begin
		insert transactions(
			customerID,
			createBy,
			confirmStatus,
			confirmDate,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			fromAmount,
			toAmount,
			txID,
			type,
			parentTransactionID, 
			fromAmountFiat,
			toAmountFiat,
			fromGroupID,
			toGroupID)
		select customerID,
			null,
			2,
			getdate(),
			left(toWallet,50),
			fromWallet,
			toCoinCode,
			fromCoinCode,
			toAmount,
			fromAmount,
			'N/A',
			8,
			@parentTransactionID, 
			case when s.profileType=5 then convert(money,toAmount) else toAmountFiat end,
			case when s.profileType=5 then convert(money,fromAmount) else fromAmountFiat end,
			toGroupID,
			fromGroupID   
		from ( select t.*, p.profileType
				from transactions t 
				inner join destinationProfile p on p.id = t.destinationProfileID
				where t.id = @parentTransactionID) s

		declare @customerID int, @type int, @fromGroupID int, @accountID int
		select @customerID = customerID, @type=type, @fromGroupID =fromGroupID 
		from transactions 
		where id = @parentTransactionID 
		
		if @type = 9 and @fromGroupID <> (select appgroupId from customerAccount where customerid = @customerID and typeID = 1)
		begin
			select @accountID=id 
			from customerAccount 
			where customerid = @customerID and appGroupID = @fromGroupID

			delete from customerAccountBankBalance
			where id = (select max(id) from customerAccountBankBalance where accountID = @accountID)
		end
	end
GO
if not exists(select top 1 1 from sys.tables where name='bbCoinBook')
	create table bbCoinBook
	(
		id bigint not null IDENTITY(1,1) PRIMARY KEY,
		customerID int not null,
		createDate datetime not null,
		opCode tinyint not null,
		coinCode nvarchar(20) not null,
		[address] nvarchar(50) null,
		amount decimal(38,18) null,
		taskID int null,
		txID nvarchar(300) null,
		updateDate datetime null,
		confirmStatus tinyint null,
		parentTransactionID int null
	)
GO
if exists(select top 1 1 from sys.procedures where name='spSaveBBCoinBook')
	drop proc spSaveBBCoinBook
GO
CREATE PROC spSaveBBCoinBook
	@id bigint,
	@customerID int=null,
	@createDate datetime=null,
	@opCode tinyint=null,
	@coinCode nvarchar(20) =null,
	@address nvarchar(50) =null,
	@amount decimal(38,18) =null,
	@taskID int =null,
	@txID nvarchar(300) =null,
	@confirmStatus tinyint =1,
	@parentTransactionID int =null
AS
	if @id<=0
	begin
		insert into dbo.bbCoinBook
		(
			customerID,
			createDate,
			opCode,
			coinCode,
			[address],
			amount,
			taskID,
			txID,
			updateDate,
			confirmStatus,
			parentTransactionID
		)
		select @customerID,
			ISNULL(@createDate,GETDATE()),
			@opCode,
			@coinCode,
			@address,
			@amount,
			@taskID,
			@txID,
			GETDATE(),
			@confirmStatus,
			@parentTransactionID
		select @id = SCOPE_IDENTITY()	
	end
	else
	begin
		update dbo.bbCoinBook set 
			confirmStatus = ISNULL (@confirmStatus,confirmStatus)
		where id =@id
	end

	select @id id
GO
if exists(select top 1 1 from sys.procedures where name='spGetBBCoinBook')
	drop proc spGetBBCoinBook
GO
CREATE PROC spGetBBCoinBook
	@id bigint=null,
	@parentTransactionID int=null,
	@txID nvarchar(300)=null,
	@opCode tinyint=null
AS
	select * from bbCoinBook 
	where (@id is not null and id=@id) or
		((@parentTransactionID is null or @parentTransactionID = parentTransactionID )
		and (@opCode is null or @opCode = opCode)
		and (@txID is null or @txID =txID))
GO
