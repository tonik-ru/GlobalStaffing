if not exists(select top 1 1 from sys.tables where name='blockInfo')
	CREATE TABLE dbo.blockInfo(
		network nvarchar(20) NOT NULL,
		chain int NULL,
		blockNum bigint NOT NULL,
		blockHash nvarchar(128) NULL,
		blockDate datetime NOT NULL
		)  ON [PRIMARY]
GO
create or alter proc spGetBlockInfo
AS
	select * from blockInfo
GO
create or alter proc spSaveBlockInfos
	@json AS NVARCHAR(MAX)
as
	merge blockInfo bi
	using (select network, chain, blockNum, blockHash, blockDate
		from OPENJSON(@json)
		with (Network nvarchar(20),
			Chain int,
			BlockNum bigint,
			BlockHash nvarchar(128),
			BlockDate datetime2,
			UpdateAction tinyint) j
		where UpdateAction=1) b
	on (bi.network = b.network and bi.chain = b.chain and bi.blockNum = b.blockNum)
	when MATCHED and bi.blockHash <> b.blockHash then
		update set blockHash = b.blockHash, blockDate = b.blockDate
	when NOT MATCHED THEN
		insert (network, chain, blockNum, blockHash, blockDate)
		values (b.network, b.chain, b.blockNum, b.blockHash, b.blockDate) ;

	merge blockInfo bi
	using (select network, chain, blockNum
		from OPENJSON(@json)
		with (Network nvarchar(20),
			Chain int,
			BlockNum bigint,
			BlockHash nvarchar(128),
			BblockDate datetime2,
			UpdateAction tinyint) j
		where UpdateAction=2) b
	on (bi.network = b.network and bi.chain = b.chain and bi.blockNum = b.blockNum)
	when MATCHED then delete ;

	select * from blockInfo;
GO
create or alter proc spSaveBlockInfo
	@network nvarchar(20),
	@chain int = NULL,
	@blockNum bigint,
	@blockHash nvarchar(128),
	@blockDate datetime
AS
	if exists(select top 1 1 from blockInfo where network=@network and isnull(chain,-1)=isnull(@chain,-1) and blockNum=@blockNum)
		update blockinfo
		set blockHash = @blockHash,
			blockDate = @blockDate
		where network=@network and
			isnull(chain,-1)=isnull(@chain,-1) and
			blockNum=@blockNum;
	else
		insert blockInfo(network,chain,blockNum,blockHash,blockDate)
		select @network,@chain,@blockNum,@blockHash,@blockDate;
	select *
	from blockinfo
	where network=@network and
		isnull(chain,-1)=isnull(@chain,-1) and
		blockNum=@blockNum
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transferEvents') and name = 'blockHash')
	alter table transferEvents ADD blockHash nvarchar(300) null
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactions') and name = 'blockHash')
	alter table transactions ADD blockHash nvarchar(300) null
GO
create or alter proc spSaveTransferEvent
	@id bigint=-1,
	@amount decimal(38,0)=null,
    @blockDate datetime=null,
    @blockNum bigint=null,
	@blockHash nvarchar(300)=null,
    @coinCode nvarchar(20)=null,
    @network nvarchar(10)=null,
    @fromAddress nvarchar(50)=null,
    @gasLimit bigint=null,
    @gasPrice bigint=null,
    @nonce bigint=null,
    @rawTx nvarchar(max)=null,
    @toAddress nvarchar(max)=null,
	@logIndex int=0,
    @txID nvarchar(300),
	@customerID int=null
as
	if @id<=0
	begin
		if not exists(select * from transferEvents where txID=@txID and toAddress=@toAddress and logIndex=@logindex)
		begin
			insert transferEvents(amount,blockDate,blockNum,blockHash, coinCode,network,fromAddress,gasLimit,gasPrice,nonce,rawTx,toAddress,txID,logIndex,customerID)
			select 	@amount,@blockDate,@blockNum,@blockHash,@coinCode,@network,@fromAddress,@gasLimit,@gasPrice,@nonce,@rawTx,@toAddress,@txID,@logIndex,@customerID

			select SCOPE_IDENTITY() id 
		end
		else select id from transferEvents where txID=@txID
	end
	else
	begin
		if @txID is null
		begin
			delete from transferEvents where id=@id
			select @id id
		end
	end
go
create or alter proc spUpdateRolledBackTransactions
	@blockHash nvarchar(300)
as
begin
	if len(@blockHash)=0
	begin
		RAISERROR ('Error: Block hash is empty', 16, 1)
		return -1
	end
	delete from transferEvents where blockHash = @blockHash
	update transactions set confirmStatus = 10 where confirmStatus=2 and type=1 and blockHash=@blockHash
