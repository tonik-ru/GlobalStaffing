ALTER FUNCTION [dbo].[ftAvailableBalanace]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@upToID int = 0,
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
	declare @accountID int, @typeID int, @amountFiat money, @amountCoin decimal(38, 18), @amountCoinPending decimal(38, 18), @amountFiatPending money, @amountFiatTotal money, @interestFiatPending money, @dt datetime, @amountEarned money, @toAmountCoinPending decimal(38, 18)

	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @coinCode =  case when app.exchangeID in (3,5) then 'USDC' else '' end
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select @accountID = a.id, @typeID = typeID, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
		else
			select @accountID = a.id, 
				 @typeID = case when a.typeID = 2 and isnull(secretKeyID,'') = '' and providerId != 1 and isnull(bbSecretKeyID,'') = '' then 5 --readonly wallet = exchange
							when a.typeID = 7 then 2 --internal use = storage
							when a.typeID is not null then a.typeID 
							when app.exchangeID is not null then 5 --if account not available, resolve type
							when app.plaidID is not null then 4 --if account not available, resolve type
							when app.investTypeId is not null then 3 --if account not available, resolve type
							when app.locked is null then 2 --if account not available, resolve type
							else 1 --if account not available, resolve type
						  end
			from vCustomerApp app left join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		if (@coinCode = 'USDC' or @coinCode = '')
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions where customerID = @customerID and fromWallet = @walletAddress and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
		
			set @amountFiat = FLOOR(@amountCoin * 100) / 100
		end
		else
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions where customerID = @customerID and toWallet = @walletAddress  and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode =@coinCode  and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions where customerID = @customerID and fromWallet = @walletAddress  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))

			select @amountFiat =
			(select isnull((select 'amount' = sum(toAmountFiat) from transactions where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
			-
			(select isnull((select 'amount' = sum(fromAmountFiat) from transactions where customerID = @customerID and fromWallet = @walletAddress and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))

			set @amountFiat = FLOOR(@amountFiat * 100) / 100
		end

		set @dt = getdate() 

		if @includePending = 1
		begin
			-- from amount pending. don't count if completed/canceled (2,3) or paused(-1) or deducted from fromWallet (8)
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0)),
				@amountCoinPending = sum(isnull(fromAmount,0))	
			from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8) and (confirmStatusBB is null or confirmStatusBB <>2) and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode  

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions where customerID = @customerID and toWallet = @walletAddress  and confirmStatus not in (2,3)  and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode 
		end
	end
	else if @typeID = 3 --saving interest
	begin
		select @amountCoin = balance,
			 @amountFiat = balance,
			 @interestFiatPending = marketPendingAccrual,
			 @amountFiatTotal = accrued,
			 @amountEarned = accrued
		from customerAccountInvestBalance
		where accountID = @accountID

		select @amountFiatTotal = @amountFiatTotal + sum(case when typeID = 1 then amountFiat else amountFiat * -1 end)
		from investTransaction 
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
			select top 1 @dt=createDate from customerAccountBankBalance where accountID = @accountID order by id desc

			select @amountFiat = sum(amountFiat),
				@amountCoin =sum(amountCoin)
			from customerAccountBankBalance where accountID = @accountID and createDate=@dt
		end
		else
			select top 1 @amountFiat = amountFiat,
				@amountCoin =amountCoin,
				@dt = createDate  
			from customerAccountBankBalance where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc

		if @includePending = 1
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
				@amountCoinPending=sum(isnull(fromAmount,0)) 
			from transactions where customerID = @customerID and fromWallet = @walletAddress and confirmStatus not in (2,3)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = amountCoin ,
			@dt = createDate  
		from customerAccountBankBalance where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc
	end

	insert into @balance select isnull(@amountCoin,0),  isnull(@amountFiat,0), isnull(@amountCoinPending,0), isnull(@amountFiatPending,0), isnull(@amountFiatTotal,0), isnull(@interestFiatPending,0), @dt, isnull(@amountEarned,0), isnull(@toAmountCoinPending,0)

	return 
END
GO

create or ALTER FUNCTION [dbo].[ftAvailableBalanaceV2]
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
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode =  case when app.exchangeID in (3,5) then 'USDC' else '' end
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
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
			from vCustomerApp app left join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		select @amountCoin = balance,
			@amountFiat = FLOOR(balanceFiat * 100) / 100 
		from customerAppBalance 
		where appId = @appID

		set @dt = getdate() 

		if @includePending = 1
		begin
			-- from amount pending. don't count if completed/canceled (2,3) or paused(-1) or deducted from fromWallet (8)

			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0)),
				@amountCoinPending = sum(isnull(fromAmount,0)),
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8) and (confirmStatusBB is null or confirmStatusBB <>2) and fromCoinCode = @coinCode 

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions where customerID = @customerID and toWallet = @walletAddress  and confirmStatus not in (2,3) and toCoinCode = @coinCode
		end
	end
	else if @typeID = 3 --saving interest
	begin
		select @amountCoin = balance,
			 @amountFiat = balance,
			 @interestFiatPending = marketPendingAccrual,
			 @amountFiatTotal = accrued,
			 @amountEarned = accrued
		from customerAccountInvestBalance
		where accountID = @accountID

		select @amountFiatTotal = @amountFiatTotal + sum(case when typeID = 1 then amountFiat else amountFiat * -1 end)
		from investTransaction 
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
			select top 1 @dt=createDate from customerAccountBankBalance where accountID = @accountID order by id desc

			select @amountFiat = sum(amountFiat),
				@amountCoin =sum(amountCoin)
			from customerAccountBankBalance where accountID = @accountID and createDate=@dt
		end
		else
			select top 1 @amountFiat = amountFiat,
				@amountCoin =amountCoin,
				@dt = createDate  
			from customerAccountBankBalance where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc

		if @includePending = 1
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
				@amountCoinPending=sum(isnull(fromAmount,0)) 
			from transactions where customerID = @customerID and fromWallet = @walletAddress and confirmStatus not in (2,3)  and fromCoinCode = @coinCode 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = amountCoin ,
			@dt = createDate  
		from customerAccountBankBalance where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc
	end

	if @coinCode != 'USDC'
		select @amountFiat = isnull((select @amountCoin * rate from coinrate where quoteAsset='USDC' and baseAsset = @coinCode),@amountFiat)

	insert into @balance select isnull(@amountCoin,0),  isnull(@amountFiat,0), isnull(@amountCoinPending,0), isnull(@amountFiatPending,0), isnull(@amountFiatTotal,0), isnull(@interestFiatPending,0), @dt, isnull(@amountEarned,0), isnull(@toAmountCoinPending,0)

	return 
END
GO
