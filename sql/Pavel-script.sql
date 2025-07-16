create or alter proc spSaveInvestment
	@id int,
	@status int,
	@customerID int = NULL,
	@transactionID int = NULL,
	@appGroupID int = NULL,
	@providerID int = NULL,
	@offerID int = NULL,
	@providerAccountID nvarchar(100) = NULL,
	@createBy int = NULL,
	@expectedTx int = NULL
as
begin
	if @id<=0 and exists(select top 1 1 from invest where transactionID=@transactionID)
		select @id= id from invest where transactionID=@transactionID
	if @id<=0
	begin
		insert invest(customerID,transactionID,appGroupID,providerID,offerID,providerAccountID,createBy,createDate,status,expectedTx)
		select @customerID,@transactionID,@appGroupID,@providerID,@offerID,@providerAccountID,@createBy,getdate(),@status,@expectedTx
		select @id = SCOPE_IDENTITY()
	end
	else
	begin
		update invest
		set status = @status,
			expectedTx = isnull(@expectedTx,expectedTx),
			providerAccountID = isnull(@providerAccountID,providerAccountID)
		where id=@id	
	end
	select * from invest where id=@id
end
go