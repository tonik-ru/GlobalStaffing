create or alter proc spSaveInvestBook
	@id int,
	@dt datetime=null,
	@investID int=null,
	@transactionID int=null,
	@direction tinyint=null,
	@coinCode nvarchar(20)=null,
	@network nvarchar(10)=null,
	@amount decimal(38,18),
	@amountFiat decimal(38,18)
as
begin
	if @id<=0 and exists(select top 1 1 from investBook where @investID=investID and @transactionID=transactionID and @coinCode=coinCode and @network=network)
		select @id=id from investBook where @investID=investID and @transactionID=transactionID and @coinCode=coinCode and @network=network	

	if @id<=0
	begin
		if @dt is null or @investID is null or @transactionID is null or @direction is null or @coinCode is null or @network is null
			RAISERROR ('All parameters must be filled in', 16, 1)
		insert investBook(dt,investID,transactionID,direction,coinCode,network,amount,amountFiat)
		select @dt,@investID,@transactionID,@direction,@coinCode,@network,@amount,@amountFiat
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update investBook
		set amount=@amount, amountFiat=@amountFiat
		where id=@id
		select id from investBook where id=@id
	end
end
