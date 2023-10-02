ALTER   PROCEDURE [dbo].[spGetBBRestV3]
    @coinCode AS NVARCHAR(10) = NULL,
	@poolId AS INTEGER = 0
AS
BEGIN

;WITH ct AS
(
	SELECT bt.appID, MAX(bt.id) id FROM dbo.customerWalletBalanceTracking bt 
	GROUP BY bt.appID
),
--latest customerWalletBalanceTracking record per customerApp
wbt AS
(
	SELECT t.* FROM dbo.customerWalletBalanceTracking t
	INNER JOIN ct ON ct.id = t.id
),
--find pendingBalance (outgoing BB) amount that is not reflected in blockchainBalance yet
pb AS
(
	SELECT a.id appId, SUM(td.fromAmount / POWER(CAST(10.0 AS DECIMAL(36,18)), et.decimals)) AS amountPending FROM dbo.vCustomerApp a
	INNER JOIN wbt ON wbt.appID = a.id
	INNER JOIN dbo.etherToken et ON et.coinCode=a.bankName AND et.network=a.network
	INNER JOIN dbo.transactionDetails td ON td.fromWallet=a.bbWallet AND td.fromCoinCode=et.bbCoinCode AND td.blockNumber > wbt.lastBlockNumber -- AND td.status = 2 --exclude this filter, because its not updated!
	INNER JOIN dbo.transactions t ON t.id = td.transactionID
	WHERE t.customerID = a.customerID
	GROUP BY a.id
)
SELECT bankName AS CoinCode, SUM(blockchainBalance) - SUM(d.AmountPending) AS BalanceRest, SUM(d.AmountPending) AS SumPending, poolId 
FROM (SELECT a.bankName, wbt.blockchainBalance, ISNULL(pb.amountPending, 0.0) AS AmountPending, CASE WHEN a.providerId = 1 THEN 2 ELSE c.reserveID END AS poolId  FROM dbo.vCustomerApp a 
INNER JOIN wbt ON wbt.appID = a.id
INNER JOIN dbo.customer c ON c.id=a.customerID
LEFT JOIN pb ON pb.appId=a.id
where a.bbWallet IS NOT NULL) d
WHERE (bankName = @coinCode OR @coinCode IS NULL)
	  AND (poolId = @poolId OR @poolId = 0)
GROUP BY bankName, poolId;


/*
SELECT bankName AS CoinCode, SUM(blockchainBalance) AS BalanceRest, poolId 
FROM ( SELECT a.id,a.bankID,a.bbWallet, a.bankName,t.blockchainBalance, t. dbBalance, t.dbPending, t.isGood, CASE WHEN a.providerId = 1 THEN 2 ELSE 1 END AS poolId 
	   FROM vCustomerApp a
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
*/
END
