ALTER FUNCTION [dbo].[ftAvailableBalanace]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@upToID int = 0,
	@coinCode nvarchar(10) = ''
)
RETURNS @balance TABLE (
        amountCoin decimal(38, 18),
        amountFiat money,
		amountCoinPending decimal(38, 18),
		amountFiatPending money,
		amountFiatTotal money,
		interestFiatPending money,
		dt datetime,
		amountEarned money
    )
AS
BEGIN
	declare @accountID int, @typeID int, @amountFiat money, @amountCoin decimal(38, 18), @amountCoinPending decimal(38, 18), @amountFiatPending money, @amountFiatTotal money, @interestFiatPending money, @dt datetime, @amountEarned money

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
		if @coinCode = '' or @typeID in(4,5)  --bank/exchange
			select @accountID = a.id, @typeID = typeID, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
		else
			select @accountID = a.id, @typeID = case when isnull(secretKeyID,'') = '' then 5 else  typeID end
			from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		if (@coinCode = 'USDC' or @coinCode = '')
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3,8) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions where customerID = @customerID and fromWallet = @walletAddress and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode),0))
		
			set @amountFiat = FLOOR(@amountCoin * 100) / 100
		end
		else
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions where customerID = @customerID and toWallet = @walletAddress  and confirmStatus in (2,3,8) and (@uptoID = 0 or id < @upToID) and toCoinCode =@coinCode ),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions where customerID = @customerID and fromWallet = @walletAddress  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode),0))

			select @amountFiat =
			(select isnull((select 'amount' = sum(toAmountFiat) from transactions where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3,8) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode),0))
			-
			(select isnull((select 'amount' = sum(fromAmountFiat) from transactions where customerID = @customerID and fromWallet = @walletAddress and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode),0))

			set @amountFiat = FLOOR(@amountFiat * 100) / 100
		end

		set @dt = getdate() 

		select 
			@amountFiatPending = sum(isnull(fromAmountFiat,0)),
			@amountCoinPending = sum(isnull(fromAmount,0)) 
		from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,7,8)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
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

		select 
			@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
			@amountCoinPending=sum(isnull(fromAmount,0)) 
		from transactions where customerID = @customerID and fromWallet = @walletAddress and confirmStatus in (-1,1,4,5,6)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = 0,
			@dt = createDate  
		from customerAccountBankBalance where accountID = @accountID and currency = @coinCode order by id desc
	end

	insert into @balance select isnull(@amountCoin,0),  isnull(@amountFiat,0), isnull(@amountCoinPending,0), isnull(@amountFiatPending,0), isnull(@amountFiatTotal,0), isnull(@interestFiatPending,0), @dt, isnull(@amountEarned,0)

	return 
END
GO
ALTER proc [dbo].[spGetAvailable]
@customerID int,
@walletAddress nvarchar(500),
@coinCode nvarchar(50) = ''
as


select 'availableFiat' = avail.amountFiat,
	'availableCoin' = avail.amountCoin,
	'waitingTransaction' =  avail.amountFiatPending,
	'amountFiatTotal' = avail.amountFiatTotal,
	'interestFiatPending' = avail.interestFiatPending,
	'dt' = avail.dt,
	'amountEarned' = avail.amountEarned
from dbo.ftAvailableBalanace(@customerID, @walletAddress, 0, @coinCode) as avail
GO
