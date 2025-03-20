ALTER   PROC [dbo].[spSaveMissedWorkers]
    @nftID INT,
    @poolURL NVARCHAR(200) = NULL,
    @workers NVARCHAR(MAX) = NULL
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
		left join customerNftAsset as cna on cna.internalName = wt.workerName and cna.nftID = @nftID
		left join customerNftAssetMissing as cnam on cnam.workerName = wt.workerName and cnam.nftID = @nftID
	where cna.id is null and cnam.id is null

	-- In case the worker was inactive for 24 hours but was not added to assets and then appears again, reset the deleteDate
	UPDATE customerNftAssetMissing
    SET deleteDate = NULL
    FROM customerNftAssetMissing AS cnam
		JOIN @workerTable AS wt ON wt.workerName = cnam.workerName
		LEFT JOIN customerNftAsset AS cna ON cna.internalName = wt.workerName AND cna.nftID = @nftID
    WHERE cnam.nftID = @nftID AND cna.id IS NULL AND cnam.deleteDate IS NOT NULL;

	-- Set the deleteDate if the worker appears in assets or is missing from the actual @workerTable (which means it is either absent from the pool or has been inactive for 24 hours).
	UPDATE customerNftAssetMissing
	SET deleteDate = getdate()
	FROM customerNftAssetMissing as cnam
		left join customerNftAsset as cna on cna.internalName = cnam.workerName and cna.nftID = @nftID
		left join @workerTable as wt on wt.workerName = cnam.workerName
	WHERE cnam.nftID = @nftID
		AND (cnam.deleteDate is null and (cna.id is not null or wt.workerName is null))
