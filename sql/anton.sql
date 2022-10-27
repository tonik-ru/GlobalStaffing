SET QUOTED_IDENTIFIER ON
SET ANSI_NULLS ON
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
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) not in (2) and confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck) AND NOT EXISTS (SELECT * FROM dbo.transactionDetails td WHERE td.transactionID=ct.transactionId AND td.status = 2))
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.toAmountCoin), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
		  FROM [dbo].[customerReserveWallet] w
			inner join customerReserve r on r.id = w.reserveID 
		where r.id = @poolID 
		
		SELECT * FROM dbo.customerReserveRule r WHERE r.reserveId = @poolID --and r.coinCode != 'BTC'
		
		SELECT cr.* FROM dbo.customerReserveRule r 
		INNER JOIN dbo.customerReserveConsolidationRule cr ON cr.customerReserveRuleId = r.id
		WHERE r.reserveId = @poolID --and r.coinCode != 'BTC'
	end
	else if @walletID > 0
	begin
		SELECT w.*,
			  'pendingBalance' = (select ISNULL(SUM(amount), 0.0) from reserveTransactions where reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) not in (2) and confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck) AND NOT EXISTS (SELECT * FROM dbo.transactionDetails td WHERE td.transactionID=ct.transactionId AND td.status = 2))
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.toAmountCoin), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
		  FROM [dbo].[customerReserveWallet] w
		where w.id = @walletID 
	END
	ELSE IF @customerID <=0
	BEGIN
		SELECT r.*,
				'reserveUSDC' = 20000.0,
				'reserveUsedUSDC' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='USDC' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishUSDC' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2 AND destinationProfileID = th.reserveReplenishProfileIDUSDC),0),
				'reserveUSDT' = 500.0,
				'reserveUsedUSDT' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='USDT' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishUSDT' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2  AND destinationProfileID = th.reserveReplenishProfileIDUSDT),0),
				'reserveETH' = 3000.0,
				'reserveUsedETH' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='ETH' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishETH' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2 AND destinationProfileID = th.reserveReplenishProfileIDETH),0),
				'reserveBTC' = 0.0,
				'reserveUsedBTC' = ISNULL((SELECT SUM(amount) FROM transactionFees f INNER JOIN customer c ON c.id = f.customerID WHERE typeID = 2 AND f.toCoinCode='BTC' AND r.id = c.reserveID ),0) * -1,
				'reserveReplenishBTC' = ISNULL((SELECT SUM(toAmountFiat) FROM transactions t INNER JOIN customer c ON c.id = t.customerID WHERE r.id = c.reserveID AND confirmStatus = 2 AND destinationProfileID = th.reserveReplenishProfileIDBTC),0)
		FROM customerReserve r
			inner join (select min(id) 'id', masterCustomerID from theme th group by masterCustomerID) as t on r.masterCustomerID = t.masterCustomerID 
			inner join theme th on th.id = t.id 

		SELECT w.*,
			  'pendingBalance' = (SELECT ISNULL(SUM(amount), 0.0) FROM reserveTransactions WHERE reserveWalletID = w.id AND confirmStatus<>3 AND ( (ISNULL(confirmStatus,0) NOT IN (2) AND confirmDate > @minDate) OR confirmDate > w.balanceLastCheck))  + (SELECT ISNULL(SUM(ct.amount), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.fromWalletId=w.id AND ct.confirmStatus <> 3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck) AND NOT EXISTS (SELECT * FROM dbo.transactionDetails td WHERE td.transactionID=ct.transactionId AND td.status = 2))
			  ,'pendingIncome' = (SELECT ISNULL(SUM(ct.toAmountCoin), 0.0) FROM dbo.consolidationTransaction ct WHERE ct.toWalletId=w.id AND ct.amount > 0 AND ct.confirmStatus<>3 AND ((ct.confirmStatus NOT IN (2) AND ct.confirmDate > @minDate) OR ct.confirmDate>w.balanceLastCheck))
			  ,'replenishCustomerID' = th.masterCustomerID,
			  'replenishProfileID' = case when w.coinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when w.coinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when w.coinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when w.coinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end
		  FROM [dbo].[customerReserveWallet] w
			inner join customerReserve r on r.id = w.reserveID 
			inner join (select min(id) 'id', masterCustomerID from theme th group by masterCustomerID) as t on r.masterCustomerID = t.masterCustomerID 
			inner join theme th on th.id = t.id 
		
		SELECT * FROM dbo.customerReserveRule r --where r.coinCode != 'BTC'
		
		SELECT cr.* FROM dbo.customerReserveRule r 
		INNER JOIN dbo.customerReserveConsolidationRule cr ON cr.customerReserveRuleId = r.id
		--where r.coinCode != 'BTC'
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


CREATE OR ALTER PROCEDURE [dbo].[spFindCustomerApp]
	@bankId NVARCHAR(100),
	@bankName NVARCHAR(50),
	@network NVARCHAR(50)
AS
BEGIN
	SET NOCOUNT ON;

	SELECT a.*, c.themeID FROM dbo.customerApp a
	INNER JOIN dbo.customer c ON c.id = a.customerID
	WHERE a.bankID = @bankId AND a.bankName = @bankName AND a.network = @network
END
