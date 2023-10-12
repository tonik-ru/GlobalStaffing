if NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('archiveTransactions')) 
	create table archiveTransactions (
		transactionID int,
		customerAppID int,
		blockNum bigint,
		constraint FK_archiveTransactions_Transactions foreign key (transactionID) references transactions(id),
		constraint FK_archiveTransactions_CustomerApp foreign key (customerAppID) references customerApp(id),
		constraint PK_archiveTransactions primary key (transactionID)
	)
GO

create or alter proc spGetArchiveAppsData
	@customerID int,
	@network nvarchar(10) = null,
	@customerAppID int = NULL,
	@fromDate datetime = NULL
as
	SELECT app.id,
       MAX(atr.blockNum) AS maxBlockNum,
       SUM(CASE WHEN t.confirmStatus NOT IN (2, 3) THEN 1 ELSE 0 END) AS unfinishedCount,
	   MAX(t.createDate) as maxCreateDate
	FROM archiveTransactions AS atr
		JOIN transactions AS t ON atr.transactionID = t.ID
		JOIN customerApp as app on atr.customerAppID = app.id
	WHERE app.customerID = @customerID
	  AND (@network IS NULL OR app.network like @network)
	  AND (@customerAppID IS NULL OR atr.customerAppID = @customerAppID)
	  AND (
		(
			@fromDate IS NULL AND t.createDate >= ISNULL(app.archiveLastTransferDate, app.archiveDate)
		)
		OR t.createDate >= @fromDate
	  )
	GROUP BY app.id
GO

create or alter proc spCreateArchiveTransaction
	@customerID int,
	@archAppID int,
	@blockNum bigint,
	@fromWallet nvarchar(50) = null,
	@toWallet nvarchar(600) = null,
	@coinCode nvarchar(20) = null,
	@network nvarchar(10) = null,
	@destinationProfileID int = null,
	@fromWalletBB nvarchar(100) = null, 
	@toWalletBB nvarchar(100) = null
as
begin try
	begin transaction
		declare @confirmDate datetime = getdate()
		EXEC dbo.spSaveTransaction @id = -1
           ,@customerID = @customerID
		   ,@createBy = null
           ,@confirmStatus = 1
           ,@confirmDate = @confirmDate
		   ,@fromWallet = @fromWallet
           ,@toWallet = @toWallet
		   ,@fromCoinCode = @coinCode
           ,@toCoinCode = @coinCode
		   ,@network = @network
		   ,@fromNetwork = @network
		   ,@fromAmount = -100
           ,@fromAmountFixed = 1
		   ,@type = 9
		   ,@destinationProfileID = @destinationProfileID
           ,@transactionSpeeed = 3
           ,@fromWalletBB = @fromWalletBB
           ,@toWalletBB = @toWalletBB

		declare @transactionID int
		select top 1 @transactionID=id from transactions where confirmDate = @confirmDate and fromWallet = @fromWallet
		INSERT INTO archiveTransactions (transactionID, customerAppID, blockNum)
		VALUES (@transactionID, @archAppID, @blockNum);
	commit transaction
end try
begin catch
	rollback;
	throw
end catch
GO