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

GO

ALTER proc [dbo].[spSaveTransaction]
@id int,
@customerID int,
@scheduleID int = null,
@parentTransactionID int = null,
@destinationProfileID int = null,
@fromWallet nvarchar(50) = null,
@toWallet nvarchar(600) = null,
@fromCoinCode nvarchar(20) = null,
@toCoinCode nvarchar(20) = null,
@fromAmount decimal(38,18) = null,
@fromAmountFiat money = null,
@fromAmountFixed bit = null,
@toAmount decimal(38,18) = null,
@toAmountFiat money = null,
@toAmountFixed bit = null,
@txID nvarchar(300) = null,
@confirmStatus int = null,
@confirmDate datetime = null,
@type int = null,
@createDate datetime = null, -- can be in the future
@createBy int,
@notes nvarchar(max) = null,
@externalPrivateInvoiceID int = null,
@externalPublicInvoiceID int = null,
@clonePrivateInvoiceID int = null,
@clonePublicInvoiceID int = null,
@externalSalesInvoiceID int = null,
@internalInvoiceID int = null,
@po nvarchar(100) = null,
@invoice nvarchar(100) = null,
@invoiceDate datetime = null,
@transactionSpeeed tinyint = null,
@exchangeTicketID int = null,
@exchangeState tinyint = null,
@lastError nvarchar(max) = null,
@agreementID int = null,
@timeToComplete bigint = null,
@replenishAmountFiat money = null,
@withdrawAmount money = null,
@withdrawCurrency nvarchar(5) = null,
@withdrawInvoiceID nvarchar(100) = null,
@exchangePauseReason int = null,
@exchangeData nvarchar(max) = null,
@refundTxID nvarchar(300) = null,
@outTxID nvarchar(300) = null,
@archiveDate datetime = null,
@estimateFee money = null,
@fromNetwork nvarchar(10) = null,
@network nvarchar(10) = null,
@reserveProfileID int = null,
@reserveAmount decimal(38,18) = null,
@lostTxID nvarchar(300) = null,
@dangerScore int = null,
@dangerScoreReason nvarchar(100) = null,
@sendTxDate datetime = null,
@fromWalletBB nvarchar(100) = null, 
@toWalletBB nvarchar(100) = null, 
@txIDBB nvarchar(300) = null, 
@confirmStatusBB int = null,

@approveRuleId int = null,
@approveById int = null,
@nftIncomeDistributionId int = null,
@nftIncomeDistributionIdForFee int = null,
@nftIncomeDistributionFeeTypeID int = null
as

--SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED

declare @runningBalanceDeposit money = null, @runningBalanceDepositCoin money = null, @depositWalletID int = null, @depositTypeID int = NULL, @depositAppId INT
declare @runningBalanceWithdraw money = null, @runningBalanceWithdrawCoin money = null, @withdrawWalletID int = null, @withdrawTypeID int = NULL, @withdrawAppId INT
DECLARE @availableBalanceDeposit DECIMAL(36,18), @availableBalanceWithdraw DECIMAL(36, 18), @availableBalanceFiatDeposit MONEY, @availableBalanceFiatWithdraw MONEY

declare @fromGroupID int = null, @toGroupID int = null

--return existing pending-refund record if exists
if @id <= 0 and @type=8 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8)
begin
	select id,txID,fromAmount from transactions where parentTransactionID = @parentTransactionID and confirmStatus = 0 and type = 8
	return
end
--return existing pending-service fee replenishment record if exists
if @id <= 0 and @type=10 and @parentTransactionID is not null and exists(select 1 from transactions where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10)))
begin
	select id,txID,fromAmount from transactions where parentTransactionID = @parentTransactionID and type = 10 and (confirmStatus in (0,4) or (confirmStatus = 2 and DATEDIFF(SECOND,confirmDate,getdate()) < 10))
	return
end
--return existing pending-reserve replenish record if exists
if @id <= 0 and exists(select 1 from transactions t
								inner join customer c on c.id = t.customerID 
								inner join theme th on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end)
