ALTER   PROC [dbo].[spSaveMissedWorkers]
	@nftID as integer,
	@poolURL nvarchar(200) = null,
	@workers nvarchar(max) = null
AS
SET NOCOUNT ON;
	
	IF @workers is null return

	declare @workerTable table (workerName nvarchar(50))
	insert @workerTable 
	select value from string_split(@workers,',')

	-- adding missing workers if it isn't in assets
	insert into customerNftAssetMissing (nftID, poolURL, workerName, createDate)
	select
		@nftID,
		@poolURL,
		wt.workerName,
		getdate()
	from @workerTable as wt
		left join customerNftAsset as cna on cna.internalName like wt.workerName and cna.nftID = @nftID
		left join customerNftAssetMissing as cnam on cnam.workerName like wt.workerName and cnam.nftID = @nftID
	where cna.id is null and cnam.id is null

	-- In case the worker was inactive for 24 hours but was not added to assets and then appears again, reset the deleteDate
	UPDATE customerNftAssetMissing
	SET deleteDate = null
	from @workerTable as wt
		left join customerNftAsset as cna on cna.internalName like wt.workerName and cna.nftID = @nftID
		join customerNftAssetMissing as cnam on cnam.workerName like wt.workerName and cnam.nftID = @nftID
	where cna.id is null and cnam.deleteDate is not null

	-- Set the deleteDate if the worker appears in assets or is missing from the actual @workerTable (which means it is either absent from the pool or has been inactive for 24 hours).
	UPDATE customerNftAssetMissing
	SET deleteDate = getdate()
	FROM customerNftAssetMissing as cnam
		left join customerNftAsset as cna on cna.internalName like cnam.workerName and cna.nftID = @nftID
		left join @workerTable as wt on wt.workerName like cnam.workerName
	WHERE cnam.nftID = @nftID
		AND (cnam.deleteDate is null and (cna.id is not null or wt.workerName is null))
