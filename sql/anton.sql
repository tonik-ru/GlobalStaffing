ALTER proc [dbo].[spSaveCustomerReserveWallet]
	@id int,
	@reserveID int = null,
	@address nvarchar(50) = null,
	@privateKeyID nvarchar(500) = null,
	@signerKeyID nvarchar(500) = null,
	@coinCode nvarchar(10) = null,
	@balance decimal(38,18) = null,
	@balanceLastcheck datetime = NULL,
	@balanceBlock BIGINT = NULL
as
	if @id<=0
	begin
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode)
		select @reserveID, @address, @privateKeyID, @signerKeyID, @coinCode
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
			balance = isnull(@balance,balance),
			balanceLastCheck = isnull(@balanceLastCheck,balanceLastCheck),
			balanceBlock = ISNULL(@balanceBlock, balanceBlock)
		where id=@id

	END
    
	EXEC dbo.spGetReservePool @walletID = @id
	
GO