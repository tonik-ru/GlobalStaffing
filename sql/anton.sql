IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='customerReserveRule')
begin
CREATE TABLE [dbo].[customerReserveRule]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[reserveId] [int] NOT NULL,
[coinCode] [nvarchar] (10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[network] [nvarchar] (20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[targetBalanceCoin] [decimal] (38, 18) NOT NULL CONSTRAINT [DF_customerReserveRule_targetBalanceUsd] DEFAULT ((0))
)

ALTER TABLE [dbo].[customerReserveRule] ADD CONSTRAINT [PK_customerReserveRule] PRIMARY KEY CLUSTERED  ([id])
END;
GO

IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='customerReserveConsolidationRule')
begin

CREATE TABLE [dbo].[customerReserveConsolidationRule]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[customerReserveRuleId] [int] NOT NULL,
[balancePercent] [float] NOT NULL CONSTRAINT [DF_Table_1_targetBalanceUsd] DEFAULT ((0)),
[gasPricePercent] [float] NOT NULL CONSTRAINT [DF_Table_1_level1GasFeePercent] DEFAULT ((0)),
[minAmountCoin] [float] NOT NULL CONSTRAINT [DF_customerReserveConsolidationRule_minAmountUsd] DEFAULT ((0)),
[conditionType] [int] NOT NULL CONSTRAINT [DF_customerReserveConsolidationRule_type] DEFAULT ((0))
)

ALTER TABLE [dbo].[customerReserveConsolidationRule] ADD CONSTRAINT [PK_customerReserveConsolidationRule] PRIMARY KEY CLUSTERED  ([id])
END;

GO

IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='consolidationTransaction')
begin
CREATE TABLE [dbo].[consolidationTransaction]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[transactionId] [int] NOT NULL,
[reserveId] [int] NOT NULL,
[txid] [nvarchar] (300) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[fromCoinCode] [nvarchar] (10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[fromWallet] [nvarchar] (64) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[fromWalletId] [int] NOT NULL,
[toCoinCode] [nvarchar] (10) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[toWallet] [nvarchar] (64) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[toWalletId] [int] NOT NULL,
[network] [nvarchar] (20) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[amount] [decimal] (38, 18) NOT NULL CONSTRAINT [DF_consolidationTransaction_amount] DEFAULT ((0)),
[createDate] [datetime] NOT NULL,
[finishDate] [datetime] NULL,
[isSuccess] [bit] NOT NULL CONSTRAINT [DF_consolidationTransaction_isSuccess] DEFAULT ((0)),
[isDone] [bit] NOT NULL CONSTRAINT [DF_consolidationTransaction_isDone] DEFAULT ((0)),
[customerReserveRuleId] [int] NULL,
[customerId] [int] NOT NULL,
[feeAmountFiat] [money] NOT NULL CONSTRAINT [DF_consolidationTransaction_feeAmountFiat] DEFAULT ((0)),
[confirmDate] [datetime] NULL
)
ALTER TABLE [dbo].[consolidationTransaction] ADD CONSTRAINT [PK_consolidationTransaction] PRIMARY KEY CLUSTERED  ([id])
END;

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetPendingConsolidationTransactions')
	DROP PROCEDURE spGetPendingConsolidationTransactions;
GO

CREATE PROCEDURE [dbo].[spGetPendingConsolidationTransactions]
AS
	SELECT * FROM dbo.consolidationTransaction tr
	WHERE tr.isDone = 0    
GO


IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='reservePoolSettlement')
begin

CREATE TABLE [dbo].[reservePoolSettlement]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[reserveId] [int] NOT NULL,
[customerReserveRuleId] [int] NOT NULL,
[isIncome] [bit] NOT NULL CONSTRAINT [DF_reservePoolSettlement_isIncome] DEFAULT ((0)),
[date] [datetime] NOT NULL,
[documentTypeId] [int] NULL,
[documentId] [int] NULL,
[amountCoin] [decimal] (38, 18) NOT NULL CONSTRAINT [DF_Table_1_amountUsd] DEFAULT ((0)),
[amountFiat] [money] NOT NULL CONSTRAINT [DF_reservePoolSettlement_amountFiat] DEFAULT ((0)),
[feeAmountFiat] [money] NOT NULL CONSTRAINT [DF_reservePoolSettlement_feeAmountUsd] DEFAULT ((0)),
[feeAmountCoin] [decimal] (38, 18) NOT NULL CONSTRAINT [DF_reservePoolSettlement_feeAmountCoin] DEFAULT ((0)),
[walletId] [int] NULL
)