begin
	select top 1 t.id,txID,fromAmount from transactions t
								inner join customer c on c.id = t.customerID 
								inner join theme th on th.id = c.themeID 
								where confirmStatus not in (2,3,8) 
								and destinationProfileID = @destinationProfileID 
								and @destinationProfileID = case when @toCoinCode = 'ETH' then th.reserveReplenishProfileIDETH
																 when @toCoinCode = 'USDC' then th.reserveReplenishProfileIDUSDC
																 when @toCoinCode = 'USDT' then th.reserveReplenishProfileIDUSDT
																 when @toCoinCode = 'BTC' then th.reserveReplenishProfileIDBTC
															end
	return
end

if @id > 0 and (@fromWallet is null or @toWallet is null)
	select @fromWallet = isnull(@fromWallet,fromwallet),
		@toWallet = isnull(@towallet,toWallet),
		@fromCoinCode = isnull(@fromCoinCode,fromCoinCode),
		@toCoinCode = isnull(@toCoinCode,toCoinCode)  
	from transactions
	where id = @id
	
if @fromWallet not like 'accID:%'
	select @fromGroupID = groupID from customerApp where customerID = @customerID and bankID = @fromWallet and bankName = @fromCoinCode
else
	select @fromGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@fromWallet,'accID:','') as int)
if @toWallet not like 'accID:%'
	select @toGroupID = groupID from customerApp where customerID = @customerID and bankID = @toWallet and bankName = @toCoinCode
else
	select @toGroupID = appGroupID from customerAccount where customerID = @customerID and id = cast(replace(@toWallet,'accID:','') as int)

	
begin transaction

if isnull(@clonePrivateInvoiceID,0) > 0
begin
	insert into payoutInvoice (customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,createDate) 
	select customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,getdate() 
	from payoutInvoice 
	where id = @clonePrivateInvoiceID

	select @externalPrivateInvoiceID = SCOPE_IDENTITY()

	insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
	select @externalPrivateInvoiceID,description,qty,note,amountFiat 
	from payoutInvoiceItem 
	where invoiceID = @clonePrivateInvoiceID
end

if isnull(@clonePublicInvoiceID,0) > 0
begin
	insert into payoutInvoice (customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,createDate) 
	select customerID,addressID,exchangeFee,networkFee,discount,shipping,tax,getdate() 
	from payoutInvoice 
	where id = @clonePublicInvoiceID

	select @externalPublicInvoiceID = SCOPE_IDENTITY()

	insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
	select @externalPublicInvoiceID,description,qty,note,amountFiat 
	from payoutInvoiceItem 
	where invoiceID = @clonePublicInvoiceID
end

if @toCoinCode is null and @id > 0
	select @toCoinCode = toCoinCode from transactions with (nolock) where id = @id
if @fromCoinCode is null and @id > 0
	select @fromCoinCode = fromCoinCode from transactions with (nolock) where id = @id

select top 1 @depositWalletID = id, @depositTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @toWallet and isnull(bankName,'USDC') = @toCoinCode and deleteDate is null) and deleteDate is null
select top 1 @withdrawWalletID = id, @withdrawTypeID = typeID  from customerAccount with (nolock) where appGroupID = (select top 1 groupID from customerApp where customerID = @customerID and bankID = @fromWallet and isnull(bankName,'USDC') = @fromCoinCode and deleteDate is null) and deleteDate is null

select @depositAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @toWallet and isnull(a.bankName,'USDC') = @toCoinCode AND a.bbWallet IS NOT NULL AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)
select @withdrawAppId = (select top 1 a.id from customerApp a WHERE a.customerID = @customerID and a.bankID = @fromWallet and isnull(a.bankName,'USDC') = @fromCoinCode AND a.bbWallet IS NOT NULL AND ISNULL(a.network, '') <> '' AND a.deleteDate is NULL)

