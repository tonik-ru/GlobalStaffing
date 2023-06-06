if not exists(select top 1 1 from customerReserve where id=3)
	insert customerReserve (name,masterCustomerID) select 'DeFi',3
GO
if not exists(select top 1 1 from customerReserve where id=4)
	insert customerReserve (name,masterCustomerID) select 'CustomerClosing',4
GO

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
	@providerId int = null

as
	if @id<=0
	begin
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode, network, preferred, walletData, providerId)
		select @reserveID, @address, @privateKeyID, @signerKeyID, @coinCode, @network, @preferred, @walletData, @providerId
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
			@walletData = isnull(@walletData, walletData),
			@providerId = isnull(@providerId, providerId),
			balanceBlock = ISNULL(@balanceBlock, balanceBlock)
		where id=@id

	END
    
	EXEC dbo.spGetReservePool @walletID = @id
GO
