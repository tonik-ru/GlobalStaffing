SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

ALTER PROCEDURE spCreateTransactionForNftIncomeDistribution @nftIncomeDistributionId INT
AS
BEGIN
    DECLARE @customerID INT
       ,@type INT
       ,@destinationProfileID INT
       ,@fromWallet NVARCHAR(50)
       ,@toWallet NVARCHAR(50)
       ,@fromCoinCode NVARCHAR(20)
       ,@toCoinCode NVARCHAR(20)
       ,@network NVARCHAR(10)
       ,@transactionSpeeed TINYINT
       ,@fromAmount DECIMAL(38, 18)
       ,@fromAmountFixed BIT
       ,@confirmStatus INT
       ,@notes NVARCHAR(MAX)
       ,@fromWalletBB NVARCHAR(100)
       ,@toWalletBB NVARCHAR(100);

    SET NOCOUNT ON;

    SELECT TOP 1 @customerID = app.customerID
       ,@type = 9
       ,@destinationProfileID = c.nftDistributionProfileID
       ,@fromWallet = app.bankID
       ,@toWallet = nid.address
       ,@fromCoinCode = t.coinCode
       ,@toCoinCode = t.coinCode
       ,@network = t.network
       ,@transactionSpeeed = 4
       ,@fromAmount = nid.amountCoin
       ,@fromAmountFixed = 1
       ,@confirmStatus = 1
       ,@notes = CONCAT('NFT income distribution. Id: ', nid.id)
       ,@fromWalletBB = app.bbWallet
       ,@toWalletBB = nid.address
    FROM dbo.nftIncome ni
        INNER JOIN dbo.nftIncomeDistribution nid ON nid.nftIncomeId = ni.id
        INNER JOIN dbo.customerNft n ON n.id = ni.tokenId
        INNER JOIN dbo.customerApp app ON app.id = n.depositAppID
        INNER JOIN dbo.etherToken t ON t.id = ni.etherTokenId
        INNER JOIN dbo.config c ON 1 = 1
    WHERE nid.id = @nftIncomeDistributionId
          AND nid.transactionId IS NULL;


    IF @customerID IS NOT NULL
    BEGIN
        BEGIN TRAN;
        EXEC dbo.spSaveTransaction @id = 0
           ,@customerID = @customerID
           ,@type = @type
           ,@destinationProfileID = @destinationProfileID
           ,@fromWallet = @fromWallet
           ,@toWallet = @toWallet
           ,@fromCoinCode = @fromCoinCode
           ,@toCoinCode = @toCoinCode
           ,@network = @network
           ,@transactionSpeeed = @transactionSpeeed
           ,@fromAmount = @fromAmount
           ,@fromAmountFixed = @fromAmountFixed
           ,@confirmStatus = @confirmStatus
           ,@notes = @notes
           ,@fromWalletBB = @fromWalletBB
           ,@toWalletBB = @toWalletBB
           ,@nftIncomeDistributionId = @nftIncomeDistributionId;



        UPDATE dbo.nftIncomeDistribution
        SET status = 20
        WHERE id = @nftIncomeDistributionId;

        COMMIT;
    END;

END;


GO


