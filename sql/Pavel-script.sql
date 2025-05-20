create or ALTER proc [dbo].[spSaveBlockInfos]
	@network as nvarchar(20),
	@chain as int,
	@removeOlder as bigint,
	@json AS NVARCHAR(MAX)
as

SET NOCOUNT ON

DROP TABLE IF EXISTS #JSON

select blockNum, blockHash, blockDate, UpdateAction
INTO #JSON
from OPENJSON(@json)
with (n bigint,
	h nvarchar(128),
	d datetime2,
	a tinyint) j

--declare @Network nvarchar(20)
--declare @chain int

	--select top 1 @Network = Network, @Chain = Chain from #JSON

	--DELETE bi
	--FROM  blockInfo bi WITH (NOLOCK) join #JSON b
	--	ON bi.network = @network and bi.chain = @chain and bi.blockNum = b.n
	--WHERE b.a=2

	delete from blockInfo WITH (NOLOCK)
	where network=@network and chain=@chain and blockNum<=@removeOlder

	merge blockInfo bi
	using (select n blockNum, h blockHash, d blockDate
		from #JSON 	where a=1) b
	on (bi.network = @network and bi.chain = @chain and bi.blockNum = b.blockNum)
	when MATCHED and bi.blockHash <> b.blockHash then
		update set blockHash = b.blockHash, blockDate = b.blockDate
	when NOT MATCHED THEN
		insert (network, chain, blockNum, blockHash, blockDate)
		values (@network, @chain, b.blockNum, b.blockHash, b.blockDate) ;

SET NOCOUNT OFF

	SELECT [blockNum], [blockHash], [blockDate]
	FROM blockInfo WITH (NOLOCK) where network=@Network and chain=@Chain;
GO