create or alter proc spGetTransactionsForConsistencyCheck
	@fromDt datetime = null,
	@afterTx int = null
as
	declare @ids table (id int,themeId int,fiatCode nvarchar(10),customerName nvarchar(100),notificationChatID nvarchar(100), primary key (id))
	insert into @ids 
		select distinct t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
	where (@fromDt is null or t.confirmDate >= @fromDt) and
		  (@afterTx is null or t.id>@afterTx) and
		  t.confirmStatus in (2,3)
	-- 0
	SELECT 
      t.[confirmStatus]
      ,t.[type]
	   ,'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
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
      ,t.[confirmDate]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[notes]
      ,t.[externalPrivateInvoiceID] 
      ,t.[externalPublicInvoiceID] 
	  ,t.[externalSalesInvoiceID]
      ,t.[internalInvoiceID]
	  ,'name' = ''
	  ,'description' = ''
	  ,'fromAccountName' = ''
	  ,'fromAccountID' = 0
	  ,'toAccountName' = ''
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = null
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
	  ,t.allowedFiatLoss
	  ,t.allowedRetries
	  ,t.maxAmountOverride
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = null 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,'withdrawBankName' = null
	  ,'publicQBcat' = null
	  ,'privateQBcat' = null
	  ,t.archiveDate 
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,'activeTransactions' = 0
	  ,'detailID' = null
	  ,'detailError' = null
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = null 
	  ,'feeStatus' = null
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,ids.themeID
	  ,ids.notificationChatID
	  ,ids.CustomerName
	  ,t.estimateCoinAmount
	  ,'versionStamp' = convert(bigint,t.versionStamp) 
	FROM [dbo].[transactions] t WITH(READPAST)
		inner join @ids as ids on t.id = ids.id 
		left join [destinationProfile] p WITH(READPAST) on p.id = t.destinationProfileID
	order by sortOrder desc

	-- 1
	select t.* from reserveTransactions t
		inner join @ids as ids on t.parentTransactionID = ids.id

	-- 2
	select t.* from intermediateTransaction t
		inner join @ids as ids on t.parentTransactionID = ids.id

	-- 3
	select * from intermediateProfile where id in (select intermediateProfileID from intermediateTransaction t
													inner join @ids as ids on t.parentTransactionID = ids.id)

	-- 4
	select t.* from investTransaction t
		inner join @ids as ids on t.parentTransactionID = ids.id

	-- 5
	select b.* from bbCoinBook b
		inner join @ids as ids on b.parentTransactionID = ids.id

	-- 6
	select d.*, ids.fiatCode, ids.themeID 
	from transactionDetails d  WITH(READPAST) inner join @ids ids on ids.id = d.transactionID 
	order by d.id 

	-- 7
	select * from transactionFees f
		inner join @ids as ids on f.transactionID = ids.id

	-- 8
	select * from transactionFeeDetails d
		inner join @ids as ids on d.transactionID = ids.id

	-- 9
	select b.* from spreadBook b
		inner join @ids as ids on b.transactionID = ids.id 
go
create or ALTER   FUNCTION [dbo].[ftAvailableBalanaceV2]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@coinCode nvarchar(10) = '',
	@includePending int = 0
)
RETURNS @balance TABLE (
        amountCoin decimal(38, 18),
        amountFiat money,
		amountCoinPending decimal(38, 18),
		amountFiatPending money,
		amountFiatTotal money,
		interestFiatPending money,
		dt datetime,
		amountEarned money,
		toAmountCoinPending decimal(38, 18)
    )
