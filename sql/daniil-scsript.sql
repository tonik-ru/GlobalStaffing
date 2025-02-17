USE [gs-prod]
GO
/****** Object:  StoredProcedure [dbo].[spGetLatestPoolDepositsByPoolsAndCoins]    Script Date: 17.02.2025 10:45:56 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
ALTER   proc [dbo].[spGetLatestPoolDepositsByPoolsAndCoins]
	@jsonReliableCount NVARCHAR(MAX) = null
as
begin
	-- Example JSON:
	-- [
	--     {"coinCode": "eth", "reliableCount": 1},
	--     {"coinCode": "btc", "reliableCount": 2}
	-- ]
	DECLARE @ReliableCountTable TABLE (
        coinCode NVARCHAR(10),
        reliableCount INT
    );

	if @jsonReliableCount is not null
	begin
		INSERT INTO @ReliableCountTable (coinCode, reliableCount)
		SELECT 
			JSON_VALUE(value, '$.coinCode') AS coinCode,
			JSON_VALUE(value, '$.reliableCount') AS reliableCount
		FROM OPENJSON(@jsonReliableCount);
	end

	SELECT 
		p.nftID,
		p.poolTypeID,
		p.coinCode,
		c.transactionDate AS confirmDate,
		c.txID AS confirmTxID,
		u.transactionDate AS notConfirmDate
	FROM 
		(SELECT DISTINCT nftID, poolTypeID, pd.coinCode, r.reliableCount FROM nftMining..poolDeposits as pd
		left join @ReliableCountTable as r on pd.coinCode = r.coinCode) p
	OUTER APPLY 
		(SELECT TOP 1 transactionDate, txID
		FROM nftMining..poolDeposits as p1
		WHERE nftID = p.nftID 
		AND poolTypeID = p.poolTypeID 
		AND p1.coinCode = p.coinCode
		AND confirmations > isnull(p.reliableCount, 0)
		ORDER BY transactionDate DESC) c
	OUTER APPLY 
		(SELECT TOP 1 transactionDate
		FROM nftMining..poolDeposits
		WHERE nftID = p.nftID 
		AND poolTypeID = p.poolTypeID 
		AND coinCode = p.coinCode
		AND (isnull(confirmations, 0) BETWEEN 0 AND isnull(p.reliableCount, 0)) AND transactionDate > dateadd(day,-7,getdate())
		ORDER BY transactionDate DESC) u;
end;