IF @depositWalletID = @withdrawWalletID
	set @withdrawWalletID = null --in case of refund depost and withdrawal wallets are the same, only one record needed 

if @id <= 0
begin
	declare @mes nvarchar(500) 
	if @destinationProfileID is null and @type in  (1,8)
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
	else if  @destinationProfileID is null and @type in (2,3)
	begin
		select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @destinationProfileID is null
			select @destinationProfileID = id from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1
		else if @fromAmountFiat > 500 and exists(select 1 from destinationProfile with (nolock) where id = @destinationProfileID and dateadd(day,1,createDate) > getdate())
		begin
			rollback transaction
			set @mes = 'UVE:Payee was recently added.  Payments may be processed in 24 hours after change took place';
			THROW 50000,@mes,1
		end
	end

	if @fromAmount = -100 and exists(select 1 from transactions where fromGroupID = @fromGroupID and confirmStatus not in (2,3) )
	begin
		rollback transaction
		set @mes = 'UVE:DUST is not allowed while another transaction from selected wallet in progress';
		THROW 50000,@mes,1
	end

	if isnull(@toWallet,'') = '' and not exists(select 1 from destinationProfile where id = @destinationProfileID and withdrawAppID > 0)
	begin
		rollback transaction
		set @mes = 'UVE:WITHDRAW APP was not defined';
		THROW 50000,@mes,1
	end
	/*
	if @depositWalletID is not null
		select @runningBalanceDeposit = amountFiat, @runningBalanceDepositCoin = amountCoin from ftAvailableBalanace(@customerID,@toWallet,0,@toCoinCode)
	if @withdrawWalletID is not null
		select @runningBalanceWithdraw = amountFiat, @runningBalanceWithdrawCoin = amountCoin from ftAvailableBalanace(@customerID,@fromWallet,0,@fromCoinCode)
	*/

	--replace From Wallet in case refund came from tokenService or refund wallet
	if @type = 8 and isnull(@parentTransactionID,0) > 0
		select @fromWallet = left(toWallet,50) from transactions where id = @parentTransactionID 

	-- replace toAmount in case it is -100 in refund transaction
	if @type = 8 and @toAmount < 0 and isnull(@parentTransactionID,0) > 0
		select @toAmount = case when fromAmount>=0 then fromAmount else 1 end from transactions where id = @parentTransactionID 

	--add service and tax fees to the batch
	declare @batchID int = null