AS
BEGIN
	declare @accountID int, @typeID int, @appID int, @amountFiat money, @amountCoin decimal(38, 18), @amountCoinPending decimal(38, 18), @amountFiatPending money, @amountFiatTotal money, @interestFiatPending money, @dt datetime, @amountEarned money, @toAmountCoinPending decimal(38, 18)

	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = ''
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode =  case when app.exchangeID in (3,5) then 'USDC' else '' end
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app with(nolock) inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
		else
			select @accountID = a.id, @appID = app.id, 
				 @typeID = case when a.typeID = 2 and isnull(secretKeyID,'') = '' and providerId != 1 and isnull(bbSecretKeyID,'') = '' then 5 --readonly wallet = exchange
							when a.typeID = 7 then 2 --internal use = storage
							when a.typeID is not null then a.typeID 
							when app.exchangeID is not null then 5 --if account not available, resolve type
							when app.plaidID is not null then 4 --if account not available, resolve type
							when app.investTypeId is not null then 3 --if account not available, resolve type
							when app.locked is null then 2 --if account not available, resolve type
							else 1 --if account not available, resolve type
						  end
			from vCustomerApp app with(nolock) left join customerAccount a with(nolock) on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		select @amountCoin = balance,
			@amountFiat = FLOOR(balanceFiat * 100) / 100 
		from customerAppBalance with(nolock) 
		where appId = @appID

		set @dt = getdate() 

		if @includePending > 0
		begin
			-- from amount pending. don't count if completed/canceled (2,3) or paused(-1) or deducted from fromWallet (8)

			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0)),
				@amountCoinPending = sum(isnull(fromAmount,0)),
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and (@includePending=1 and confirmStatus not in (2,3,8) or @includePending=2 and confirmStatus not in (-2,-1,2,3,8) ) and (confirmStatusBB is null or confirmStatusBB <>2) and fromCoinCode = @coinCode 

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress  and confirmStatus not in (2,3) and toCoinCode = @coinCode
		end
	end
	else if @typeID = 3 --saving interest
	begin
		select @amountCoin = balance,
			 @amountFiat = balance,
			 @interestFiatPending = marketPendingAccrual,
			 @amountFiatTotal = accrued,
			 @amountEarned = accrued
		from customerAccountInvestBalance with(nolock)
		where accountID = @accountID

		select @amountFiatTotal = @amountFiatTotal + sum(case when typeID = 1 then amountFiat else amountFiat * -1 end)
		from investTransaction with(nolock) 
		where accountID = @accountID 
		and confirmStatus in (2,4)

		select @amountFiatPending = 0,--sum(isnull(estimateFee,0)) from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
			@amountCoinPending=0

		set @dt = getdate() 
	end
	else if @typeID = 5 --exchange/bank app
	begin
		if @coinCode = ''
		begin
			select top 1 @dt=createDate from customerAccountBankBalance with(nolock) where accountID = @accountID order by id desc

			select @amountFiat = sum(amountFiat),
				@amountCoin =sum(amountCoin)
			from customerAccountBankBalance with(nolock) where accountID = @accountID and createDate=@dt
		end
		else
			select top 1 @amountFiat = amountFiat,
				@amountCoin =amountCoin,
				@dt = createDate  
			from customerAccountBankBalance with(nolock) where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc

		if @includePending = 1
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
				@amountCoinPending=sum(isnull(fromAmount,0)) 
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus not in (2,3)  and fromCoinCode = @coinCode 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = amountCoin ,
			@dt = createDate  
		from customerAccountBankBalance with(nolock) where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc
	end

	if @coinCode != 'USDC'
		select @amountFiat = isnull((select @amountCoin * rate from coinrate with(nolock) where quoteAsset='USDC' and baseAsset = @coinCode),@amountFiat)

	insert into @balance select isnull(@amountCoin,0),  isnull(@amountFiat,0), isnull(@amountCoinPending,0), isnull(@amountFiatPending,0), isnull(@amountFiatTotal,0), isnull(@interestFiatPending,0), @dt, isnull(@amountEarned,0), isnull(@toAmountCoinPending,0)

	return 
END
GO
create or ALTER   proc [dbo].[spGetAppBalanceForCheck]
	@appGroupID int=0
as

declare @tCheck table(id int, customerID int, groupID int, bankID nvarchar(200),  doGoodnessCheck int, coinCode nvarchar(100), network nvarchar(20), bbWallet nvarchar(200), bbCoinCode nvarchar(100), lastTxID int)

insert into @tCheck(id,customerID,groupID,bankID,doGoodnessCheck,coinCode,network,bbWallet,bbCoinCode,lastTxID)
select a.id, a.customerID, a.groupID, a.bankID, isnull(t.doGoodnessCheck,1) doGoodnessCheck, a.bankName, a.network, a.bbWallet, tok.bbCoinCode
	,case when tF.lastTxID > tT.lastTxID then tF.lastTxID when tF.lastTxID < tT.lastTxID then tT.lastTxID end 
	from customerApp a with (nolock)
	inner join customer c with(nolock) on a.customerID =c.id and c.deleteDate is null
	left join etherToken tok on a.bankName = tok.coinCode and a.network=tok.network and isnull(a.bbWallet,'') !=''
	left outer join (
		select groupID, 0 doGoodnessCheck from
			(select fromGroupID groupID, count(*) cnt from transactions with(nolock)
			where
				(type in (5,6) and confirmStatus in (4,5,6,7,9))
				or (type in (9) and confirmStatus in (4,5,6,7,8,9))
			group by fromGroupID 
			union all
			select toGroupID groupID, count(*) cnt from transactions with(nolock)
			where
				(type in (5,6) and confirmStatus in (4,5,6,7,9))
				or (type in (9) and confirmStatus in (4,5,6,7,8,9))
			group by toGroupID ) tt where groupID is not null group by groupID 
		) t on a.groupID =t.groupID 
	left join (SELECT fromGroupID, isnull(max(id),0) lastTxID FROM transactions with (nolock) group by fromGroupID) as tF on tF.fromGroupID = a.groupID 
	left join (SELECT toGroupID, isnull(max(id),0) lastTxID FROM transactions with (nolock) group by toGroupID) as tT on tT.toGroupID = a.groupID 
where (@appGroupID=0 or @appGroupID=a.groupID)
	and a.deleteDate is null
	and a.archiveDate is null
	and apiKey is null
	and plaidID is null
	and (secretKeyID is not null or bbWallet is not null)
	and investTypeID is null
	and bankName != ''
	and a.network != ''
	and exchangeID is null
	and cardExternalID is null

select app.id appID,
    max(app.customerID) customerID,
	app.bankID,
	app.coinCode,
	app.network,
	app.bbWallet,
	app.bbCoinCode,
	'proceed'= min(doGoodnessCheck),
	'amountCoin' = sum(amountCoin),
	'amountCoinPending' = sum(amountCoinPending),
	'toAmountCoinPending' = sum(toAmountCoinPending)
	,max(lastTxID) lastTxID
from @tCheck app
cross apply dbo.ftAvailableBalanaceV2(app.customerID,app.bankID,app.coinCode,2) b
group by app.id, app.bankID,app.coinCode,app.network,app.bbWallet,app.bbCoinCode
GO
