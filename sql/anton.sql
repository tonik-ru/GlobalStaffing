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

GO

ALTER   TRIGGER [dbo].[trTransactionsUpdateBalance]
   ON  [dbo].[transactions]
   AFTER INSERT,DELETE,UPDATE
AS 
BEGIN
	SET NOCOUNT ON;

    --IF NOT UPDATE(confirmStatus)
	--	RETURN

	declare @depositWalletID int = null, @depositTypeID int = NULL, @depositAppId INT
	DECLARE @withdrawWalletID int = null, @withdrawTypeID int = NULL, @withdrawAppId INT
	DECLARE @availableBalanceDeposit DECIMAL(36,18), @availableBalanceWithdraw DECIMAL(36, 18), @availableBalanceFiatDeposit MONEY, @availableBalanceFiatWithdraw MONEY

	
	/* declare variables */
	DECLARE @id INT, @customerId INT, @confirmStatus INT, @fromWallet NVARCHAR(64), @toWallet NVARCHAR(64), @fromCoinCode NVARCHAR(20), @toCoinCode NVARCHAR(20), @toAmountFiat MONEY, @fromAmountFiat MONEY, @fromAmount DECIMAL(38, 18), @toAmount DECIMAL(38, 18)
			declare @extfromAmountFiat money, @extToAmountFiat money, @extFromAmountCoin money, @extToAmountCoin money, @extConfirmStatus INT = 0

	DECLARE cur_trx CURSOR FAST_FORWARD LOCAL READ_ONLY FOR 
	SELECT ISNULL(t.id, d.id), ISNULL(t.customerID, d.customerID), t.confirmStatus, ISNULL(t.fromWallet, d.fromWallet), ISNULL(t.toWallet, d.toWallet), ISNULL(t.fromCoinCode, d.fromCoinCode), ISNULL(t.toCoinCode, d.toCoinCode), t.fromAmount, t.fromAmountFiat, t.toAmount, t.toAmountFiat
		, ISNULL(d.confirmStatus, 0), ISNULL(d.fromAmountFiat, 0), ISNULL(d.toAmountFiat, 0), ISNULL(d.fromAmount, 0), ISNULL(d.toAmount, 0)
		FROM inserted t
	FULL JOIN deleted d ON t.id = d.id
	WHERE ISNULL(t.confirmStatus, 0) <> ISNULL(d.confirmStatus, 0)
	AND (
		(ISNULL(t.confirmStatus, 0) IN (2, 3) OR ISNULL(d.confirmStatus, 0) IN (2, 3))  --confirmStatus changed to/from (2, 3)
		OR t.confirmStatus IS NULL --tx deleted
		OR (ISNULL(t.confirmStatus, 0) = 1 AND ISNULL(d.confirmStatus, 0) = 0) --new inserted in confirmStatus=1
		)

	OPEN cur_trx
	
	FETCH NEXT FROM cur_trx INTO @id, @customerId, @confirmStatus, @fromWallet, @toWallet, @fromCoinCode, @toCoinCode, @fromAmount, @fromAmountFiat, @toAmount, @toAmountFiat
		,@extConfirmStatus, @extfromAmountFiat, @extToAmountFiat, @extFromAmountCoin, @extToAmountCoin

	WHILE @@FETCH_STATUS = 0
	BEGIN
		SELECT top 1 @depositWalletID = id, @depositTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @toWallet and isnull(bankName,'USDC') = @toCoinCode and deleteDate is null) and deleteDate is null
		SELECT top 1 @withdrawWalletID = id, @withdrawTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @fromWallet and isnull(bankName,'USDC') = @fromCoinCode and deleteDate is null) and deleteDate is null

		IF @depositWalletID = @withdrawWalletID
			SET @withdrawWalletID = null --in case of refund depost and withdrawal wallets are the same, only one record needed 

		SELECT @depositAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @toWallet and isnull(a.bankName,'USDC') = @toCoinCode AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)
		SELECT @withdrawAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @fromWallet and isnull(a.bankName,'USDC') = @fromCoinCode AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)

		IF @depositAppId IS NOT NULL
			SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode,0) b
		IF @withdrawAppId IS NOT NULL
			SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @fromCoinCode,0) b

		IF @depositAppId IS NOT NULL
			EXEC dbo.spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

		IF @withdrawAppId IS NOT NULL
			EXEC dbo.spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw	    
	
		if (@extConfirmStatus <> 2 and @confirmStatus = 2) or (@extConfirmStatus <> 3 and @confirmStatus = 3)
		begin
			if @depositWalletID is not null
			begin
				if @depositTypeID in (1,2,7) and not exists(select 1 from customerAccountBalance where accountid = @depositWalletID and transactionid = @id)
					insert into customerAccountBalance (accountID,transactionID,balance)
					select @depositWalletID,@id, @availableBalanceFiatDeposit 
			end
			if @withdrawWalletID is not null
			begin
				if @withdrawTypeID in (1,2,7) and not exists(select 1 from customerAccountBalance where accountid = @withdrawWalletID and transactionid = @id)
					insert into customerAccountBalance (accountID,transactionID,balance)
					select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
			end
		end

		if @extConfirmStatus <> 0 AND @extConfirmStatus <> 2 and @confirmStatus = 2
		begin
			if @depositWalletID is not null
			begin
				if @depositTypeID not in (1,2,7)
					insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
					select @depositWalletID, 
							getdate(), 
							@availableBalanceFiatDeposit +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), 
							@availableBalanceDeposit + isnull(@toAmount,isnull(@fromAmount,isnull(@extToAmountCoin,0))),
							@toCoinCode, 0 			
			end
			if @withdrawWalletID is not null
			begin
				if @withdrawTypeID not in (1,2,7)
					insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
					select @withdrawWalletID, 
							getdate(), 
							@availableBalanceFiatWithdraw + isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0)),
							@availableBalanceWithdraw + isnull( @fromAmount,isnull(@extfromAmountCoin,0)), 
							@fromCoinCode,0 
			end
		end

	    FETCH NEXT FROM cur_trx INTO @id, @customerId, @confirmStatus, @fromWallet, @toWallet, @fromCoinCode, @toCoinCode, @fromAmount, @fromAmountFiat, @toAmount, @toAmountFiat
			,@extConfirmStatus, @extfromAmountFiat, @extToAmountFiat, @extFromAmountCoin, @extToAmountCoin
	END
	
	CLOSE cur_trx
	DEALLOCATE cur_trx
END