ALTER TABLE [dbo].[reservePoolSettlement] ADD CONSTRAINT [PK_reservePoolSettlement] PRIMARY KEY CLUSTERED  ([id])
END

GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spConfirmConsolidationTransaction')
	DROP PROCEDURE spConfirmConsolidationTransaction;
GO

CREATE PROCEDURE [dbo].[spConfirmConsolidationTransaction] @id INTEGER
AS
BEGIN
BEGIN TRAN;

DECLARE @confirmStatus INT;

SELECT @confirmStatus = tx.confirmStatus
FROM dbo.consolidationTransaction ct
    INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
WHERE ct.id = @id;

UPDATE ct
SET ct.isDone = 1
   ,ct.txid = tx.txID
   ,ct.finishDate = GETDATE()
   ,ct.amount = tx.toAmount
   ,ct.isSuccess = CASE WHEN tx.confirmStatus = 2 THEN 1 ELSE 0 END
   ,ct.feeAmountFiat = td.gasFiat
   ,ct.confirmDate = GETDATE()
FROM dbo.consolidationTransaction ct
    INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
WHERE ct.id = @id;

IF @confirmStatus = 2
BEGIN
    INSERT INTO dbo.reservePoolSettlement (reserveId, walletId,  customerReserveRuleId, isIncome, date, documentTypeId, documentId, amountCoin, amountFiat, feeAmountFiat, feeAmountCoin)
    SELECT ct.reserveId
	   ,ct.toWalletId
       ,ct.customerReserveRuleId
       ,1
       ,GETDATE()
       ,1
       ,@id
       ,tx.toAmount
       ,tx.toAmountFiat
       ,td.gasFiat
       ,td.gasUsed
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;
END;

COMMIT;
END;

GO



IF NOT EXISTS (SELECT * FROM sys.views WHERE name = 'v_ReserveSettlement_Rest')
BEGIN
    EXECUTE('CREATE VIEW v_ReserveSettlement_Rest as SELECT 1 as t');
END;

GO

