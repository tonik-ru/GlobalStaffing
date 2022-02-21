IF NOT EXISTS(SELECT * FROM sys.columns c WHERE c.name='toAmountCoin' AND c.object_id=OBJECT_ID('consolidationTransaction'))
	ALTER TABLE dbo.consolidationTransaction ADD toAmountCoin DECIMAL(36, 18)

GO

ALTER PROCEDURE [dbo].[spGetBBRest] @coinCode AS NVARCHAR(10) = DEFAULT
AS
BEGIN
    --SELECT @coinCode CoinCode
    --   ,SUM(r.amountCoinCt) AS BalanceRest
    --FROM dbo.accountingRegister r
    --    INNER JOIN dbo.accountingPlan p ON r.accountIdCt = p.id
    --                                       AND p.code = '2'
    --    INNER JOIN dbo.coin c ON c.id = r.coinIdCt
    --WHERE c.code = @coinCode;

	SELECT bs.coinCode
       ,SUM(bs.amount * CASE WHEN bs.opCode = 1 THEN 1.0 ELSE -1.0 END) AS BalanceRest
    FROM dbo.bbCoinBook bs
    WHERE (bs.coinCode = @coinCode OR @coinCode IS NULL)
    	AND bs.confirmStatus<>3

    GROUP BY bs.coinCode;
END;


GO

ALTER   PROCEDURE [dbo].[spConfirmConsolidationTransaction] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	IF @ctConfirmStatus = 2 OR @ctConfirmStatus = 3
	BEGIN
		RETURN 0
    END


    SELECT @feeAmountFiat = ISNULL(SUM(-amount), 0)
    FROM dbo.transactionFees
    WHERE transactionID = @transactionID;

    UPDATE ct
    SET ct.confirmStatus = CASE WHEN tx.confirmStatus = 2 THEN 2 ELSE 3 END
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       --,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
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

ALTER PROCEDURE [dbo].[spGetReservePool]
	@customerID int=-1,
	@poolID int = -1,
	@walletID int = -1
AS
	DECLARE @minDate DATETIME
	SET @minDate = DATEADD(HOUR, -24, GETDATE())
	
	IF @poolID > 0
	begin
		select * from customerReserve where id = @poolID 
		SELECT w.*,
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) not in (2) and confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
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
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) not in (2) and confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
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
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) not in (2) and confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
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


ALTER PROCEDURE [dbo].[spSaveConsolidationTransaction] @id INTEGER = 0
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
   ,@transferReason INT = DEFAULT
   ,@confirmStatus INT = DEFAULT
   ,@toAmountCoin decimal(38, 18) = 0
AS


IF @id <= 0
BEGIN
	INSERT INTO dbo.consolidationTransaction (transactionId, reserveId, txid, fromCoinCode, fromWallet, fromWalletId, toCoinCode, toWallet, toWalletId, network, amount, createDate, finishDate, customerReserveRuleId, customerId, feeAmountFiat, confirmDate, transferReason, confirmStatus, toAmountCoin)
    VALUES (@transactionId, @reserveId, @txid, @fromCoinCode, @fromWallet, @fromWalletId, @toCoinCode, @toWallet, @toWalletId, @network, @amount, GETDATE(), NULL, @customerReserveRuleId, @customerId, 0, GETDATE(), @transferReason, @confirmStatus, @toAmountCoin);

    SELECT @id = SCOPE_IDENTITY();
END;
ELSE
BEGIN
    UPDATE dbo.consolidationTransaction
    SET txid = ISNULL(@txid, txid)
       ,finishDate = ISNULL(@finishDate, finishDate)
       ,confirmStatus = ISNULL(@confirmStatus, confirmStatus)
	   ,confirmDate = GETDATE()
    WHERE id = @id;
END;

SELECT @id Id

GO

