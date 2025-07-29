create or alter proc spSaveInvestment
	@id int,
	@status int,
	@customerID int = NULL,
	@transactionID int = NULL,
	@appID int = null,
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

		insert invest(customerID,transactionID,appID,providerID,offerID,providerAccountID,createBy,createDate,status,expectedTx)
		select @customerID,@transactionID,@appID,@providerID,@offerID,@providerAccountID,@createBy,getdate(),@status,@expectedTx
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
GO
if exists (select top 1 1 from sys.foreign_keys where object_id = object_id('invest') and name ='FK_invest_customerAppGroup')
	alter table invest drop constraint FK_invest_customerAppGroup;
GO
if exists (select top 1 1 from sys.columns where object_id = object_id('invest') and name = 'appGroupID')
	alter table invest drop column appGroupID;
GO