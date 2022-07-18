BEGIN TRANSACTION
SET QUOTED_IDENTIFIER ON
SET ARITHABORT ON
SET NUMERIC_ROUNDABORT OFF
SET CONCAT_NULL_YIELDS_NULL ON
SET ANSI_NULLS ON
SET ANSI_PADDING ON
SET ANSI_WARNINGS ON
COMMIT
BEGIN TRANSACTION
GO
CREATE TABLE dbo.Tmp_customerWalletBalanceTracking
	(
	id int NOT NULL IDENTITY (1, 1),
	appID int NOT NULL,
	accountID int NULL,
	updateDate datetime NOT NULL,
	blockchainBalance decimal(38, 18) NULL,
	dbBalance decimal(38, 18) NULL,
	dbPending decimal(38, 18) NULL,
	lastTxID int NULL,
	lastBlockNumber bigint NULL,
	isGood bit NULL
	)  ON [PRIMARY]
GO
ALTER TABLE dbo.Tmp_customerWalletBalanceTracking SET (LOCK_ESCALATION = TABLE)
GO
SET IDENTITY_INSERT dbo.Tmp_customerWalletBalanceTracking ON
GO
IF EXISTS(SELECT * FROM dbo.customerWalletBalanceTracking)
	 EXEC('INSERT INTO dbo.Tmp_customerWalletBalanceTracking (id, appID, accountID, updateDate, blockchainBalance, dbBalance, dbPending, lastTxID, lastBlockNumber, isGood)
		SELECT t.id, app.id appID, accountID, t.updateDate, blockchainBalance, dbBalance, dbPending, lastTxID, lastBlockNumber, isGood FROM dbo.customerWalletBalanceTracking t WITH (HOLDLOCK TABLOCKX)
		LEFT OUTER JOIN dbo.customerAccount acc on t.accountID = acc.id 
		LEFT OUTER JOIN dbo.customerApp app on acc.appGroupID = app.groupID and app.archiveDate is null and app.deleteDate is null
		where app.id is not null')
GO
SET IDENTITY_INSERT dbo.Tmp_customerWalletBalanceTracking OFF
GO
IF EXISTS(SELECT * FROM dbo.Tmp_customerWalletBalanceTracking)
	DROP TABLE dbo.customerWalletBalanceTracking
GO
IF EXISTS(SELECT * FROM dbo.Tmp_customerWalletBalanceTracking)
	EXECUTE sp_rename N'dbo.Tmp_customerWalletBalanceTracking', N'customerWalletBalanceTracking', 'OBJECT' 
GO
ALTER TABLE dbo.customerWalletBalanceTracking ADD CONSTRAINT
	PK__customer__3213E83F2C592A9B PRIMARY KEY CLUSTERED 
	(
	id
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

GO
COMMIT
GO
ALTER proc [dbo].[spSaveBalanceTracking]
	@id int,
	@appID int,
	@accountID int = null,
	@blockchainBalance decimal(38,18) = null,
	@dbBalance decimal(38,18) = null,
	@dbPending decimal(38,18) = null,
	@lastTxID int = null,
	@lastBlockNumber bigint = null
as
	declare @isGood bit = 0
	if isnull(@blockchainBalance,0) = (isnull(@dbBalance,0)+isnull(@dbPending,0))
		select @isGood=1
	if @id<=0
	begin
		select @id=a.maxid from (select appID, max(id) maxid from customerWalletBalanceTracking where appID=@appID group by appID) a
		if @id>0 and not exists(select * from customerWalletBalanceTracking where @id=id and isGood=@isGood)
			select @id=0 -- insert new record if goodness has changed
	end

	if @id>0
	begin
		update customerWalletBalanceTracking
		set blockchainBalance = isnull(@blockchainBalance,blockchainBalance),
			dbBalance = @dbBalance,
			dbPending = @dbPending,
			lastTxID = case when @isGood=1 then isnull(@lastTxID,lastTxID) else lastTxID end, -- don't change in update if bad to see very first fail
			lastBlockNumber = case when @isGood=1 then isnull(@lastBlockNumber,lastBlockNumber) else lastBlockNumber end, -- don't change in update if bad to see very first fail
			updateDate =  case when @isGood=1 then getdate() else updateDate end
		where id=@id
		select id from customerWalletBalanceTracking where id=@id
	end
	else
	begin
		insert customerWalletBalanceTracking(appID,accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,updatedate)
		select @appID,@accountID,@blockchainBalance,@dbBalance,@dbPending,@lastTxID,@lastBlockNumber,@isGood,getdate()
		select SCOPE_IDENTITY() id
	end
GO