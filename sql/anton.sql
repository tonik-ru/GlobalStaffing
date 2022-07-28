ALTER   PROCEDURE [dbo].[spGetBBRestV2]
    @coinCode AS NVARCHAR(10) = NULL,
	@poolId AS INTEGER = 0
AS
BEGIN

SELECT bankName AS CoinCode, SUM(blockchainBalance) AS BalanceRest, poolId 
FROM ( SELECT a.id,a.bankID,a.bbWallet, a.bankName,t.blockchainBalance, t. dbBalance, t.dbPending, t.isGood, CASE WHEN a.providerId = 1 THEN 2 ELSE 1 END AS poolId 
	   FROM customerApp a
	   INNER JOIN ( SELECT tt.* 
				    FROM customerWalletBalanceTracking tt 
					INNER JOIN ( SELECT MAX(id) maxid, appID 
								 FROM customerWalletBalanceTracking 
								 GROUP BY appid) m 
					ON tt.id=m.maxid) t 
	    ON a.id=t.appID
WHERE bbWallet IS NOT NULL
) d
WHERE (bankName = @coinCode OR @coinCode IS NULL)
	  AND (poolId = @poolId OR @poolId = 0)
GROUP BY bankName, poolId

END
GO

