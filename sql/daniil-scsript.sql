create or ALTER proc [dbo].[spGetLatestPoolDepositsByPoolsAndCoins]
	@daysBeforeLastTx int = 3
as
begin
	SELECT 
		p1.nftID, 
		p1.poolTypeID, 
		p1.coinCode,
		transactionDate,
		txID,
		confirmations
	FROM nftMining..poolDeposits AS p1
		JOIN (
			SELECT
				nftID, 
				poolTypeID, 
				coinCode, 
				MAX(transactionDate) AS lastTxDate
			FROM nftMining..poolDeposits
			GROUP BY nftID, poolTypeID, coinCode
		) as pt on p1.nftID = pt.nftID and p1.poolTypeID = pt.poolTypeID and p1.coinCode = pt.coinCode
	WHERE transactionDate >= dateadd(day,-@daysBeforeLastTx,pt.lastTxDate)
end;