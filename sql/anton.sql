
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
	WHERE (ISNULL(t.confirmStatus, 0) <> ISNULL(d.confirmStatus, 0)
	AND (
		(ISNULL(t.confirmStatus, 0) IN (2, 3) OR ISNULL(d.confirmStatus, 0) IN (2, 3))  --confirmStatus changed to/from (2, 3)
		OR t.confirmStatus IS NULL --tx deleted
		OR (ISNULL(t.confirmStatus, 0) = 1 AND ISNULL(d.confirmStatus, 0) = 0) --new inserted in confirmStatus=1
		))
	OR ISNULL(t.fromAmount, 0) <> ISNULL(d.fromAmount, 0)
	OR ISNULL(t.toAmount, 0) <> ISNULL(d.toAmount, 0)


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

