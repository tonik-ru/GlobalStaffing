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
IF EXISTS (SELECT TOP 1 1 FROM sys.procedures WHERE name = 'spGetInterestTransaction')
	DROP PROC spGetInterestTransaction
GO
CREATE PROC spGetInterestTransaction
	@customerID INT,
	@type INT,
	@fromDt DATETIME = NULL,
	@toDt DATETIME = NULL,
	@status INT = NULL,
	@parentTransactionID INT = NULL,
	@id INT = NULL
AS
	SELECT * 
	FROM dbo.interestTransaction
	WHERE (@id IS NOT NULL AND id=@id) OR (
		(customerID=0 OR customerID=@customerID)
		AND (@type=-1 OR typeID=@type)
		AND (@fromDt IS NULL OR createDate>=@fromDt)
		AND (@toDt IS NULL OR createDate<=@toDt)
		AND (@status IS NULL OR confirmStatus=@status)
		AND (@parentTransactionID IS NULL OR parentTransactionID=@parentTransactionID)
		)
GO


