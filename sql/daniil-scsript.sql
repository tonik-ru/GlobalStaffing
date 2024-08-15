CREATE OR ALTER PROC [dbo].[spSaveBlockchainInfos]
    @jsonData NVARCHAR(MAX)
AS
BEGIN
    -- Example JSON:
    -- [
    --     {"blockchain": "eth", "variant": 1, "lastblock": 100, "oldLastblock": 50},
    --     {"blockchain": "btc", "variant": 2, "lastblock": 200, "oldLastblock": 100}
    -- ]
    
    DECLARE @BlockchainInfoTable TABLE (
        blockchain NVARCHAR(10),
        variant INT,
        lastblock BIGINT,
        oldLastblock BIGINT
    );

    INSERT INTO @BlockchainInfoTable (blockchain, variant, lastblock, oldLastblock)
    SELECT 
        JSON_VALUE(value, '$.blockchain') AS blockchain,
        JSON_VALUE(value, '$.variant') AS variant,
        JSON_VALUE(value, '$.lastblock') AS lastblock,
        JSON_VALUE(value, '$.oldLastblock') AS oldLastblock
    FROM OPENJSON(@jsonData);

    MERGE blockchainInfo AS target
    USING @BlockchainInfoTable AS source
    ON target.blockchain = source.blockchain
       AND ((target.variant IS NULL AND source.variant IS NULL) 
            OR (source.variant IS NOT NULL AND target.variant = source.variant))
    WHEN MATCHED AND target.lastblock = source.oldLastblock THEN
        UPDATE SET target.lastblock = ISNULL(source.lastblock, target.lastblock)
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (blockchain, variant, lastblock)
        VALUES (source.blockchain, source.variant, ISNULL(source.lastblock, 0));

    SELECT * 
    FROM blockchainInfo 
    INNER JOIN @BlockchainInfoTable AS tempTable 
    ON blockchainInfo.blockchain = tempTable.blockchain 
        AND ((blockchainInfo.variant IS NULL AND tempTable.variant IS NULL) 
            OR (tempTable.variant IS NOT NULL AND blockchainInfo.variant = tempTable.variant));
END;