end
GO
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
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @coinCode =  case when app.exchangeID in (3,5) then 'USDC' else '' end
		from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' --bank/exchange
			select @accountID = a.id, @typeID = typeID, @coinCode = isnull(app.bankName,'USDC') 
			from vCustomerApp app with(nolock) inner join customerAccount a with(nolock) on a.appGroupID = app.groupID 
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
			from vCustomerApp app with(nolock) left join customerAccount a with(nolock) on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		if (@coinCode = 'USDC' or @coinCode = '')
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
		
			set @amountFiat = FLOOR(@amountCoin * 100) / 100
		end
		else
		begin
			select @amountCoin =
			(select isnull((select 'amount' = sum(toAmount) from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress  and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode =@coinCode  and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
			-
			(select isnull((select 'amount' = sum(fromAmount) from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))

			select @amountFiat =
			(select isnull((select 'amount' = sum(toAmountFiat) from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress and confirmStatus in (2,3) and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))
			-
			(select isnull((select 'amount' = sum(fromAmountFiat) from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode and (fromAmount >=0 or confirmStatus in (2,3)) ),0))

			set @amountFiat = FLOOR(@amountFiat * 100) / 100
		end

		set @dt = getdate() 

		if @includePending = 1
		begin
			-- from amount pending. don't count if completed/canceled (2,3) or paused(-1) or deducted from fromWallet (8)
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0)),
				@amountCoinPending = sum(isnull(fromAmount,0))	
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8,10) and (confirmStatusBB is null or confirmStatusBB <>2) and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode  

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress  and confirmStatus not in (2,3,10)  and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode 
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
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus not in (2,3,10)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = amountCoin ,
			@dt = createDate  
		from customerAccountBankBalance with(nolock) where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc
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
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and (@includePending=1 and confirmStatus not in (2,3,8,10) or @includePending=2 and confirmStatus not in (-2,-1,2,3,8,10)) and (confirmStatusBB is null or confirmStatusBB <>2) and fromCoinCode = @coinCode 

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions with(nolock) where customerID = @customerID and toWallet = @walletAddress and (@includePending=1 and confirmStatus not in (2,3,10) or @includePending=2 and confirmStatus not in (-2,-1,2,3,10)) and toCoinCode = @coinCode

			if @includePending = 2
			select
				@amountCoin = @amountCoin + 
				 isnull((select sum(isnull(fromAmount,0))
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and confirmStatus =-1 and fromCoinCode = @coinCode),0) 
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

		if @includePending > 0
			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
				@amountCoinPending=sum(isnull(fromAmount,0)) 
			from transactions with(nolock) where customerID = @customerID and fromWallet = @walletAddress and (@includePending=1 and confirmStatus not in (2,3,10) or @includePending=2 and confirmStatus not in (-2,-1,2,3,10)) and fromCoinCode = @coinCode 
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
create or ALTER proc [dbo].[spGetTransactionForProcess]
	@id int = null,
	@type int = null
as
	SET ARITHABORT On

	declare @ids table (id int,themeId int,fiatCode nvarchar(10),customerName nvarchar(100),notificationChatID nvarchar(100), primary key (id))

	if @type is not null
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9) -- exclude negative,0,2,3 and 10
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			and c.inactiveDate is null and c.deleteDate is null
			and t.type = @type 
	else if @id is not null
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID 
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.id = @id
	else
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9)  -- exclude negative,0,2,3 and 10
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			and c.inactiveDate is null and c.deleteDate is null
			and (t.id in (81701,82227) or t.id>90000)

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
	  ,'toAccountID' = 0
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
	  --,'createByName' = u.fname
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  --,'additionalReserve' = reserves.amount 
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
	  --,'agreement' = aat.name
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
		--inner join customerAddress aPr on aPr.id = p.addressID 
		--left join customerApp app on app.id = p.withdrawAppID 
		--left join customerAddress aPu on apu.id = p.publicAddressID 
		--left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		--left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		--left join (select i.id, 
		--			'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
		--			'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
		--			i.networkFee,
		--			i.exchangeFee,
		--			i.groupNameExists  
		--		   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
		--		   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists 
		--		  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		--left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
		--left join users u on u.id = t.createBy 
		--left join (select transactionID, min(agreementID) 'agreementID' from transactionAgreements group by transactionID)  ta on t.id = ta.transactionID 
		--left join agreement ag on ag.id= ta.agreementID 
		--left join agreementTrigger aat on aat.id = ag.triggerID 
	order by sortOrder desc

	select d.*, ids.fiatCode, ids.themeID 
	from transactionDetails d  WITH(READPAST) inner join @ids ids on ids.id = d.transactionID 
	order by d.id 
GO
ALTER proc [dbo].[spInsertIncomingTransaction]
	@id int,
	@customerID int,
	@fromWallet nvarchar(100)=null,
	@toWallet nvarchar(100)=null,
	@coinCode nvarchar(20),
	@network nvarchar(10),
	@amount decimal(38,18),
	@amountFiat money,
	@txID nvarchar(128)=null,
	@confirmStatus int=null,
	@confirmDate datetime=null,
	@createBy int=null,
	@notes nvarchar(max)=null,
	@agreementID int=null,
	@createDate datetime=null,
	@fromWalletBB nvarchar(50)=null,
	@toWalletBB nvarchar(50)=null,
	@txIDBB nvarchar(128)=null,
	@confirmStatusBB int=null,
	@invoiceID int=null,
	@logIndex int=null,
	@blockHash nvarchar(128)=null
AS
	if @id<=0 and @fromWallet = @toWallet 
	begin
		--ignore transactions to itself
		select 0 id, @id oldID
	end
	else if @id<=0 
		and not exists(select top 1 1 from transactions with (FORCESEEK) 
						where customerID = @customerID and 
							((txID =@txid 
								and toWallet=@toWallet 
								and (type != 1 or isnull(logIndex,0)=isnull(@logIndex,0))
							  ) 
							 or 
							 (txIDBB = @txIDBB 
							 and toWalletBB = @toWalletBB )
							  )
							)
		and not exists(select top 1 1 from reserveTransactions where customerID = @customerID and txID = @txID and toWallet = @toWallet )
	begin
		if @createDate is null
			set @createDate = getdate()

		declare @newid int
		declare @profileID int, @incomingName nvarchar(100)
		declare @type int, @toGroupID int

		if isnull(@toWallet,'')='' and @toWalletBB != ''
		begin
			select @toWallet = bankID
			from customerApp 
			where customerID = @customerID 
			and bbWallet = @toWalletBB
			and bankName = @coinCode 
			and deleteDate is null 
			and archiveDate is null
			and network != ''
			if isnull(@toWallet,'')=''
			begin
				select @toWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @toWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end
		if isnull(@fromWallet,'')='' and @fromWalletBB != ''
		begin
			select top 1 @fromWallet = bankID
			from customerApp 
			where (bbWallet = @fromWalletBB or bankID = @fromWalletBB) --credit wallet has bbWallet in bankID
			and bankName = @coinCode 
			and deleteDate is null 
			and (secretKeyID is not null or bbSecretKeyID is not null)
			and archiveDate is null
			and network != ''
			if isnull(@fromWallet,'')=''
			begin
				select @fromWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @fromWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end

		if isnull(@invoiceID,0) = 0 --in case of vendor autoPay, reuse customer receipt as vendor invoice
		begin
			select @invoiceID = externalPrivateInvoiceID 
			from transactions with (FORCESEEK)
			where customerid != @customerID 
			and type = 6
			and txIDBB = @txIDBB 
			if isnull(@invoiceID,0) = 0
				select @invoiceID = externalPrivateInvoiceID 
				from transactions t with (FORCESEEK)
				inner join bbCoinBook b on t.id=b.parentTransactionID 
				where t.customerid != @customerID 
				and t.type = 6
				and b.opTxId = @txIDBB 
		end

		select @profileID=id, @incomingName = name from destinationProfile where customerID= @customerID and profileType = 1 and deleteDate is null and (incomingWallet = isnull(@fromWallet,@fromWalletBB) or (@fromWalletBB != '' and incomingWallet = @fromWalletBB))
		if @profileID is null
		begin
			declare @cAppID int, @nftID int
			select @cAppID = id 
			from customerApp 
			where customerID != @customerID 
			and (
				(bankID = @fromWallet and secretKeyID is not null)
				or 
				(@fromWalletBB != '' and bbWallet = @fromWalletBB and bbSecretKeyID is not null)
				)
			
			if @cAppID is not null
			begin
				declare @addressID int, @cName nvarchar(200)
				select @addressID = addressID from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null

				--check if its nft distribution and not just regular income
				select @nftID = n.id, @cName = left('Distribution (' + cast(n.id as varchar(20)) + ') ' + n.name ,200)
				from customerNft n inner join nftIncome i on n.id = i.tokenId 
					inner join nftIncomeDistribution d on i.id = d.nftIncomeId 
					inner join transactions t on t.id = d.transactionId 
				where t.txIDBB = @txIDBB and t.type != 1 and t.notes like 'NFT income distribution. Id: %'

				if isnull(@nftID ,0) = 0
					select @cName = name from customer where id = (select customerid from customerApp where id = @cAppID)

				insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
				select @customerID,@addressID,1,'income ' + @cName,isnull(@fromWallet,@fromWalletBB),bankName,getdate(),isnull(@fromWallet,@fromWalletBB)
				from customerApp
				where id = @cAppID 

				select @profileID=SCOPE_IDENTITY(), @incomingName = @fromWallet
			end
			else
				select @profileID=id, @incomingName = @fromWallet from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null
		end

		if @agreementID is null 
			select @agreementID = id from agreement where entryWalletTxID = @txID 

		select @type = 1, @toGroupID = groupID
		from customerApp app 
		where app.customerID = @customerID 
			and exchangeID is null 
			and bankID = @toWallet
			and (bankName = @coinCode or isnull(bankName,'')='')
			and deleteDate is null
			and network != ''

		declare @msg nvarchar(max) = 'Incoming Wallet cannot be resolved toWallet: ' + isnull(@toWallet,'') + ' txID: ' + isnull(@txid,'')
		if isnull(@type,0) != 1
			THROW 50000,@msg,1


		insert transactions (
			customerID,
			destinationProfileID,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			network,
			fromAmount,
			fromAmountFiat,
			toAmount,
			toAmountFiat,
			txID,
			confirmStatus,
			confirmDate,
			type,
			createDate,
			createBy,
			notes,
			agreementID,
			toGroupID,
			fromWalletBB,
			toWalletBB,
			txIDBB,
			confirmStatusBB,
			externalPrivateInvoiceID,
			logIndex,
			blockHash
			)
		select @customerID,
			@profileID,
			@fromWallet,
			@toWallet,
			@coinCode,
			@coinCode,
			@network, 
			@amount,
			@amountFiat,
			@amount,
			@amountFiat,
			@txID,
			@confirmStatus,
			@confirmDate,
			@type,
			@createDate,
			@createBy,
			@notes,
			@agreementID,
			@toGroupID,
			@fromWalletBB,
			@toWalletBB,
			@txIDBB,
			@confirmStatusBB,
			@invoiceID,
		   	@logIndex,
			@blockHash

		select @newid = SCOPE_IDENTITY()

		declare @depositWalletID int = null
		--declare @withdrawWalletID int = null
		select @depositWalletID = (select top 1 id from customerAccount where appGroupID = (select top 1 groupID from vCustomerApp where customerID = @customerID and bankID = @toWallet and network != '') and deleteDate is null)
		--select @withdrawWalletID = (select id from customerAccount where appid = (select top 1 id from customerApp where customerID = @customerID and bankID = @fromWallet))
		/*if @depositWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @depositWalletID,@newid, dbo.fAvailableBalanace(@customerID,@toWallet, 0, '') --+ isnull(@amountFiat,0)   
		*/
		/*if @withdrawWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @withdrawWalletID,@newid, dbo.fAvailableBalanace(@customerID,@fromWallet, 0) - isnull(@amountFiat,0) 
		*/

		if exists(select 1 from customerTransferRule where appGroupID = @toGroupID and deleteDate is null and typeID != 4 )
			update customerTransferRule set lastCheckDate=DATEADD(day,-1,getdate()) where appGroupID = @toGroupID and deleteDate is null and typeID != 4

		select @newid id, @id oldID

		select @incomingName 'incomename', t.url
		from  customer c inner join theme t on c.themeID = t.id 
		where c.id = @customerID 

	end
	else
	begin
		select @newid = id  from transactions with (FORCESEEK) where customerID = @customerID and  ((txID =@txid and toWallet=@toWallet) or (txIDBB = @txIDBB and toWalletBB = @toWalletBB ))

		if @newid is not null
			update transactions
			set confirmDate = @confirmDate,
				createBy = isnull(createBy,@createBy),
				notes = isnull(@notes,notes),
				agreementID = isnull(@agreementID,agreementID),
				createDate = isnull(@createDate,createDate),
				fromWalletBB = isnull(@fromWalletBB,fromWalletBB),
				toWalletBB = isnull(@toWalletBB,toWalletBB),
				txIDBB = isnull(@txIDBB,txIDBB),				
				externalPrivateInvoiceID = isnull(@invoiceID,externalPrivateInvoiceID)				
			where id = @newid
		else
			select @newid = parentTransactionID from reserveTransactions where customerid = @customerID and txID = @txID 

		select @newid 'id', @newid 'oldID'
	end
GO