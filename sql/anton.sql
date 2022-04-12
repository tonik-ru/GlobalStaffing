CREATE OR ALTER PROCEDURE spGetKnownTransactions @txIds AS NVARCHAR(MAX)
AS
BEGIN
    CREATE TABLE #txIds (txId NVARCHAR(128));

	INSERT INTO #txIds (txId)
	SELECT value FROM STRING_SPLIT(@txIds, ',');

    SELECT tx.id, tx.toWallet, tx.txID, tx.toCoinCode AS CoinCode, tx.network, tx.toAmount AS Amount FROM dbo.transactions tx
	WHERE tx.txID IN (SELECT * FROM #txIds)

END;


GO

CREATE OR ALTER PROCEDURE spGetMinStorageBlocks
AS
BEGIN
    SELECT b.blockchain
       ,MIN(storageLastBlock) AS StorageLastBlock
    FROM customer c
        INNER JOIN vCustomerApp app ON c.id = app.customerID
                                       AND app.bbWallet IS NOT NULL
        INNER JOIN customerAccount acc ON acc.customerID = c.id
                                          AND acc.appGroupID = app.groupID
        INNER JOIN customerCoinCode cc ON cc.customerID = c.id
        INNER JOIN walletBlocks b ON b.customerID = c.id
    WHERE ISNULL(c.runBatch, 0) = 0
          AND app.network = b.blockchain
          AND app.deleteDate IS NULL
          AND app.exchangeID IS NULL
    GROUP BY b.blockchain;
END;


GO

