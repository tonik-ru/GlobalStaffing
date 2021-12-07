IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSaveAccountingRegisterBatch')
	DROP PROCEDURE spSaveAccountingRegisterBatch;
GO


CREATE PROCEDURE spSaveAccountingRegisterBatch @json AS NVARCHAR(MAX)
AS
BEGIN
    INSERT INTO dbo.accountingRegister (period, recorderType, recorderId, accountIdDt, accountIdCt, customerIdDt, customerIdCt, amountFiat, coinIdDt, coinIdCt, amountCoinDt, amountCoinCt, comment, walletTypeDt, walletIdDt, walletAddressDt, walletTypeCt, walletIdCt, walletAddressCt, transferReason)
    SELECT GETDATE()
       ,j.RecorderType
       ,j.RecorderId
       ,j.AccountIdDt
       ,j.AccountIdCt
       ,j.CustomerIdDt
       ,j.CustomerIdCt
       ,j.AmountFiat
       ,j.CoinIdDt
       ,j.CoinIdCt
       ,j.AmountCoinDt
       ,j.AmountCoinCt
       ,j.Comment
       ,j.WalletTypeDt
       ,j.WalletIdDt
       ,j.WalletAddressDt
       ,j.WalletTypeCt
       ,j.WalletIdCt
       ,j.WalletAddressCt
       ,j.TransferReason
    FROM
        OPENJSON(@json)
        WITH
           (RecorderType INT
           ,RecorderId INT
           ,AccountIdDt INT
           ,AccountIdCt INT
           ,CustomerIdDt INT
           ,CustomerIdCt INT
           ,AmountFiat MONEY
           ,CoinIdDt INT
           ,CoinIdCt INT
           ,AmountCoinDt DECIMAL(30, 18)
           ,AmountCoinCt DECIMAL(30, 18)
           ,Comment NVARCHAR(256)
           ,WalletTypeDt INT
           ,WalletIdDt INT
           ,WalletAddressDt NVARCHAR(256)
           ,WalletTypeCt INT
           ,WalletIdCt INT
           ,WalletAddressCt NVARCHAR(256)
           ,TransferReason INT) j;

END;

GO

INSERT INTO dbo.etherToken (coinCode, network, contractAddress, decimals, bbContractAddress, bbCoinCode)
SELECT 'TRX', 'TRX', NULL, 6, NULL, NULL
WHERE NOT EXISTS (SELECT * FROM dbo.etherToken WHERE coinCode = 'TRX' AND network='TRX');
GO

INSERT INTO dbo.customerCoinCode (customerID, coinCode, coinName, network)
SELECT 1 -- customerID - int
   ,N'TRX' -- coinCode - nvarchar(50)
   ,N'Tron' -- coinName - nvarchar(50)
   ,N'TRX' -- network - nvarchar(20)
WHERE NOT EXISTS (SELECT * FROM dbo.customerCoinCode ccc WHERE ccc.coinCode = 'TRX');

GO



IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetEtherTokens')
	DROP PROCEDURE spGetEtherTokens;
GO

CREATE PROCEDURE spGetEtherTokens
AS
BEGIN
	SELECT * FROM dbo.etherToken
END

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spConfirmConsolidationTransaction')
	DROP PROCEDURE spConfirmConsolidationTransaction;
GO


CREATE PROCEDURE [dbo].[spConfirmConsolidationTransaction] @id INTEGER
	,@feeAmountFiat MONEY
AS
BEGIN
    DECLARE @confirmStatus INT

    SELECT @confirmStatus = tx.confirmStatus
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

    UPDATE ct
    SET ct.confirmStatus = CASE WHEN tx.confirmStatus = 2 THEN 2 ELSE 3 END
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       ,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = td.gasFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
        INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2
    BEGIN
        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

        INSERT INTO dbo.reservePoolSettlement (reserveId, walletId, customerReserveRuleId, isIncome, date, documentTypeId, documentId, amountCoin, amountFiat, feeAmountFiat, feeAmountCoin)
        SELECT ct.reserveId
           ,ct.toWalletId
           ,ct.customerReserveRuleId
           ,1
           ,GETDATE()
           ,1
           ,@id
           ,tx.toAmount
           ,tx.toAmountFiat
           ,@feeAmountFiat
           ,0
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
        WHERE ct.id = @id;
    END;
END;
GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spFindConsolidationTransactions')
	DROP PROCEDURE spFindConsolidationTransactions;
GO

CREATE PROCEDURE [dbo].[spFindConsolidationTransactions] @id AS INTEGER = NULL
   ,@confirmStatus AS INTEGER = NULL
   ,@transactionId AS INTEGER = NULL
AS
BEGIN
    SELECT *
    FROM dbo.consolidationTransaction tr
    WHERE tr.id = @id
          OR tr.confirmStatus = @confirmStatus
          OR tr.transactionId = @transactionId;
END;


GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetReservePool')
	DROP PROCEDURE spGetReservePool;
GO

CREATE PROCEDURE [dbo].[spGetReservePool]
	@customerID int=-1,
	@poolID int = -1,
	@walletID int = -1
AS
	if @poolID > 0
	begin
		select * from customerReserve where id = @poolID 
		SELECT w.*,
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id and isnull(confirmStatus,0) not in (2) and confirmDate > w.[balanceLastCheck])  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus NOT IN (2, 3) AND ct.confirmDate > w.balanceLastCheck)
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus NOT IN (2, 3) AND ct.confirmDate > w.balanceLastCheck)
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
			  'pendingBalance' = (select ISNULL(sum(amount), 0.0) from reserveTransactions where reserveWalletID = w.id and isnull(confirmStatus,0) not in (2) and confirmDate > w.[balanceLastCheck]) +  (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus NOT IN (2, 3) AND ct.confirmDate > w.balanceLastCheck)
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.confirmStatus NOT IN (2, 3) AND ct.confirmDate > w.balanceLastCheck)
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
			  'pendingBalance' = (select ISNULL(sum(amount), 0.0) from reserveTransactions where reserveWalletID = w.id and isnull(confirmStatus,0) not in (2) and confirmDate > w.[balanceLastCheck]) +  (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus NOT IN (2, 3) AND ct.confirmDate > w.balanceLastCheck)
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus NOT IN (2, 3) AND ct.confirmDate > w.balanceLastCheck)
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


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetEtherTokens')
	DROP PROCEDURE spGetEtherTokens;
GO

CREATE PROCEDURE [dbo].[spGetEtherTokens]
AS
BEGIN
	SELECT * FROM dbo.etherToken
END

GO


IF EXISTS (SELECT * FROM sys.columns c WHERE c.object_id=OBJECT_ID('consolidationTransaction') AND c.name='isDone')
BEGIN

ALTER TABLE [dbo].[consolidationTransaction] DROP CONSTRAINT [DF_consolidationTransaction_isSuccess]
ALTER TABLE [dbo].[consolidationTransaction] DROP CONSTRAINT [DF_consolidationTransaction_isDone]
ALTER TABLE [dbo].[consolidationTransaction] DROP
    COLUMN [isSuccess],
    COLUMN [isDone]

ALTER TABLE [dbo].[consolidationTransaction] ADD
    [confirmStatus] [int] NOT NULL CONSTRAINT [DF_consolidationTransaction_isDone] DEFAULT ((0))

UPDATE [consolidationTransaction] SET ConfirmStatus = 2

END

GO
ALTER TABLE [dbo].[etherToken] ADD
[id] [int] NOT NULL IDENTITY(1, 1)
GO