/*
	if @type = 2 or @type = 3
	begin
		select @batchID = id from transactionBatch with (nolock) where customerID = @customerID and cast(createDate as date) = cast(getdate() as date) and execDate is null and towallet = @toWallet
		
		if @batchID is null
		begin
			insert into transactionBatch (customerID,createDate,toWallet) select @customerID, getdate(),@toWallet 
			select @batchID = SCOPE_IDENTITY()
		end
	end
*/

	INSERT INTO [dbo].[transactions]
           ([customerID]
           ,[scheduleID]
           ,[parentTransactionID]
           ,[destinationProfileID]
           ,[fromWallet]
           ,[toWallet]
		   ,[fromGroupID] 
		   ,[toGroupID]
           ,[fromCoinCode]
           ,[toCoinCode]
           ,[fromAmount]
           ,[fromAmountFiat]
		   ,[fromAmountFixed]
           ,[toAmount]
           ,[toAmountFiat]
		   ,[toAmountFixed]
           ,[txID]
           ,[confirmStatus]
           ,[confirmDate]
           ,[type]
           ,[createDate]
           ,[createBy]
           ,[notes]
			,externalPrivateInvoiceID
			,externalPublicInvoiceID
			,externalSalesInvoiceID
			,internalInvoiceID
			,po
			,invoice
			,invoiceDate
			,transactionSpeeed 
			,exchangeTicketID
			,exchangeState
			,updateBy
			,updateDate
			,lastError
			,lastErrorDate 
			,agreementID
			,timeToComplete
			,replenishAmountFiat
			,withdrawAmount
			,withdrawCurrency
			,withdrawInvoiceID
			,exchangePauseReason
			,exchangeData
			,refundTxID
			,outTxID
			,estimateFee
			,fromNetwork
			,network
			,reserveProfileID
			,reserveAmount
			,lostTxID
			,sendTxDate
			,fromWalletBB
			,toWalletBB
			,txIDBB
			,confirmStatusBB
			,batchID
			,exchangeStateDate)
	select	@customerID,
			@scheduleID,
			@parentTransactionID,
			@destinationProfileID,
			@fromWallet,
			@toWallet,
			@fromGroupID,
			@toGroupID, 
			@fromCoinCode,
			@toCoinCode,
			@fromAmount,
			@fromAmountFiat,
			@fromAmountFixed,
			@toAmount,
			@toAmountFiat,
			@toAmountFixed,
			@txID,
			@confirmStatus,
			@confirmDate,
			@type,
			isnull(@createDate,getdate()),
			@createBy,
			@notes,
			@externalPrivateInvoiceID,
			@externalPublicInvoiceID,
			@externalSalesInvoiceID,
			@internalInvoiceID,
			@po,
			@invoice,
			@invoiceDate,
			@transactionSpeeed,
			@exchangeTicketID,
			@exchangeState, 
			@createBy,
			getdate(), 
			@lastError,
			case when isnull(@lastError,'') = '' then null else getdate() end,
			@agreementID,
			@timeToComplete,
			@replenishAmountFiat,
			@withdrawAmount,
			@withdrawCurrency,
			@withdrawInvoiceID,
			@exchangePauseReason,
			@exchangeData,
			@refundTxID,
			@outTxID,
			@estimateFee,
			@fromNetwork,
			@network,
			@reserveProfileID,
			@reserveAmount,
			@lostTxID,
			@sendTxDate,
			@fromWalletBB, 
			@toWalletBB, 
			@txIDBB, 
			@confirmStatusBB,
			@batchID,
			GETDATE()
	select @id = SCOPE_IDENTITY()

	insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,transactionID,profileID,details,dangerScore,dangerScoreReason)
	select getdate(), case when @type = 1 then 2 else 1 end, @createBy, @customerID,@id, @destinationProfileID,'',@dangerScore,@dangerScoreReason  

	if @approveRuleId is not null
		insert into transactionsApproval (customerID,transactionID,ruleID,approveBy1aID,approveBy1bID,approveBy1cID,approveBy2aID,approveBy2bID,approveBy2cID,approveBy3ID,approveBy4ID,approveBy5ID)
		select @customerID,@id,@approveRuleId, isnull(@approveById, approveBy1a),approveBy1b,approveBy1c,approveBy2a,approveBy2b,approveBy2c,approveBy3,approveBy4,approveBy5  
		from customerApprovalRule 
		where id = @approveRuleId 
	else if @approveById is not null
		insert into transactionsApproval (customerID,transactionID,approveBy1aID)
		select @customerID,@id, @approveById

	if @nftIncomeDistributionId is not null
        UPDATE dbo.nftIncomeDistribution
        SET status = 20
           ,transactionId = @id
        WHERE id = @nftIncomeDistributionId	

	if @nftIncomeDistributionIdForFee is not null
		insert into nftIncomeDistributionFees (nftID,incomeID,distributionID,createDate,feeTypeID,feeTransactionID)
		select i.tokenId,i.id,d.id,GETDATE(),@nftIncomeDistributionFeeTypeID, @id 
		from nftIncomeDistribution d inner join nftIncome i on i.id = d.nftIncomeId 
		where d.id = @nftIncomeDistributionIdForFee

	--IF @depositAppId IS NOT NULL
	--	SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode) b
	--IF @withdrawAppId IS NOT NULL
	--	SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @toCoinCode) b

	--if @depositWalletID is not null
	--begin
	--	if @depositTypeID in (1,2)
	--		insert into customerAccountBalance (accountID,transactionID,balance)
	--		select @depositWalletID,@id, @availableBalanceFiatDeposit 
	--end
	--if @withdrawWalletID is not null
	--begin
	--	if @withdrawTypeID in (1,2)
	--		insert into customerAccountBalance (accountID,transactionID,balance)
	--		select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
	--END
    
	--IF @depositAppId IS NOT NULL
	--	EXEC spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

	--IF @withdrawAppId IS NOT NULL
	--	EXEC spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw
    
