if not exists(select top 1 1 from sys.tables where name='interestMarket')
	create table interestMarket(
		id int IDENTITY(1,1) PRIMARY KEY,
		[name] nvarchar(50) not null,
		typeID int null,
		accessKey nvarchar(200) null,
		secretKeyID nvarchar(500) null,
		username nvarchar(50) null,
		[password] nvarchar(50) null)
GO
if not exists(select top 1 1 from sys.tables where name='interestAccount')
	create table interestAccount(
		id int IDENTITY(1,1) PRIMARY KEY,
		customerID int not null,
		appID int null,
		marketID int null,
		accountID nvarchar(100) null,
		coinCode nvarchar(20) null,
		interestRate decimal(9,3) null,
		balance decimal(38,18) null,
		accrued decimal(38,18) null,
		pendingAccrual decimal(38,18) null,
		dailyAccrual decimal(38,18) null,
		marketAccrued decimal(38,18) null,
		marketPendingAccrual decimal(38,18) null,
		marketDailyAccrual decimal(38,18) null,
		nextPayoutDt date null,
		lastAccrualDt date null,
		updateDate datetime NULL,
		deleteDate DATETIME NULL)
GO
if not exists(select top 1 1 from sys.tables where name='interestTransaction')
	create table interestTransaction(
		id int IDENTITY(1,1) PRIMARY KEY,
		customerID int not null,
		interestID int not null,
		parentTransactionID int NULL,
		fromWallet nvarchar(50) null,
		toWallet nvarchar(50) null,
		coinCode nvarchar(20) null,
		amount decimal(38,18) null,
		amountFiat money null,
		txID nvarchar(300) null,
		marketTxID nvarchar(300) null,
		confirmStatus tinyint null,
		confirmDate datetime null,
		typeID int null,
		createDate datetime null,
		createBy int null,
		updateDate datetime null,
		updateBy int null,
		lastError nvarchar(max) null)
GO
IF EXISTS (SELECT TOP 1 1 FROM sys.procedures WHERE name = 'spGetInterestAccount')
	DROP PROC spGetInterestAccount
GO



CREATE PROC spGetInterestAccounts
	@id int = NULL,
	@customerID INT=null,
	@appID INT =null
AS
	DECLARE @subject TABLE(id INT PRIMARY KEY)

	INSERT  @subject SELECT id
	FROM dbo.interestAccount
	WHERE (@id IS NULL OR id=@id)
		AND (@customerID IS NULL OR customerID=@customerID)
		AND (@appID IS NULL OR appID=@appID)

	SELECT *
	FROM dbo.interestAccount a
	INNER JOIN @subject s ON a.id=s.id

	SELECT *
	FROM dbo.interestMarket m
	WHERE id IN (SELECT marketID FROM dbo.interestAccount a INNER JOIN @subject s ON a.id=s.id)
GO
IF EXISTS (SELECT TOP 1 1 FROM sys.procedures WHERE name = 'spSaveInterestTransaction')
	DROP PROC spSaveInterestTransaction
GO
CREATE PROC spSaveInterestTransaction
	@id INT,
	@customerID INT,
	@interestID INT=NULL,
	@parentTransactionID INT=NULL,
	@fromWallet NVARCHAR(50)=null,
	@toWallet NVARCHAR(50)=null,
	@coinCode NVARCHAR(20)=null,
	@amount DECIMAL(38,18)= null,
	@amountFiat MONEY= null,
	@txID NVARCHAR(300)= null,
	@marketTxID NVARCHAR(300) null,
	@confirmStatus TINYINT= null,
	@confirmDate DATETIME= null,
	@typeID INT=null,
	@userID INT= null,
	@lastError NVARCHAR(MAX)= null
