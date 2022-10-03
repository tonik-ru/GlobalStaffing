IF NOT EXISTS (SELECT * FROM sys.tables t WHERE t.name='stateDurationCheckRule')
BEGIN
CREATE TABLE [dbo].[stateDurationCheckRule](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[confirmStatus] [INT] NULL,
	[minExchangeState] [INT] NOT NULL,
	[maxExchangeState] [INT] NOT NULL,
	[tokenId] [INT] NULL,
	[maxStateDurationSeconds] [INT] NOT NULL,
	[isActive] [BIT] NOT NULL,
 CONSTRAINT [PK_stateDurationCheckRule] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[stateDurationCheckRule] ADD  CONSTRAINT [DF_stateDurationCheckRule_maxStateDurationSeconds]  DEFAULT ((0)) FOR [maxStateDurationSeconds]

ALTER TABLE [dbo].[stateDurationCheckRule] ADD  CONSTRAINT [DF_stateDurationCheckRule_isActive]  DEFAULT ((0)) FOR [isActive]
END
GO


CREATE OR ALTER PROCEDURE spGetStateDurationCheckRules
AS
BEGIN
	SET NOCOUNT ON;

	SELECT * FROM dbo.stateDurationCheckRule
END
GO


ALTER proc [dbo].[spGetTransactions]
@customerID int,
@type int,
@fromDt datetime = null,
@toDt datetime = null,
@profileID int = null,
@status int = null,
@invoice int = null,
@scheduleID int = null,
@parentTransactionID int = null,
@exchangeTicketID int = null,
@toWallet nvarchar(50) = null,
@archived bit = null,
@id int = null,
@walletAddress nvarchar(50) = null,
@multiCoin bit = null,
@ids nvarchar(max) = null,
@recCount int = null,
@includeRefunds bit = null
as
	declare @groups table (groupID int)
	if @walletAddress is not null and @customerID > 0
	begin
		if @multiCoin = 1
			insert into @groups select groupID from customerApp where customerid = @customerID and (bankID = @walletAddress or bbWallet = @walletAddress)
		else
			insert into @groups select groupID from customerApp where customerid = @customerID and bankID = @walletAddress
	end
	
	if @recCount is null
		select @recCount = 2000

	declare @apps table (id int primary key, groupID int, bankName nvarchar(50), name nvarchar(100), bankID nvarchar(100),lockedType int)
	if @customerID > 0
		insert @apps 
		select max(id), groupID, bankName, name,bankID,lockedType
		from customerApp
		where customerid = @customerID 
			and deleteDate is null
			and archiveDate is null
			and network != ''
		group by groupID, bankName,name,bankID,lockedType

	declare @idTable table (id int)
	if @ids is not null
		insert @idTable 
		select convert(int, value) from string_split(@ids,',')


	SELECT top (@recCount) 
		'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
						  when t.confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
						  else t.createDate end
	  ,t.customerID 
	  ,t.[id]
      ,t.[scheduleID]
      ,t.[parentTransactionID]
      ,'destinationProfileID' = p.id 
      ,t.[fromWallet]
      ,t.[toWallet]
      ,t.[fromCoinCode]
      ,t.[toCoinCode]
      ,t.[fromAmount]
      ,t.[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
      ,t.[toAmount]
      ,t.[toAmountFiat]
      ,t.[txID]
      ,t.[confirmStatus]
      ,t.[confirmDate]
      ,t.[type]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[notes]
      ,t.[externalPrivateInvoiceID] 
      ,t.[externalPublicInvoiceID] 
	  ,t.[externalSalesInvoiceID]
      ,t.[internalInvoiceID]
	  ,'name' = case when t.type = 2 then 'Service Fee'
					when t.type = 3 then 'Tax Fee'
					when t.type = 6 and t.toWallet = 'burn' then 'Burn'
					when t.type = 10 then 'Fee Escrow'
					when t.type != 9 then p.name 
					when w1.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups))  then 'To'
					when w2.id is not null then 'From'
					else 'unknown'
			    end
	  ,'description' = case when t.type = 2 then ''
							when t.type = 6 and t.toWallet = '' then ''
							when t.type = 10 then 'Replenishment'
							when t.type != 9 then left(p.description,20)
							when w2.id is not null and (@walletAddress is null or t.toGroupID not in (select groupID from @groups)) then isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
							when w1.id is not null then isnull(ca1.name, ltrim(w1.name + ' ' + right(w1.bankID,4)))
							else 'unknown'
					end
	  ,'fromAccountName' = ca1.name
	  ,'toAccountName' = case when t.type = 2 then ''
							when t.type = 10 then 'Replenishment'
							else isnull(ca2.name, ltrim(w2.name + ' ' + right(w2.bankID,4)))
					end
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = app.exchangeID 
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = b.balance 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,'publicInvoiceID' = iPublic.id
	  ,'publicInvoiceStatus' = case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'privateInvoiceID' = iPrivate.id
	  ,'privateInvoiceStatus' = iPrivate.status
	  ,'salesInvoiceID' = iSales.id
	  ,'salesInvoiceStatus' = case when iSales.accountingError != '' then 'error' when iSales.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'subTotal' = case when t.type in (1,8,9) then t.toAmountFiat else iPrivate.subTotal end
	  ,iPrivate.networkFee 
	  ,iPrivate.exchangeFee
	  ,iPrivate.groupNameExists
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,'withdrawBankName' = app.bankName 
	  ,'publicQBcat' = aPu.accountingCategory
	  ,'privateQBcat' = aPr.accountingCategory 
	  ,t.archiveDate 
	  ,'createByName' = u.fname
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  --,'additionalReserve' = reserves.amount 
	  ,'reserveCount' = reserve.ct 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,'activeTransactions' = 0
						/*	is needed for app.ClearGas which is temporary disabled
						case when @status not in (4,8) then 0
									else (select count(1) 
											from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
											where tt.id != t.id
											and tt.confirmStatus not in (2,3)
										)
							  end*/
	  ,'agreement' = aat.name
	  ,'detailID' = d.id
	  ,'detailError' = d.lastError
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = case when dGas.id is null or dGas.status = 2 then 2 else 4 end 
	  ,'feeStatus' = isnull(case when (tFee.id > 0 and tFee.confirmStatus is null) or tFee.confirmStatus in (2,3) then 2 else tFee.confirmStatus end,0)
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,c.themeID
	FROM [dbo].[transactions] t WITH(NOLOCK)
		inner join [destinationProfile] p on p.id = isnull(t.destinationProfileID, (select top 1 id from destinationProfile where customerid = t.customerID and profileType = 1 and locked = 1 and incomingTransfer = 1 and deleteDate is null order by id))--profile is missing for manual escrow replenishment, and should be counted as profileType=Wallet
		inner join customerAddress aPr on aPr.id = p.addressID 
		left join customerApp app on app.id = p.withdrawAppID 
		left join customerAddress aPu on apu.id = p.publicAddressID 
		left join @apps w1 on t.fromGroupID = w1.groupID and t.fromCoinCode = w1.bankName  --and t.fromWallet = @walletAddress 
		left join @apps w2 on t.toGroupID = w2.groupID and (w2.bankName is null or t.toCoinCode = w2.bankName)  --and t.toWallet = @walletAddress 
		left join customerAccount ca1 on w1.groupID = ca1.appGroupID and ca1.deleteDate is null
		left join customerAccount ca2 on w2.groupID = ca2.appGroupID and ca2.deleteDate is null
		left join customerAccountBalance b on t.id = b.transactionID and ( 
			(t.type in (1,8)  and b.accountID = ca2.id)
			or
			(t.type not in (1,8,9) and b.accountID = ca1.id)
			or 
			(t.type = 9 and ca2.id = b.accountID and w1.groupID not in (select groupID from @groups) )
			or 
			(t.type = 9 and ca1.id = b.accountID and w1.groupID in (select groupID from @groups) )
			)
		left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		left join (select i.id, 
					'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
					'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
					i.networkFee,
					i.exchangeFee,
					i.groupNameExists  
				   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
				   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists 
				  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		--left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
		left join (select coinCode, 'ct' = count(*), 'tID' = parentTransactionID from reserveTransactions where confirmStatus != 3 group by parentTransactionID, coinCode) as reserve on t.id = reserve.tID  and t.fromCoinCode = reserve.coinCode 
		left join users u on u.id = t.createBy 
		left join (select transactionID, min(agreementID) 'agreementID' from transactionAgreements group by transactionID)  ta on t.id = ta.transactionID 
		left join agreement ag on ag.id= ta.agreementID 
		left join agreementTrigger aat on aat.id = ag.triggerID 
		left join (select d.transactionID, 'id' = max(d.id)
					from transactionDetails d
					where transactionID > 0
					and (@fromDt is null or d.dt >= @fromDt)
					group by d.transactionID) as detailIDs on t.id = detailIDs.transactionID 
		left join (select d.transactionID, 'id' = max(d.id)
					from transactionDetails d
					where transactionID > 0
					and isGas = 1
					and (@fromDt is null or d.dt >= @fromDt)
					group by d.transactionID) as detailIDs2 on t.id = detailIDs2.transactionID 
		left join transactionDetails d on d.id = detailIDs.id 
		left join transactionDetails dGas on dGas.id = detailIDs2.id 
		left join (select parentTransactionID, id = max(id)
					from transactions
					where parentTransactionID > 0
					and type = 10
					and (@fromDt is null or createDate >= @fromDt)
					group by parentTransactionID) as tFeeIDs on tFeeIDs.parentTransactionID = t.id 
		left join transactions tFee on tFee.id = tFeeIDs.id 
		LEFT JOIN dbo.customer c ON c.id = t.customerID
	where (@customerID = -1 or t.customerid = @customerID) 
		and (@type=-1 or t.[type] = @type)
		and (@type not in (8,10) or t.destinationProfileID >0 or @includeRefunds =1)
		and (@fromDt is null or t.createDate >= @fromDt or (@includeRefunds =1 and t.createDate is null))
		and (@toDt is null or t.createDate <= dateadd(day,1,@toDt))
		and (@profileID is null or t.destinationProfileID = @profileID)
		and (@status is null or (@status <> -1 and t.confirmStatus = @status) or (@status = -1 and t.confirmStatus in(1,4,5,6,7,8,9)))
		and (@scheduleID is null or t.scheduleID = @scheduleID) 
		and (@parentTransactionID is null or t.parentTransactionID = @parentTransactionID)
		and (@exchangeTicketID is null or t.exchangeTicketID = @exchangeTicketID)
		and (@toWallet is null or t.toWallet like @toWallet + '%')
		and (@archived is null or (@archived = 0 and t.archiveDate is null) or (@archived = 1 and t.archiveDate is not null))
		and (@invoice is null 
				or (@invoice=1 and t.[externalPublicInvoiceID] is not null and t.[externalPrivateInvoiceID] is not null and t.[internalInvoiceID] is not null)
				or (@invoice=2 and t.[internalInvoiceID] is not null)
				or (@invoice=3 and t.[externalPublicInvoiceID] is not null )
				or (@invoice=4 and t.[externalPrivateInvoiceID] is not null )
				or (@invoice=5 and t.[internalInvoiceID] is null)
				or (@invoice=6 and t.[externalPublicInvoiceID] is null )
				or (@invoice=7 and t.[externalPrivateInvoiceID] is null )
			)
		and (@id is null or t.id = @id)
		and (@walletAddress is null or t.fromGroupID in (select groupID from @groups) or t.toGroupID in (select groupID from @groups))
		and (@ids is null or t.id in (select id from @idTable))
		and (@walletAddress is null or t.type != 1 or isnull(w2.lockedType,0) !=7 or isnull(t.fromWalletBB,'') != '' )
	order by sortOrder desc

	select d.*, c.fiatCode, c.themeID 
	from transactionDetails d inner join transactions t on t.id = d.transactionID 
		inner join customer c on c.id = t.customerID
	where (@customerID = -1 or t.customerid = @customerID)
		and (@status is null or (@status <> -1 and confirmStatus = @status or (@status = -1 and confirmStatus in(1,4,5,6,7,8,9)) or @id is not null))
		and (@type =-1 or (@type =8 and t.type =8))
		and (@status is not null or t.id = @id)
		and @walletAddress is null
		and @fromDt is null
		and @toDt is null
		and @profileID is null
		and @scheduleID is null
		and @ids is null
		and @exchangeTicketID is null
	order by d.id 
GO

ALTER TRIGGER [dbo].[trTransactionsUpdateBalance]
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
	AND ((ISNULL(t.confirmStatus, 0) IN (2, 3) OR ISNULL(d.confirmStatus, 0) IN (2, 3)) OR t.confirmStatus IS NULL)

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
	
		--if (@extConfirmStatus <> 2 and @confirmStatus = 2) or (@extConfirmStatus <> 3 and @confirmStatus = 3)
		begin
			if @depositWalletID is not null
			begin
				if @depositTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @depositWalletID and transactionid = @id)
					insert into customerAccountBalance (accountID,transactionID,balance)
					select @depositWalletID,@id, @availableBalanceFiatDeposit 
			end
			if @withdrawWalletID is not null
			begin
				if @withdrawTypeID in (1,2) and not exists(select 1 from customerAccountBalance where accountid = @withdrawWalletID and transactionid = @id)
					insert into customerAccountBalance (accountID,transactionID,balance)
					select @withdrawWalletID,@id, @availableBalanceFiatWithdraw 
			end
		end

		if @extConfirmStatus <> 0 AND @extConfirmStatus <> 2 and @confirmStatus = 2
		begin
			if @depositWalletID is not null
			begin
				if @depositTypeID not in (1,2)
					insert into customerAccountBankBalance (accountID,createDate,amountFiat,amountCoin,currency,pending)
					select @depositWalletID, 
							getdate(), 
							@availableBalanceFiatDeposit +  isnull(@toAmountFiat,isnull(@fromAmountFiat,isnull(@extToAmountFiat,0))), 
							@availableBalanceDeposit + isnull(@toAmount,isnull(@fromAmount,isnull(@extToAmountCoin,0))),
							@toCoinCode, 0 			
			end
			if @withdrawWalletID is not null
			begin
				if @withdrawTypeID not in (1,2)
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