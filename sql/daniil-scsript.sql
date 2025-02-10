USE [gs-prod]
GO
/****** Object:  StoredProcedure [dbo].[spGetNFTHarvestData]    Script Date: 10.02.2025 9:48:38 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
ALTER proc [dbo].[spGetNFTHarvestData]
	@skipPaused as integer=0
as
select n.id,n.harvestData
from customerNft n
where n.harvestData is not null 
and n.id in (select distinct nftID from customerNftAsset where deleteDate is null)
and n.startDate < getdate()
and (@skipPaused = 0 or n.pauseDate is null)

select a.nftid, 
	'coin' = case when a.algorithm = 'Scrypt' then 'LTC' when a.algorithm = 'Kadena' then 'KDA' when a.algorithm = 'Etchash' then 'ZIL' when a.algorithm = 'kHeavyHash' then 'KAS' else 'BTC' end 
from customerNft n inner join customerNftAsset a on n.id = a.nftID 
where n.harvestData is not null 
and a.deleteDate is null
and n.startDate < getdate()
and (@skipPaused = 0 or n.pauseDate is null)
group by  a.nftid, case when a.algorithm = 'Scrypt' then 'LTC' when a.algorithm = 'Kadena' then 'KDA' when a.algorithm = 'Etchash' then 'ZIL' when a.algorithm = 'kHeavyHash' then 'KAS' else 'BTC' end 