if not exists(select top 1 1 from sys.columns where object_id=object_id('customerReserveWallet') and name='defi')
	ALTER TABLE customerReserveWallet ADD defi tinyint null
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('intermediateTransaction') and name='intermediateWallet')
	ALTER TABLE intermediateTransaction ADD intermediateWallet nvarchar(50) null
go
ALTER proc [dbo].[spSaveCustomerReserveWallet]
	@id int,
	@reserveID int = null,
	@address nvarchar(50) = null,
	@privateKeyID nvarchar(500) = null,
	@signerKeyID nvarchar(500) = null,
	@coinCode nvarchar(10) = null,
	@balance decimal(38,18) = null,
	@balanceLastcheck datetime = NULL,
	@balanceBlock BIGINT = NULL,
	@network nvarchar(20) = null,
	@preferred tinyint = null,
	@walletData nvarchar(512) = null,
	@providerId int = null,
	@defi tinyint = null

as
	if @id<=0
	begin
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode, network, preferred, walletData, providerId, defi)
		select @reserveID, @address, @privateKeyID, @signerKeyID, @coinCode, @network, @preferred, @walletData, @providerId, @defi
		select @id = SCOPE_IDENTITY()
	end
	else
	begin
		update customerReserveWallet
		set reserveID = isnull(@reserveID,reserveID),
			address = isnull(@address, address),
			privateKeyID = isnull(@privateKeyID, privateKeyID),
			signerKeyID = isnull(@signerKeyID,signerKeyID),
			coinCode = isnull(@coinCode,coinCode),
			network =  isnull(@network,network),
			balance = isnull(@balance,balance),
			balanceLastCheck = isnull(@balanceLastCheck,balanceLastCheck),
			preferred = isnull(@preferred,preferred),
			walletData = isnull(@walletData, walletData),
			providerId = isnull(@providerId, providerId),
			balanceBlock = ISNULL(@balanceBlock, balanceBlock),
			defi = isnull(@defi,defi)
		where id=@id

	END
    
	EXEC dbo.spGetReservePool @walletID = @id
GO
ALTER proc [dbo].[spSaveIntermediateTransaction]
	@id int,
	@customerID int = NULL,
	@destinationProfileID int = NULL,
	@intermediateProfileID int = NULL,
	@parentTransactionID int = NULL,
	@dt datetime = NULL,
	@amount decimal(38, 18) = NULL,
	@txID nvarchar(300) = NULL,
	@confirmStatus tinyint = NULL,
	@accountingSyncDate datetime = NULL,
	@accountingError nvarchar(max) = NULL,
	@accountingID int = NULL,
	@transactionType tinyint = null,
	@intermediateWallet nvarchar(300) = null
as
	if isnull(@intermediateProfileID,0) = 0 and isnull(@intermediateWallet,'') != ''
		select @intermediateProfileID = id from intermediateProfile where entryWallet = @intermediateWallet 

	if @id<=0
	begin
		insert intermediateTransaction(customerID,destinationProfileID,intermediateProfileID,parentTransactionID,dt,amount,txID,confirmStatus,accountingSyncDate,accountingError,accountingID,transactionType,intermediateWallet)
		select @customerID,@destinationProfileID,@intermediateProfileID,@parentTransactionID,@dt,@amount,@txID,@confirmStatus,@accountingSyncDate,@accountingError,@accountingID,@transactionType,@intermediateWallet 
		select SCOPE_IDENTITY() id
	end
	else
		if @customerID is null
		begin
			delete from intermediateTransaction  where id=@id
			select @id id
		end
		else
		begin
			update intermediateTransaction
			set destinationProfileID  = ISNULL(@destinationProfileID,destinationProfileID),
				intermediateProfileID  = ISNULL(@intermediateProfileID,intermediateProfileID),
				parentTransactionID  = ISNULL(@parentTransactionID,parentTransactionID),
				dt  = ISNULL(@dt,dt),
				amount  = ISNULL(@amount,amount),
				txID  = ISNULL(@txID,txID),
				confirmStatus  = ISNULL(@confirmStatus,confirmStatus),
				accountingSyncDate  = ISNULL(@accountingSyncDate,accountingSyncDate),
				accountingError  = @accountingError,
				accountingID  = ISNULL(@accountingID,accountingID),
				transactionType = isnull(@transactionType,transactionType),
				intermediateWallet = isnull(@intermediateWallet,intermediateWallet)
			where id=@id
			select id from intermediateTransaction where id=@id
		end
GO