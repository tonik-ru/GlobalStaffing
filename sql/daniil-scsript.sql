IF COL_LENGTH('nftMining.dbo.poolDeposits', 'minerShare') IS NULL
BEGIN
    ALTER TABLE nftMining.dbo.poolDeposits ADD minerShare DECIMAL(5, 2) NULL;
END

GO

ALTER proc [dbo].[spSavePoolDeposit]
@nftID int,
@poolTypeID int = null,
@createDate datetime = null,
@coinCode nvarchar(10) = null,
@coinAmount decimal(38,18) = null,
@fromAddress nvarchar(100) = null,
@toAddress nvarchar(100) = null,
@txID nvarchar(300),
@confirmations int = null,
@fiatAmount money = null,
@minerShare decimal(5, 2) = null
as
begin

	if exists(select 1 from nftMining..poolDeposits where nftID = @nftID and txId = @txID)
	begin
		update nftMining..poolDeposits set
			confirmations = @confirmations,
			fromAddress = CASE 
				WHEN fromAddress IS NULL OR fromAddress = '' THEN @fromAddress 
				ELSE fromAddress 
			END,
			fiatAmount = isnull(@fiatAmount,fiatAmount)
		where nftID = @nftID and txId = @txID and isnull(confirmations,-2) < isnull(@confirmations,0)

		return 0
	end

	if @poolTypeID is not null and @createDate is not null and @coinCode is not null and @coinAmount is not null and @toAddress is not null
	begin
		declare @dID int

		if @fiatAmount is null
			select @fiatAmount = isnull((select top 1 @coinCode * rate from globalStaffingLookup.dbo.coinRateHistoryHourly with(nolock) where quoteAsset in ('USDC','USDT') and baseAsset = @coinCode and dt < @createDate order by dt desc),0)


		INSERT INTO nftMining.[dbo].[poolDeposits]
				   ([nftID]
				   ,[poolTypeID]
				   ,[createDate]
				   ,[transactionDate] 
				   ,[coinCode]
				   ,[coinAmount]
				   ,[fromAddress]
				   ,[toAddress]
				   ,[txID]
				   ,[confirmations]
				   ,[fiatAmount]
				   ,[minerShare])
		select @nftID,
			@poolTypeID,
			getdate(),
			@createDate,
			@coinCode,
			@coinAmount,
			@fromAddress,
			@toAddress,
			@txID,
			@confirmations,
			@fiatAmount,
            @minerShare

		select @dID = SCOPE_IDENTITY()

		declare @dIDprev int
		declare @dStamp datetime, @dStampPrev datetime, @hours int
		declare @avgHash decimal(15,5)
		declare @kW decimal(15,4), @totalGh decimal(15,4)

		select @dIDprev = max(id) from nftMining.dbo.poolDeposits where nftID = @nftID and coinCode = @coinCode and id < @dID
		
		select @dStamp = DATETIMEFROMPARTS(year(@createDate),month(@createDate),day(@createDate),DATEPART(HOUR, @createDate),0,0,0)
		
		select @dStampPrev = isnull((select DATETIMEFROMPARTS(year(transactionDate),month(transactionDate),day(transactionDate),DATEPART(HOUR, transactionDate),0,0,0)),'1/1/2025')
		from nftMining.dbo.poolDeposits
		where id = @dIDprev 

		select @hours = DATEDIFF (hour, @dStampPrev,@dStamp) --hours between deposits

		select @avgHash = cast(avg(hashrate) as decimal(15,5)) --avg hashrate between deposits
								from nftMining.dbo.nftMiningStats with (nolock)
								where stamp>= @dStampPrev and stamp < @dStamp 
								and hashrate is not null
								and nftID = @nftID 

		select @kW = sum(power), @totalGh = sum(output * 1000) --max spec output
		from customerNftAsset 
		where nftID = @nftID 
		and deleteDate is null

		if @avgHash / @totalGh * 100 > 100 --limit kW usage to the hardware spec if miner over-produced
			select @kW = @kW * round(@avgHash / @totalGh * 100,2) / 100

		if @hours > 0 and @avgHash > 0
			update nftMining.dbo.poolDeposits set 
				avgHashrate = @avgHash,
				kwUsed = @kW  * @hours,
				hrInterval = @hours,
				coinPerG = coinAmount / @avgHash,
				fiatPerG = fiatAmount / @avgHash
			where id = @dID

		return 1
	end

	RAISERROR('Missing required parameters for INSERT operation.', 16, 1)
end
