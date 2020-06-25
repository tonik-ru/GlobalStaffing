if exists(select top 1 1 from sys.procedures where name = 'spFindOutgoingTransaction')
	drop proc spFindOutgoingTransaction
GO
create proc spFindOutgoingTransaction
	@customerID int,
    @txID nvarchar(300) = null,
    @from nvarchar(50) = null,
    @to nvarchar(50) = null,
    @coinCode nvarchar(20) = null,
    @amount decimal (38,18) = null,
    @fromDt datetime = null
AS
	if not exists(select top 1 1 from transactions where 
		(@txID is not null and txID = @txID) or 
		(customerID= @customerID and 
		txID is null and 
		createDate >= @fromDt and 
		fromWallet = @from and
		(@amount is null or fromAmount = @amount) and
		(@coinCode is null or fromCoinCode = @coinCode) and 
		confirmStatus in (1,4,5)))
	begin
		select 1 as alert
	end
	else
		select 0 as alert
GO
ALTER PROC [dbo].[spSaveInvestTransaction]
	@id INT,
	@customerID INT,
	@accountID int = null,
	@parentTransactionID INT=NULL,
	@fromWallet NVARCHAR(50)=null,
	@toWallet NVARCHAR(50)=null,
	@coinCode NVARCHAR(20)=null,
	@amount DECIMAL(38,18)= null,
	@amountFiat MONEY= null,
	@txID NVARCHAR(300)= null,
	@marketTxID NVARCHAR(300) = null,
	@confirmStatus TINYINT= null,
	@confirmDate DATETIME= null,
	@typeID INT=null,
	@userID INT= null,
	@lastError NVARCHAR(MAX)= null
AS
	IF @id<=0
	BEGIN
		--check for existing
		select @id = id from investTransaction where parentTransactionID = @parentTransactionID and typeID = @typeID
		if @id > 0
		begin
			SELECT @id id
			return
		end
		

		INSERT dbo.investTransaction
		(
		    customerID,
		    accountID,
			parentTransactionID,
		    fromWallet,
		    toWallet,
		    coinCode,
		    amount,
		    amountFiat,
		    txID,
			marketTxID,
		    confirmStatus,
		    confirmDate,
		    typeID,
		    createDate,
		    createBy,
		    updateDate,
		    updateBy,
		    lastError
		)
		VALUES
		(   @customerID,
		    @accountID,
			@parentTransactionID,
		    @fromWallet,
		    @toWallet,  
		    @coinCode,  
		    @amount,    
		    @amountFiat,
		    @txID,      
			@marketTxID,
		    @confirmStatus,
		    @confirmDate, 
		    @typeID,      
		    GETDATE(), -- createDate - datetime
		    @userID, 
		    GETDATE(), -- updateDate - datetime
		    @userID, 
		    @lastError 
		    )
		SELECT SCOPE_IDENTITY() id
    END
	ELSE
    BEGIN
		UPDATE dbo.investTransaction
		SET fromWallet=ISNULL(@fromWallet,fromWallet),
			toWallet=ISNULL(@toWallet,toWallet),
			coinCode=ISNULL(@coinCode,coinCode),
			amount=ISNULL(@amount,amount),
			amountFiat=ISNULL(@amountFiat,amountFiat),
			txID=ISNULL(@txID,txID),
			marketTxID=ISNULL(@marketTxID,marketTxID),
			confirmStatus=ISNULL(@confirmStatus,confirmStatus),
			confirmDate=ISNULL(@confirmDate,confirmDate),
			typeID=ISNULL(@typeID,typeID),
			updateBy=ISNULL(@userID,updateBy),
			lastError=ISNULL(@lastError,lastError),
			updateDate=GETDATE()
		WHERE id=@id
		IF @@ROWCOUNT>0
			SELECT @id id
		ELSE
			SELECT 0 id
    END
GO