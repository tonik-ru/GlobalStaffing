ALTER PROC [dbo].[spInsertTransactionFee]
	@transactionID INT,
	@customerID INT,
	@userID INT,
	@amount MONEY,
	@spent MONEY,
	@typeID INT,
	@txID NVARCHAR(300)=NULL,
	@taskID INT=NULL 
AS
	if not exists(select top 1 1 from transactionFees where customerid=@customerid and transactionID = @transactionID and typeID = @typeID and (txID=@txID or taskID = @taskID ))
	begin
		INSERT transactionFees(transactionID,customerID,createDate,createBy,amount,spent,typeID,txID,taskID)
		SELECT @transactionID,@customerID,GETDATE(),@userID,@amount,@spent,@typeID,@txID,@taskID
		SELECT SCOPE_IDENTITY() id
	end
	else
	begin
		update transactionFees 
		set amount=isnull(@amount,amount),
			spent = isnull(@spent,spent)
		where customerid=@customerid and transactionID = @transactionID and typeID = @typeID and (txID=@txID or taskID = @taskID )
		select id from transactionFees
		where customerid=@customerid and transactionID = @transactionID and typeID = @typeID and (txID=@txID or taskID = @taskID )
	end
GO
