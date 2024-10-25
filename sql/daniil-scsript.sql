SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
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
@confirmations int = null
as
begin

	if exists(select 1 from nftMining..poolDeposits where nftID = @nftID and txId = @txID)
	begin
		update nftMining..poolDeposits set
			confirmations = @confirmations,
			fromAddress = CASE 
				WHEN fromAddress IS NULL OR fromAddress = '' THEN @fromAddress 
				ELSE fromAddress 
			END
		where nftID = @nftID and txId = @txID and isnull(confirmations,-2) < isnull(@confirmations,0)

		return 0
	end

	if @poolTypeID is not null and @createDate is not null and @coinCode is not null and @coinAmount is not null and @toAddress is not null
	begin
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
				   ,[confirmations])
		select @nftID,
			@poolTypeID,
			getdate(),
			@createDate,
			@coinCode,
			@coinAmount,
			@fromAddress,
			@toAddress,
			@txID,
			@confirmations 

		return 1
	end

	RAISERROR('Missing required parameters for INSERT operation.', 16, 1)
end
go

create or alter proc spGetPoolDeposit
	@nftID int = null,
	@uncorfirmed bit = 0,
	@fromDate datetime = NULL
as
	SELECT [nftID]
           ,[poolTypeID]
           ,[createDate]
		   ,[transactionDate] 
           ,[coinCode]
           ,[coinAmount]
           ,[fromAddress]
           ,[toAddress]
           ,[txID]
		   ,[confirmations]
	FROM nftMining.[dbo].[poolDeposits]
	WHERE (@nftID IS NULL OR nftID = @nftID)
	  AND (@uncorfirmed = 0 OR isnull(confirmations, 0) = 0)
	  AND (@fromDate IS NULL OR createDate >= @fromDate)
GO