ALTER VIEW [dbo].[v_ReserveSettlement_Rest]
WITH SCHEMABINDING 
AS
SELECT st.reserveId, st.walletId, SUM(st.amountCoin * CASE WHEN st.IsIncome = 1 THEN 1.0 ELSE - 1.0 END) AS AmountCoinRest, SUM(st.amountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS AmountFiatRest, 
             SUM(st.feeAmountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS FeeAmountFiatRest, COUNT_BIG(*) AS cb, crw.coinCode, crw.network
FROM   dbo.reservePoolSettlement AS st INNER JOIN
             dbo.customerReserveWallet AS crw ON st.id = crw.id
GROUP BY st.walletId, st.reserveId, crw.coinCode, crw.network

GO

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_v_ReserveSettlement_Rest')
begin
CREATE UNIQUE CLUSTERED INDEX [IX_v_ReserveSettlement_Rest] ON [dbo].[v_ReserveSettlement_Rest] ([reserveId], [walletId], [coinCode], [network])
END

GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSettleReservePoolUsageFee')
	DROP PROCEDURE spSettleReservePoolUsageFee;
GO

CREATE PROCEDURE [dbo].[spSettleReservePoolUsageFee] @reserveId INT
   ,@walletId INT
   ,@documentTypeId INT
   ,@documentId INT
   ,@amountCoin DECIMAL(38, 18)
AS
DECLARE @amountCoinRest DECIMAL(38, 18)
   ,@amountFiatRest MONEY
   ,@feeAmountFiatRest DECIMAL(38, 18)
   ,@amountPercent FLOAT = 0
   ,@settlementAmountCoin DECIMAL(38, 18) = 0
   ,@settlementAmounFiat MONEY = 0
   ,@settlementFeeAmount MONEY = 0;


SELECT @amountCoinRest = r.AmountCoinRest
   ,@amountFiatRest = r.AmountFiatRest
   ,@feeAmountFiatRest = r.FeeAmountFiatRest
FROM dbo.v_ReserveSettlement_Rest r WITH (NOEXPAND)
WHERE r.reserveId = @reserveId
	  AND r.walletId = @walletId;

IF @amountCoin > 0 AND @amountCoinRest > 0
BEGIN
    IF @amountCoin >= @amountCoinRest
    BEGIN
        SET @settlementAmountCoin = @amountCoinRest;
        SET @settlementAmounFiat = @amountFiatRest;
        SET @settlementFeeAmount = @feeAmountFiatRest;
    END;
    ELSE
    BEGIN
        SET @amountPercent = @amountCoin / @amountCoinRest;
        SET @settlementAmountCoin = @amountCoin;
        SET @settlementAmounFiat = @amountFiatRest * @amountPercent;
        SET @settlementFeeAmount = @feeAmountFiatRest * @amountPercent;
    END;

    INSERT INTO dbo.reservePoolSettlement (reserveId, walletId, customerReserveRuleId, isIncome, date, documentTypeId, documentId, amountCoin, amountFiat, feeAmountFiat, feeAmountCoin)
    VALUES (@reserveId, @walletId, 0, 0, GETDATE(), @documentTypeId, @documentId, @settlementAmountCoin, @settlementAmounFiat, @settlementFeeAmount, 0);
END;

SELECT @settlementFeeAmount FeeAmountFiat;

GO

ALTER proc [dbo].[spGetReservePool]
	@customerID int=-1,
	@poolID int = -1,
	@walletID int = -1
AS
	if @poolID > 0
	begin
		select * from customerReserve where id = @poolID 
		SELECT w.*,
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id and isnull(confirmStatus,0) not in (2) and confirmDate > w.[balanceLastCheck])  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.amount > 0 AND ct.confirmDate > w.balanceLastCheck)
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmDate > w.balanceLastCheck)
		  FROM [dbo].[customerReserveWallet] w
			inner join customerReserve r on r.id = w.reserveID 
		where r.id = @poolID 
		
		SELECT * FROM dbo.customerReserveRule r WHERE r.reserveId = @poolID
		
		SELECT cr.* FROM dbo.customerReserveRule r 
		INNER JOIN dbo.customerReserveConsolidationRule cr ON cr.customerReserveRuleId = r.id
		WHERE r.reserveId = @poolID
	end
	else if @walletID > 0
	begin
		SELECT w.*,
			  'pendingBalance' = (select ISNULL(sum(amount), 0.0) from reserveTransactions where reserveWalletID = w.id and isnull(confirmStatus,0) not in (2) and confirmDate > w.[balanceLastCheck]) +  (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.amount > 0 AND ct.confirmDate > w.balanceLastCheck)
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmDate > w.balanceLastCheck)
		  FROM [dbo].[customerReserveWallet] w
		where w.id = @walletID 
	end
	else if @customerID <=0
	begin
		select r.*,
				'reserveUSDC' = 20000.0,
				'reserveUsedUSDC' = isnull((select sum(amount) from transactionFees f inner join customer c on c.id = f.customerID where typeID = 2 and f.toCoinCode='USDC' and r.id = c.reserveID ),0) * -1,
				'reserveReplenishUSDC' = isnull((select sum(toAmountFiat) from transactions t inner join customer c on c.id = t.customerID where r.id = c.reserveID and confirmStatus = 2 and destinationProfileID = (select reserveReplenishProfileIDUSDC from config)),0),
				'reserveUSDT' = 500.0,
				'reserveUsedUSDT' = isnull((select sum(amount) from transactionFees f inner join customer c on c.id = f.customerID where typeID = 2 and f.toCoinCode='USDT' and r.id = c.reserveID ),0) * -1,
				'reserveReplenishUSDT' = isnull((select sum(toAmountFiat) from transactions t inner join customer c on c.id = t.customerID where r.id = c.reserveID and confirmStatus = 2  and destinationProfileID = (select reserveReplenishProfileIDUSDT from config)),0),
				'reserveETH' = 3000.0,
				'reserveUsedETH' = isnull((select sum(amount) from transactionFees f inner join customer c on c.id = f.customerID where typeID = 2 and f.toCoinCode='ETH' and r.id = c.reserveID ),0) * -1,
				'reserveReplenishETH' = isnull((select sum(toAmountFiat) from transactions t inner join customer c on c.id = t.customerID where r.id = c.reserveID and confirmStatus = 2 and destinationProfileID = (select reserveReplenishProfileIDETH from config)),0),
				'reserveBTC' = 0.0,
				'reserveUsedBTC' = isnull((select sum(amount) from transactionFees f inner join customer c on c.id = f.customerID where typeID = 2 and f.toCoinCode='BTC' and r.id = c.reserveID ),0) * -1,
				'reserveReplenishBTC' = isnull((select sum(toAmountFiat) from transactions t inner join customer c on c.id = t.customerID where r.id = c.reserveID and confirmStatus = 2 and destinationProfileID = (select reserveReplenishProfileIDBTC from config)),0)
		from customerReserve r

		SELECT w.*,
			  'pendingBalance' = (select ISNULL(sum(amount), 0.0) from reserveTransactions where reserveWalletID = w.id and isnull(confirmStatus,0) not in (2) and confirmDate > w.[balanceLastCheck]) +  (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.amount > 0 AND ct.confirmDate > w.balanceLastCheck)
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmDate > w.balanceLastCheck)
			  ,'replenishCustomerID' = case when w.coinCode = repl.toCoinCode then repl.customerID else null end,
			  'replenishProfileID' = case when w.coinCode = repl.toCoinCode then repl.id else null end
		  FROM [dbo].[customerReserveWallet] w
			inner join customerReserve r on r.id = w.reserveID 
			left join (select p.id, p.customerID, p.toCoinCode from destinationProfile p inner join config c on p.id = c.reserveReplenishProfileIDETH 
																				or p.id = c.reserveReplenishProfileIDUSDC 
																				or p.id = c.reserveReplenishProfileIDUSDT
																				or p.id = c.reserveReplenishProfileIDBTC) as repl on repl.toCoinCode = w.coinCode 
		
		SELECT * FROM dbo.customerReserveRule r
		
		SELECT cr.* FROM dbo.customerReserveRule r 
		INNER JOIN dbo.customerReserveConsolidationRule cr ON cr.customerReserveRuleId = r.id
	end
	else
	begin
		select cr.* from customerReserve cr
		inner join customer c on c.reserveID = cr.id
		where c.id = @customerID

		select * from customerReserveWallet w
		inner join  customerReserve r on r.id = w.reserveID
		inner join customer c on c.reserveID = r.id
		where c.id = @customerID

		SELECT r.* FROM dbo.customerReserve cr
		INNER JOIN dbo.customer c ON c.reserveID = cr.id
		INNER JOIN dbo.customerReserveRule  r ON cr.id = r.reserveId
		WHERE c.id = @customerID

		SELECT cr.* FROM dbo.customerReserve cr
		INNER JOIN dbo.customer c ON c.reserveID = cr.id
		INNER JOIN dbo.customerReserveRule  r ON cr.id = r.reserveId
		INNER JOIN  dbo.customerReserveConsolidationRule crcr ON crcr.customerReserveRuleId = r.id
		WHERE c.id = @customerID
	end

GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetReservePoolSettlementRests')
	DROP PROCEDURE spGetReservePoolSettlementRests;
GO

CREATE PROCEDURE [dbo].[spGetReservePoolSettlementRests] @reserveId INT = 0
   ,@coinCode NVARCHAR(10) = NULL
   ,@network NVARCHAR(20) = NULL
AS
SET NOCOUNT ON;

SELECT *
FROM dbo.v_ReserveSettlement_Rest r WITH (NOEXPAND)
WHERE (r.reserveId = @reserveId OR @reserveId = 0)
      AND (r.coinCode = @coinCode OR @coinCode IS NULL)
      AND (r.network = @network OR @network IS NULL)
	  AND r.AmountCoinRest <> 0
GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSaveConsolidationTransaction')
	DROP PROCEDURE spSaveConsolidationTransaction;
GO

CREATE PROCEDURE [dbo].[spSaveConsolidationTransaction] @id INTEGER = 0
   ,@transactionId INT = DEFAULT
   ,@reserveId INT = DEFAULT
   ,@txid NVARCHAR(300) = DEFAULT
   ,@fromCoinCode nvarchar(10) = DEFAULT
   ,@fromWallet NVARCHAR(64) = DEFAULT
   ,@fromWalletId INT = DEFAULT
   ,@toCoinCode NVARCHAR(10) = DEFAULT
   ,@toWallet NVARCHAR(64) = DEFAULT
   ,@toWalletId INT = DEFAULT
   ,@network NVARCHAR(20) = DEFAULT
   ,@amount DECIMAL(38, 18) = DEFAULT
   ,@finishDate DATETIME = DEFAULT
   ,@customerReserveRuleId INT = DEFAULT
   ,@customerId INT = DEFAULT
   ,@isSuccess BIT = 0
   ,@isDone BIT = 0
