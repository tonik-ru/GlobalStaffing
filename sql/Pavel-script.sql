create or ALTER proc [dbo].[spSaveSpreadBook]
@id int = 0,
@entryType smallint = null,
@transactionID int = NULL,
@coinCode nvarchar(20) = null,
@coinAmount decimal(38, 18) = null,
@fiatAmount money = null,
@exchangeAccountID int = NULL,
@exchangeTaskID int = NULL,
@themeID int =NULL,
@reserveID int=null,
@currentStatus int = NULL,
@bbBookId INT = NULL,
@withdrawTaskId INT = NULL
as
BEGIN
	if @id<=0 and @entryType in(0,1) and not exists(select 1 from spreadBook where transactionID = @transactionID and isnull(exchangeTaskID,0) = isnull(@exchangeTaskID,0))
	begin
		-- new income
		insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID,reserveID)
		select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID,@reserveID 

		select @id = SCOPE_IDENTITY()
	end
	else if @id <=0 and @entryType = 2
	begin
		-- existing withdrawal
		select @id = id from spreadBook where entryType = 2 and exchangeAccountID = @exchangeAccountID and themeID = @themeID and coinCode = @coinCode and currentStatus not in (2,3)

		if isnull(@id,0) <= 0
		begin
			--new withdrawal
			insert into spreadBook (entryType,transactionID,coinCode,coinAmount,fiatAmount,exchangeAccountID,exchangeTaskID,themeID,reserveID,currentStatus,statusDate,bbBookId, withdrawTaskId)
			select @entryType,@transactionID,@coinCode,@coinAmount,@fiatAmount,@exchangeAccountID,@exchangeTaskID,@themeID,@reserveID,@currentStatus,getdate(), @bbBookId, @withdrawTaskId  

			select @id = SCOPE_IDENTITY()
		end
	end
	else if @id > 0
		update spreadBook set
			exchangeTaskID = isnull(@exchangeTaskID,exchangeTaskID),
			currentStatus = isnull(@currentStatus,currentStatus),
			bbBookId = ISNULL(@bbBookId, bbBookId),
			withdrawTaskId = ISNULL(@withdrawTaskId, withdrawTaskId),
			statusDate = case when @currentStatus is not null then getdate() else statusDate end
		where id = @id


	SELECT 'id' = @id 
END
GO
create or ALTER TRIGGER [dbo].[trTransactionsUpdateBalance]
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
	DECLARE @id INT, @customerId INT, @confirmStatus INT, @fromWallet NVARCHAR(100), @toWallet NVARCHAR(100), @fromCoinCode NVARCHAR(20), @toCoinCode NVARCHAR(20), @toAmountFiat MONEY, @fromAmountFiat MONEY, @fromAmount DECIMAL(38, 18), @toAmount DECIMAL(38, 18)
			declare @extfromAmountFiat money, @extToAmountFiat money, @extFromAmountCoin money, @extToAmountCoin money, @extConfirmStatus INT = 0, @rowAction char(6)

	DECLARE cur_trx CURSOR FAST_FORWARD LOCAL READ_ONLY FOR 
	SELECT ISNULL(t.id, d.id), ISNULL(t.customerID, d.customerID), t.confirmStatus, ISNULL(t.fromWallet, d.fromWallet), ISNULL(t.toWallet, d.toWallet), ISNULL(t.fromCoinCode, d.fromCoinCode), ISNULL(t.toCoinCode, d.toCoinCode), t.fromAmount, t.fromAmountFiat, t.toAmount, t.toAmountFiat
		, ISNULL(d.confirmStatus, 0), ISNULL(d.fromAmountFiat, 0), ISNULL(d.toAmountFiat, 0), ISNULL(d.fromAmount, 0), ISNULL(d.toAmount, 0)
		, case when d.id is null then 'insert' when t.id is null then 'delete' else 'update' end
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
		,@extConfirmStatus, @extfromAmountFiat, @extToAmountFiat, @extFromAmountCoin, @extToAmountCoin, @rowAction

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
	
		if (@extConfirmStatus <> 2 and @confirmStatus = 2) or (@extConfirmStatus <> 3 and @confirmStatus = 3) or @rowAction = 'insert'
		begin
			if @depositWalletID is not null
			begin
				if @depositTypeID in (1,2,7) 
					if not exists(select 1 from customerAccountBalance where accountid = @depositWalletID and transactionid = @id)
						insert into customerAccountBalance (accountID,transactionID,balance)
						select @depositWalletID,@id, @availableBalanceFiatDeposit 
					else
						update customerAccountBalance set balance = @availableBalanceFiatDeposit where accountid = @depositWalletID and transactionid = @id
			end
			if @withdrawWalletID is not null
			begin
				if @withdrawTypeID in (1,2,7) 
					if not exists(select 1 from customerAccountBalance where accountid = @withdrawWalletID and transactionid = @id)
						insert into customerAccountBalance (accountID,transactionID,balance)
						select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
					else
						update customerAccountBalance set balance = @availableBalanceFiatWithdraw where accountid = @withdrawWalletID and transactionid = @id
			end
		end

		if (@extConfirmStatus <> 0 AND @extConfirmStatus <> 2 and @confirmStatus = 2) or @rowAction = 'insert'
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

		if (@extConfirmStatus <> 2 and @confirmStatus = 2) and @rowAction = 'update'
		begin
			update spreadBook set entryType =1 where entryType =0 and transactionID = @id
		end

	    FETCH NEXT FROM cur_trx INTO @id, @customerId, @confirmStatus, @fromWallet, @toWallet, @fromCoinCode, @toCoinCode, @fromAmount, @fromAmountFiat, @toAmount, @toAmountFiat
			,@extConfirmStatus, @extfromAmountFiat, @extToAmountFiat, @extFromAmountCoin, @extToAmountCoin, @rowAction
	END
	
	CLOSE cur_trx
	DEALLOCATE cur_trx
END
GO
create or ALTER proc [dbo].[spGetSpreadBook]
AS
BEGIN
	--new income
	select b.coinCode,b.exchangeAccountID,'themeID' = min(b.themeID), 'coinAmount' = sum(b.coinAmount), reserveID
	from spreadBook b inner join etherToken t on 'bb' + b.coinCode = t.coinCode  
	where b.entryType >0
	group by b.coinCode, b.exchangeAccountID, reserveID

	--in progress
	select s.*, b.taskID AS mintTaskId
	from spreadBook s 
	LEFT JOIN dbo.bbCoinBook b ON b.id = s.bbBookId
	where s.entryType = 2 and s.currentStatus not in (2,3)
END
GO

