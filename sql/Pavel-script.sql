ALTER proc [dbo].[spInsertTransactionFeeDetail]
	@feeID int,
	@transactionID int,
	@customerID int,
	@typeID int,
	@amount money
as

	if @feeID =0
		select @feeID = id from transactionFees where transactionID = @transactionID and amount =0 and spent=0
	if isnull(@feeID,0)=0
	begin
		insert into transactionFees (transactionID,customerID,transactionAmount,toCoinCode,createDate,amount,spent)
		select @transactionID,@customerID,t.fromAmountFiat,t.toCoinCode,getDate(),0,0
		from transactions t where t.id = @transactionID;

		select @feeID=SCOPE_IDENTITY()
	end
	if not exists(select 1 from transactionFeeDetails where feeID = @feeID and typeID = @typeID)
	begin
		insert into transactionFeeDetails (feeID,transactionID,customerID,typeID,amount)
		select @feeID,@transactionID,@customerID,@typeID,@amount 
	
		select SCOPE_IDENTITY() id
	end
	else
		select id
		from transactionFeeDetails 
		where feeID = @feeID and typeID = @typeID
GO