AS
	IF @id<=0
	BEGIN
		INSERT dbo.interestTransaction
		(
		    customerID,
		    interestID,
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
		    @interestID,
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
		UPDATE dbo.interestTransaction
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
IF EXISTS(SELECT TOP 1 1 FROM sys.procedures WHERE  name='spGetInvestBalances')
	DROP PROC spGetInvestBalances
GO
CREATE PROC spGetInvestBalances
	@customerID int
AS
	SELECT b.*
	FROM customerAccountInvestBalance b
	INNER JOIN dbo.customerAccount a ON b.accountID=a.id
	WHERE b.customerID=@customerID
GO

ALTER proc [dbo].[spSaveCustomerApp]
@id int,
@customerID int,
@name nvarchar(100) = null,
@exchangeID int = null,
@apiKey nvarchar(100) = null,
@secretKeyID nvarchar(500) = null,
@signerKeyID nvarchar(500)= null,
@bankID nvarchar(50) = null,
@bankName nvarchar(50) = null,
@plaidID int = null,
@autoreplenish bit = null,
@proxy nvarchar(max) = null,
@locked bit = null,
@updateBy int = NULL,
@investTypeID INT = NULL,
@investAccountID NVARCHAR(100) = NULL,
@investAccessKey NVARCHAR(200) = NULL,
@investSecretKeyID NVARCHAR(500) = NULL,
@investUsername NVARCHAR(50) = NULL,
@investPassword NVARCHAR(50) = NULL

as

if @customerID <= 0
begin
	if exists(select 1 from destinationProfile where deleteDate is null and  withdrawAppID = @id)
		RAISERROR (N'Profile exists from selected app', 16, 1)
	else if exists(select 1 from customerAccount where deleteDate is null and  appID = @id)
		RAISERROR (N'Account exists from selected app', 16, 1)
	else if exists(select 1 from depositSchedule where deleteDate is null and  (fromAppID = @id or toAppID = @id))
		RAISERROR (N'Recurring Deposit exists from selected app', 16, 1)

	update customerApp set 
		deleteDate = getdate(), updateBy = @updateBy
	where id = @id
end
else if @id <= 0
begin
	if exists(select 1 from customerApp 
						where customerID= @customerID 
						and deleteDate is null 
						and isnull(apiKey,'') = isnull(@apiKey,'') 
						and isnull(bankID,'') = isnull(@bankID,'') 
						and isnull(bankName,'') = isnull(@bankName,'') 
						and isnull(plaidID,0) = isnull(@plaidID,0))
	begin
		RAISERROR ('Account already exists', 16, 1)
		return -1
	end		

	insert into customerApp (
		customerID,
		name,
		exchangeID,
		apiKey,
		secretKeyID,
		signerKeyID,
		bankID,
		bankName,
		plaidID,
		autoReplinish, 
		proxy,
		locked,
		createDate,
		updateDate,
		updateBy,
		investTypeID,
		investAccountID,
		investAccessKey,
		investSecretKeyID,
		investUsername,
		investPassword
)
	select
		@customerID,
		@name,
		@exchangeID,
		@apiKey,
		@secretKeyID,
		@signerKeyID,
		@bankID,
		@bankName,
		@plaidID, 
		@autoreplenish, 
		@proxy,
		@locked,
		getdate(),
		GETDATE(),
		@updateBy,
		@investTypeID,
		@investAccountID,
		@investAccessKey,
		@investSecretKeyID,
		@investUsername,
		@investPassword
		
	select @id = SCOPE_IDENTITY()
end
else
begin
	update customerApp set
		name = isnull(@name,name),
		exchangeID = isnull(@exchangeID,exchangeID),
		apiKey = isnull(@apiKey,apiKey),
		secretKeyID = isnull(@secretKeyID,secretKeyID),
		signerKeyID = isnull(@signerKeyID,signerKeyID),
		bankID = isnull(@bankID,bankID),
		bankName = isnull(@bankName,bankName),
		plaidID = isnull(@plaidID,plaidID), 
		autoReplinish = isnull(@autoreplenish,autoReplinish),
		proxy = isnull(@proxy,proxy),
		investTypeID = ISNULL(@investTypeID,investTypeID),
		investAccountID = ISNULL(@investAccountID,investAccountID),
		investAccessKey = ISNULL(@investAccessKey,investAccessKey),
		investSecretKeyID = ISNULL(@investSecretKeyID,investSecretKeyID),
		investUsername = ISNULL(@investUsername,investUsername),
		investPassword = ISNULL(@investPassword,investPassword),		
		updateDate = getdate(),
		updateBy = @updateBy
	where id = @id
end

select 'id' = @id
GO
IF EXISTS(SELECT TOP 1 1 FROM sys.procedures WHERE  name='spSaveInvestBalance')
	DROP PROC spSaveInvestBalance
GO
CREATE PROC spSaveInvestBalances
	@id INT,
	@customerID INT,
	@accountID INT = NULL,
	@balance DECIMAL(38, 18) = NULL,
	@accrued DECIMAL(38, 18) = NULL,
	@pendingAccrual DECIMAL(38, 18) = NULL,
	@dailyAccrual DECIMAL(38, 18) = NULL,
	@marketAccrued DECIMAL(38, 18) = NULL,
	@marketPendingAccrual DECIMAL(38, 18) = NULL,
	@marketDailyAccrual DECIMAL(38, 18) = NULL,
	@nextPayoutDt DATE = NULL,
	@lastAccrualDt DATE = NULL
AS
	IF @ID<=0
	BEGIN
		INSERT dbo.customerAccountInvestBalance
		(
		    customerID,
		    accountID,
		    balance,
		    accrued,
		    pendingAccrual,
		    dailyAccrual,
		    marketAccrued,
		    marketPendingAccrual,
		    marketDailyAccrual,
		    nextPayoutDt,
		    lastAccrualDt,
		    updateDate
		)
		VALUES
		(   @customerID,         -- customerID - int
		    @accountID,         -- accountID - int
		    @balance,      -- balance - decimal(38, 18)
		    @accrued,      -- accrued - decimal(38, 18)
		    @pendingAccrual,      -- pendingAccrual - decimal(38, 18)
		    @dailyAccrual,      -- dailyAccrual - decimal(38, 18)
		    @marketAccrued,      -- marketAccrued - decimal(38, 18)
		    @marketPendingAccrual,      -- marketPendingAccrual - decimal(38, 18)
		    @marketDailyAccrual,      -- marketDailyAccrual - decimal(38, 18)
		    @nextPayoutDt, -- nextPayoutDt - date
		    @lastAccrualDt, -- lastAccrualDt - date
		    GETDATE()  -- updateDate - datetime
		    )
		SELECT SCOPE_IDENTITY() id
	END
	ELSE
	BEGIN
		UPDATE dbo.customerAccountInvestBalance
		SET balance = ISNULL(@balance,balance),
			accrued = ISNULL(@accrued,accrued),
			pendingAccrual = ISNULL(@pendingAccrual,pendingAccrual),
			dailyAccrual = ISNULL(@dailyAccrual,dailyAccrual),
			marketAccrued = ISNULL(@marketAccrued,marketAccrued),
			marketPendingAccrual = ISNULL(@marketPendingAccrual,marketPendingAccrual),
			marketDailyAccrual = ISNULL(@marketDailyAccrual,marketDailyAccrual),
			nextPayoutDt = ISNULL(@nextPayoutDt,nextPayoutDt),
			lastAccrualDt = isnu (@lastAccrualDt,lastAccrualDt),
			updateDate = GETDATE()
		WHERE id=@id
		select id FROM dbo.customerAccountInvestBalance WHERE id=@id
	END

GO


