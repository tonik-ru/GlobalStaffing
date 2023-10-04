
ALTER PROCEDURE [dbo].[spGetReserveWalletsAwaitingRefresh] @network NVARCHAR(10)
AS
BEGIN
    SET NOCOUNT ON;
	DECLARE @cutoffDate datetime = DATEADD(DAY, -3, GETDATE())
    
	SELECT DISTINCT
           w.*
    FROM dbo.customerReserveWallet w
        INNER JOIN dbo.transactionDetails d
            ON w.coinCode = d.fromCoinCode
               AND
               (
                   w.address = d.fromWallet
                   OR w.address = d.toWallet
               )
    WHERE d.network = @network
          AND d.dt >= @cutoffDate
          AND ISNULL(d.blockNumber, 0) > ISNULL(w.balanceBlock, 0)
	UNION    
	SELECT w.* FROM dbo.customerReserveWallet w
    	LEFT JOIN dbo.reserveTransactions rt
		ON rt.reserveWalletID = w.id AND rt.confirmDate > w.balanceLastCheck AND rt.confirmDate>=@cutoffDate
    WHERE w.network = @network
		AND (rt.confirmDate > w.balanceLastCheck)
END;