end
else
begin
	declare @extfromAmountFiat money, @extToAmountFiat money, @extfromAmountCoin money, @extToAmountCoin money, @extConfirmStatus int, @extFromWallet nvarchar(200)
	select  @extfromAmountFiat = isnull(fromAmountFiat,0), 
			@extfromAmountCoin = isnull(fromAmount,0),
			@extToAmountFiat = isnull(toAmountFiat,isnull(fromAmountFiat,0)),
			@extToAmountCoin = isnull(toAmount,isnull(toAmount,0)),
			@extConfirmStatus = confirmStatus,
			@type = isnull(type,@type),
			@parentTransactionID = isnull(parentTransactionID,@parentTransactionID)
	from [transactions] where id = @id

	if @extConfirmStatus = 2 and @confirmStatus != 2
	begin
		rollback transaction;
		THROW 50000,'UVE:Completed Transaction cannot be changed',1 
	end
	if @extConfirmStatus != 3 and @confirmStatus = 3 and @type = 6
	begin
		rollback transaction;
		THROW 50000,'UVE:Vendor Forced Transactions cannot be cancelled',1 
	end
	if @confirmStatus > 1 and @fromWallet != @extFromWallet
	begin
		rollback transaction;
		THROW 50000,'UVE:Source Wallet cannot be changed once transaction started processing',1 
	end

	--if @extConfirmStatus <>2 and @confirmStatus =2
	--begin
	--	if @depositWalletID is not null
	--	begin
	--		if @depositTypeID != 1
	--			insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
	--			select @depositWalletID, 
	--					getdate(), 
	--					amountFiat +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), 
	--					amountCoin + isnull(@toAmount,isnull(@fromAmount,isnull(@extToAmountCoin,0))),
	--					@toCoinCode, 0 			
	--			from ftAvailableBalanace(@customerID, @toWallet,@id, @toCoinCode) 
	--	end
	--	if @withdrawWalletID is not null
	--	begin
	--		if @withdrawTypeID != 1
	--			insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
	--			select @withdrawWalletID, 
	--					getdate(), 
	--					amountFiat + isnull( @fromAmountFiat,isnull(@extfromAmountFiat,0)),
	--					amountCoin + isnull( @fromAmount,isnull(@extfromAmountCoin,0)), 
	--					@fromCoinCode,0 
	--			from ftAvailableBalanace(@customerID,@fromWallet,@id, @fromCoinCode)
	--	end
	--end

	if @confirmStatus=2 and @txID is not null --find possible incoming transactions that insterted before status updated
	begin
		declare @extraID int 
		select @extraID = id 
		from transactions
		where txID = @txID 
		and type = 1

		if @extraID is not null
		begin
			declare @dependID int 
			select @dependID = id from transactions where parentTransactionID = @extraID and type = 11 
			if @dependID is not null
			begin
				update transactions set parentTransactionID = @id where id = @dependID 
				update transactions set parentTransactionID = null where id = @extraID
			end

			declare @invoiceIDs table (id int)

			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where id = @extraID and externalPrivateInvoiceID is not null
			insert into @invoiceIDs 
			select internalInvoiceID from transactions where id = @extraID and internalInvoiceID is not null
			insert into @invoiceIDs 
			select externalSalesInvoiceID from transactions where id = @extraID and externalSalesInvoiceID is not null
			insert into @invoiceIDs 
			select externalPrivateInvoiceID from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID and externalPrivateInvoiceID is not null

			update transactionDetails set transactionID = @id where transactionid = @extraID

			delete from customerAccountBalance where transactionid in (select id from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID )
			delete from transactions where confirmStatus = 1 and type in (2,3) and parentTransactionID = @extraID 

			delete from customerAccountBalance where transactionID = @extraID 
			delete from transactions where id = @extraID 

			delete from payoutInvoiceItem where invoiceID in (select id from @invoiceIDs)
			delete from payoutInvoice where id in (select id from @invoiceIDs)
		end
	end
	

	UPDATE [dbo].[transactions]
		SET 
		[scheduleID] = isnull(@scheduleID,[scheduleID])
	  ,[toWallet] = isnull(@toWallet,[toWallet])  -- will change in case of refund
      ,[fromAmountFiat] = isnull(@fromAmountFiat,[fromAmountFiat])
      ,[toAmountFiat] = isnull(@toAmountFiat,[toAmountFiat])
      ,[fromAmount] = case when fromAmount <0 and @confirmStatus =3 then 1 else isnull(@fromAmount,[fromAmount]) end
      ,[toAmount] = isnull(@toAmount,[toAmount])
      ,[txID] = isnull(@txID,[txID])
      ,[confirmStatus] = isnull(@confirmStatus,[confirmStatus])
      ,[confirmDate] = isnull(@confirmDate,[confirmDate])
      ,[notes] = isnull(@notes,[notes])
	  ,externalPrivateInvoiceID = isnull(@externalPrivateInvoiceID,externalPrivateInvoiceID)
	  ,externalPublicInvoiceID = isnull(@externalPublicInvoiceID,externalPublicInvoiceID)
	  ,externalSalesInvoiceID = isnull(@externalSalesInvoiceID,externalSalesInvoiceID)
	  ,internalInvoiceID = isnull(@internalInvoiceID,internalInvoiceID)
	  ,po = isnull(@po,po)
	  ,invoice = isnull(@invoice,invoice)
	  ,invoiceDate = isnull(@invoiceDate,invoiceDate)
	  ,transactionSpeeed = isnull(@transactionSpeeed,transactionSpeeed)
	  ,exchangeTicketID = isnull(@exchangeTicketID,exchangeTicketID)
	  ,exchangeState = isnull(@exchangeState,exchangeState)
	  ,agreementID = isnull(@agreementID,agreementID)
	  ,replenishAmountFiat = isnull(@replenishAmountFiat,replenishAmountFiat)
	  ,withdrawAmount = isnull(@withdrawAmount,withdrawAmount)
	  ,withdrawCurrency = isnull(@withdrawCurrency,withdrawCurrency)
	  ,withdrawInvoiceID = isnull(@withdrawInvoiceID,withdrawInvoiceID)
	  ,exchangePauseReason = isnull(@exchangePauseReason,exchangePauseReason)
	  ,exchangeData = isnull(@exchangeData,exchangeData)
	  ,refundTxID = isnull(@refundTxID,refundTxID)
	  ,outTxID = isnull(@outTxID,outTxID) 
	  ,archiveDate = case when @archiveDate = '1/1/2000' then null else isnull(@archiveDate, archiveDate) end
	  ,reserveProfileID = isnull(@reserveProfileID,reserveProfileID)
	  ,reserveAmount = isnull(@reserveAmount,reserveAmount)
	  ,updateBy = @createBy
	  ,updateDate = getdate() 
	  ,createDate = case when createDate > getdate() and confirmStatus = 1 and @createDate > getdate() then @createDate else createDate end
	  ,lastError = case when @lastError = '' then null 
						when @confirmStatus = 2 or @extConfirmStatus = 2 then @lastError 
						when @confirmStatus != 3 and @extConfirmStatus != 3 and @confirmStatus > @extConfirmStatus then @lastError 
						else isnull(@lastError,lastError) end
      ,lastErrorDate = case when isnull(@lastError,'') = '' then null else getdate() end
	  ,lostTxID = case when @txID is null then isnull(@lostTxID,lostTxID) else null end
	  ,sendTxDate = isnull(@sendTxDate,sendTxDate)
	  ,fromWalletBB = isnull(@fromWalletBB,fromWalletBB)
	  ,toWalletBB = isnull(@toWalletBB,toWalletBB)
	  ,txIDBB = isnull(@txIDBB,txIDBB)
	  ,confirmStatusBB = isnull(@confirmStatusBB,confirmStatusBB)
	  ,exchangeStateDate = CASE WHEN (exchangeState = ISNULL(@exchangeState, exchangeState) OR ( @exchangeState IS NULL AND exchangeState IS NULL )) THEN exchangeStateDate ELSE GETDATE() END
	WHERE id = @id

	--IF @depositAppId IS NOT NULL
	--	SELECT @availableBalanceDeposit = b.amountCoin, @availableBalanceFiatDeposit = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @toWallet, 0, @toCoinCode) b
	--IF @withdrawAppId IS NOT NULL
	--	SELECT @availableBalanceWithdraw = b.amountCoin, @availableBalanceFiatWithdraw = b.amountFiat FROM dbo.ftAvailableBalanace(@customerID, @fromWallet, 0, @toCoinCode) b


	----record running balance
	--if (@extConfirmStatus != 2 and @confirmStatus = 2) or (@extConfirmStatus !=3 and @confirmStatus = 3)
	--begin
	--	if @depositWalletID is not null
	--	begin
	--		if @depositTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @depositWalletID and transactionid = @id)
	--			insert into customerAccountBalance (accountID,transactionID,balance)
	--			select @depositWalletID,@id, @availableBalanceFiatDeposit 
	--	end
	--	if @withdrawWalletID is not null
	--	begin
	--		if @withdrawTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @withdrawWalletID and transactionid = @id)
	--			insert into customerAccountBalance (accountID,transactionID,balance)
	--			select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
	--	end
	--end

	--IF @depositAppId IS NOT NULL AND @extConfirmStatus <> @confirmStatus
	--	EXEC spSaveCustomerAppBalance @appId = @depositAppId, @balance = @availableBalanceDeposit, @balanceFiat = @availableBalanceFiatDeposit

	--IF @withdrawAppId IS NOT NULL AND @extConfirmStatus <> @confirmStatus
	--	EXEC spSaveCustomerAppBalance @appId = @withdrawAppId, @balance = @availableBalanceWithdraw, @balanceFiat = @availableBalanceFiatWithdraw


	--manual funding of fee account
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type = 2 and @parentTransactionID is null
	begin
		INSERT transactionFees(transactionID,customerID,createDate,amount,spent,typeID,txID,transactionAmount,toCoinCode)
		SELECT id
			,customerID
			,getdate()
			,case 
				when fromAmountFiat = 1000 then fromAmountFiat * 1.03 
				when fromAmountFiat = 500 then fromAmountFiat * 1.02
				else fromAmountFiat
			end
			,fromAmountFiat
			,3
			,txID
			,fromAmountFiat 
			,toCoinCode 
		from [transactions]
		where id = @id
	end

	--refund fees for cancelled transaction
	if @extConfirmStatus != 3 and @confirmStatus = 3
	begin
		update transactionFees set amount=0, transactionAmount=0  where transactionID = @id and amount < 0
	end

	--zero out child service fee transaction that might be lost
	if @extConfirmStatus != 3 and @confirmStatus = 3
	begin
		update transactions set fromAmount = 0,toAmount=0, fromAmountFiat=0,toAmountFiat=0,confirmStatus=3, confirmDate=getdate() 
		where type=10 and parentTransactionID = @id and confirmStatus < 2
	end

	--commission payout
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type in (5,6,7) and @parentTransactionID is null
	begin
		declare @themeCommission decimal(18,4),@themeCommissionTo int
			,@friendCommission decimal(18,4),@friendCommissionTo int
			,@profit decimal(18,4)
		
		select @themeCommission = t.profitShareCustomerAmount
			,@themeCommissionTo = t.profitShareCustomerID 
			,@friendCommission = case when c.referredby is not null then t.profitShareFriendAmount else null end
			,@friendCommissionTo = c.referredby 
		from customer c inner join theme t on t.id = c.themeID 
		where c.id = @customerID 

		if @friendCommissionTo = @themeCommissionTo 
			set @friendCommissionTo = null

		if @friendCommissionTo is not null or @themeCommissionTo is not null
			select @profit = sum(amount - spent) * -1 from transactionFees where transactionID = @id and spent < 0
			 
		if @friendCommissionTo is not null and @friendCommission > 0 and @profit > 0
		begin
			insert into commission (createDate,customerID,typeID,transactionID, transactionAmount,transactionCustomerID, status,amount) select getdate()
			,@friendCommissionTo,1,@id,@extfromAmountFiat, @customerID,1,round(@profit * @friendCommission / 100,2)

			set @themeCommission = @themeCommission - @friendCommission
		end
		if @themeCommissionTo is not null and @themeCommission > 0 and @profit > 0
		begin
			insert into commission (createDate,customerID,typeID,transactionID,transactionAmount,transactionCustomerID,status,amount) select getdate()
			,@themeCommissionTo,2,@id,@extfromAmountFiat,@customerID,2,round(@profit * @themeCommission / 100,2)
		end
	end

	
	--create invoice for service fee replenishment (gas station)
	if @extConfirmStatus != 2 and @confirmStatus = 2 and @type=10
	begin
		declare @invoiceAddressID int
		select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =2
		if @invoiceAddressID is null
			select @invoiceAddressID = addressID from destinationProfile with (nolock) where customerID = @customerID  and incomingTransfer =1

		insert into payoutInvoice (customerID,exchangeFee,networkFee,discount,shipping,tax,createDate,addressID ) 
		select @customerID,0,0,0,0,0,getdate(),@invoiceAddressID 

		select @externalPrivateInvoiceID = SCOPE_IDENTITY()

		insert into payoutInvoiceItem (invoiceID,description,qty,note,amountFiat)
		select @externalPrivateInvoiceID,'service fee replenishment',1,'',(select fromAmountFiat from transactions where id = @id) 

		update transactions set externalPrivateInvoiceID = @externalPrivateInvoiceID where id = @id
	end
	
	--adjust fromFiatAmount in case fromAmount was different
	if @fromAmount > 0 and exists(select 1 from transactions where id = @id and fromAmount != fromAmountFiat and fromcoinCode = 'USDC')
	begin
		update payoutInvoiceItem set
			amountFiat = @fromAmount 
		from payoutInvoiceItem i inner join transactions t on t.externalPrivateInvoiceID = i.invoiceID 
															or t.externalPublicInvoiceID = i.invoiceID 
															or t.externalSalesInvoiceID = i.invoiceID 
		where t.id = @id		
		and amountFiat = t.fromAmountFiat 											

		update transactions set fromAmountFiat = @fromAmount where id = @id
	end

	--record system spending when replenishing system gas wallet
	if @extConfirmStatus != 2 and @confirmStatus = 2 and exists(select 1 from transactions where id = @id and notes like 'gas replenish:%')
	begin
		declare @fees money
		select @fees = isnull(
							(select sum(abs(amount)) from transactionFees where transactionid= @id),
							(select sum(isnull(gasFiat,0)) from transactionDetails where transactionID = @id)
							)
		insert into gasReplenishSpending (dt,coinCode,network,parentTransactionID,amountFiat)
		select getdate(), 
			toCoinCode,
			isnull(network,'eth'),
			id,
			(fromamountfiat - toamountfiat + isnull(@fees,0)) / toAmount
		from transactions where id = @id
	end
end

commit transaction

select id, txID, fromAmount 
from transactions 
where id = @id

select d.* 
from transactionDetails d inner join transactions t on t.id = d.transactionID 
where t.id = @id
order by d.id 
