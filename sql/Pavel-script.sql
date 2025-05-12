create or ALTER proc [dbo].[spSaveBlockInfos]
	@json AS NVARCHAR(MAX)
as

SET NOCOUNT ON

DROP TABLE IF EXISTS #JSON

select network, chain, blockNum, blockHash, blockDate, UpdateAction
INTO #JSON
from OPENJSON(@json)
with (Network nvarchar(20),
	Chain int,
	BlockNum bigint,
	BlockHash nvarchar(128),
	BlockDate datetime2,
	UpdateAction tinyint) j

declare @Network nvarchar(20)
declare @chain int

	select top 1 @Network = Network, @Chain = Chain from #JSON

	DELETE bi
	FROM  blockInfo bi WITH (NOLOCK) join #JSON b
		ON bi.network = b.network and bi.chain = b.chain and bi.blockNum = b.blockNum
	WHERE b.UpdateAction=2


	merge blockInfo bi
	using (select network, chain, blockNum, blockHash, blockDate
		from #JSON 	where UpdateAction=1) b
	on (bi.network = b.network and bi.chain = b.chain and bi.blockNum = b.blockNum)
	when MATCHED and bi.blockHash <> b.blockHash then
		update set blockHash = b.blockHash, blockDate = b.blockDate
	when NOT MATCHED THEN
		insert (network, chain, blockNum, blockHash, blockDate)
		values (b.network, b.chain, b.blockNum, b.blockHash, b.blockDate) ;

SET NOCOUNT OFF

	SELECT [network], [chain], [blockNum], [blockHash], [blockDate]
	FROM blockInfo WITH (NOLOCK) where network=@Network and chain=@Chain;
GO