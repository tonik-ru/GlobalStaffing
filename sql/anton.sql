ALTER TABLE [dbo].[nftIncome] ADD CONSTRAINT [FK_nftIncome_customerNft] FOREIGN KEY ([tokenId]) REFERENCES [dbo].[customerNft] ([id])
GO

ALTER TABLE [dbo].[nftIncomeDistribution] ADD
[transactionId] [int] NULL
GO

CREATE OR ALTER PROCEDURE spCreateTransactionForNftIncomeDistribution @nftIncomeDistributionId INT
AS
BEGIN
    DECLARE @transactionId INT;

    SET NOCOUNT ON;

    BEGIN TRAN;

    INSERT INTO dbo.transactions (customerID, type, destinationProfileID, fromWallet, toWallet, fromCoinCode, toCoinCode, network, transactionSpeeed, fromAmount, fromAmountFixed, confirmStatus, notes)
    SELECT TOP 1 app.customerID
       ,9
       ,c.nftDistributionProfileID
       ,app.bbWallet
       ,nid.address
       ,t.coinCode
       ,t.coinCode
       ,t.network
       ,4
       ,nid.amountCoin
       ,1
       ,1
       ,CONCAT('NFT income distribution. Id: ', ni.id)
    FROM dbo.nftIncome ni
        INNER JOIN dbo.nftIncomeDistribution nid ON nid.nftIncomeId = ni.id
        INNER JOIN dbo.customerNft n ON n.id = ni.tokenId
        INNER JOIN dbo.customerApp app ON app.id = n.depositAppID
        INNER JOIN dbo.etherToken t ON t.id = ni.etherTokenId
        INNER JOIN dbo.config c ON 1 = 1
    WHERE nid.id = @nftIncomeDistributionId
          AND nid.transactionId IS NULL;

    SET @transactionId = SCOPE_IDENTITY();

    IF @transactionId IS NOT NULL
    BEGIN
        UPDATE dbo.nftIncomeDistribution
        SET status = 20
           ,transactionId = @transactionId
        WHERE id = @nftIncomeDistributionId;
    END;

    COMMIT;

END;
GO