AS


IF @id <= 0
BEGIN
	INSERT INTO dbo.consolidationTransaction (transactionId, reserveId, txid, fromCoinCode, fromWallet, fromWalletId, toCoinCode, toWallet, toWalletId, network, amount, createDate, finishDate, isSuccess, isDone, customerReserveRuleId, customerId, feeAmountFiat, confirmDate)
    VALUES (@transactionId, @reserveId, @txid, @fromCoinCode, @fromWallet, @fromWalletId, @toCoinCode, @toWallet, @toWalletId, @network, @amount, GETDATE(), NULL, 0, 0, @customerReserveRuleId, @customerId, 0, GETDATE());

    SELECT @id = SCOPE_IDENTITY();
END;
ELSE
BEGIN
    UPDATE dbo.consolidationTransaction
    SET txid = ISNULL(@txid, txid)
       ,finishDate = ISNULL(@finishDate, finishDate)
       ,isSuccess = ISNULL(@isSuccess, isSuccess)
       ,isDone = ISNULL(@isDone, isDone)
	   ,confirmDate = GETDATE()
    WHERE id = @id;
END;

SELECT @id Id

GO

IF NOT EXISTS (SELECT * FROM  sys.objects o WHERE o.name='FK_customerReserveConsolidationRule_customerReserveRule')
	ALTER TABLE [dbo].[customerReserveConsolidationRule] ADD CONSTRAINT [FK_customerReserveConsolidationRule_customerReserveRule] FOREIGN KEY ([customerReserveRuleId]) REFERENCES [dbo].[customerReserveRule] ([id])
GO

IF NOT EXISTS (SELECT * FROM  sys.objects o WHERE o.name='FK_customerReserveRule_customerReserve')
	ALTER TABLE [dbo].[customerReserveRule] ADD CONSTRAINT [FK_customerReserveRule_customerReserve] FOREIGN KEY ([reserveId]) REFERENCES [dbo].[customerReserve] ([id])
GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='getGasPricePercent')
	DROP PROCEDURE getGasPricePercent;
GO

CREATE PROCEDURE [dbo].[getGasPricePercent] @coinCode AS NVARCHAR(10)
   ,@gasPrice AS INT
   ,@intervalDays AS INT

AS
DECLARE @startDate AS DATETIME = DATEADD(DAY, -@intervalDays, GETDATE())
   ,@count INT
   ,@posNum INT
   ,@posPercent FLOAT = 0;

SELECT @count = COUNT(*)
FROM dbo.networkGas g
WHERE g.coinCode = @coinCode
      AND g.dt > @startDate;

SELECT @posNum = COUNT(*)
FROM dbo.networkGas g
WHERE g.coinCode = @coinCode
      AND g.dt > @startDate
      AND g.average < @gasPrice;

IF @count > 0
    SET @posPercent = ISNULL(@posNum, 1) * 100 / CONVERT(FLOAT, @count);

SELECT @posPercent AS PositionPercent;


GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetBBRest')
	DROP PROCEDURE spGetBBRest;
GO

CREATE PROCEDURE spGetBBRest @coinCode AS NVARCHAR(10) = DEFAULT
AS
BEGIN
    SELECT bs.coinCode
       ,SUM(bs.amount * CASE WHEN bs.opCode = 1 THEN 1.0 ELSE -1.0 END) AS BalanceRest
    FROM
       (   SELECT b.taskID
              ,MAX(b.amount) amount
              ,b.coinCode
              ,b.opCode
           FROM dbo.bbCoinBook b
           WHERE (b.coinCode = @coinCode OR @coinCode IS NULL)
           GROUP BY b.taskID
              ,b.opCode
              ,b.coinCode) bs
    GROUP BY bs.coinCode;

END;

GO

INSERT INTO dbo.transactionType (id, name)
SELECT 11, 'Consolidation'
WHERE NOT EXISTS (SELECT * FROM dbo.transactionType t WHERE t.id=11)

GO

