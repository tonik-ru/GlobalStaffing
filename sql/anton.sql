ALTER PROCEDURE [dbo].[spCreateTransactionForNftIncomeDistribution] @nftIncomeDistributionId INT
AS

BEGIN
    DECLARE @customerID INT
       ,@type INT
       ,@destinationProfileID INT
       ,@fromWallet NVARCHAR(100)
       ,@toWallet NVARCHAR(100)
       ,@fromCoinCode NVARCHAR(20)
       ,@toCoinCode NVARCHAR(20)
       ,@network NVARCHAR(10)
	   ,@fromNetwork nvarchar(10)
       ,@transactionSpeeed TINYINT
       ,@fromAmount DECIMAL(38, 18)
       ,@fromAmountFixed BIT
       ,@confirmStatus INT
       ,@notes NVARCHAR(MAX)
       ,@fromWalletBB NVARCHAR(100)
       ,@toWalletBB NVARCHAR(100)
	   ,@isDirectDeposit INT
	   ,@incomeTransactionId INT;

    SET NOCOUNT ON;

	BEGIN TRAN;

    SELECT TOP 1 @customerID = appFrom.customerID
       ,@type = 6
       ,@destinationProfileID =  th.id 
       ,@fromWallet = appfrom.bankID
       ,@toWallet = ISNULL(appto.bankID, nid.address)
       ,@fromCoinCode = t.coinCode
       ,@toCoinCode = t.coinCode
	   ,@fromNetwork = appFrom.network 
       ,@network = appFrom.network 
       ,@transactionSpeeed = 4
       ,@fromAmount = nid.amountCoin
       ,@fromAmountFixed = 1
       ,@confirmStatus = 1
       ,@notes = CONCAT('NFT income distribution. Id: ', nid.id, ' Package: ', n.name)
       ,@fromWalletBB = appFrom.bbWallet
       ,@toWalletBB = ISNULL(appTo.bbWallet, nid.address)
	   ,@incomeTransactionId = ni.transactionId
	   ,@isDirectDeposit = CASE WHEN appFrom.bbWallet IS NULL THEN 1 ELSE 0 END
    FROM dbo.nftIncome ni
        INNER JOIN dbo.nftIncomeDistribution nid WITH(UPDLOCK) ON nid.nftIncomeId = ni.id
        INNER JOIN dbo.customerNft n ON n.id = ni.tokenId
		left join (select masterCustomerID, min(nftDistributionProfileID) id from theme group by masterCustomerID) as th on th.masterCustomerID = isnull(n.distributionCustomerID, ni.serviceCustomerId)
        INNER JOIN vCustomerApp appFrom ON appFrom.id = ni.appId
		LEFT JOIN vCustomerApp appTo ON appTo.id = nid.customerAppID 
        INNER JOIN dbo.etherToken t ON t.id = ni.etherTokenId
    WHERE nid.id = @nftIncomeDistributionId
          AND nid.transactionId IS NULL;

    IF @customerID IS NOT NULL
    BEGIN
		IF @isDirectDeposit=0 AND @destinationProfileID IS NOT NULL
		BEGIN
			EXEC dbo.spSaveTransaction @id = 0
			   ,@customerID = @customerID
			   ,@type = @type
			   ,@destinationProfileID = @destinationProfileID
			   ,@fromWallet = @fromWallet
			   ,@toWallet = @toWallet
			   ,@fromCoinCode = @fromCoinCode
			   ,@toCoinCode = @toCoinCode
			   ,@network = @network
			   ,@fromNetwork = @fromNetwork
			   ,@transactionSpeeed = @transactionSpeeed
			   ,@fromAmount = @fromAmount
			   ,@fromAmountFixed = @fromAmountFixed
			   ,@confirmStatus = @confirmStatus
			   ,@notes = @notes
			   ,@fromWalletBB = @fromWalletBB
			   ,@toWalletBB = @toWalletBB
			   ,@createBy = null
			   ,@nftIncomeDistributionId = @nftIncomeDistributionId;
		END

        UPDATE dbo.nftIncomeDistribution
        SET status = 20,
		feeIssued = CASE WHEN customerAppID IS NULL THEN 1 ELSE feeIssued END,
		transactionId = CASE WHEN @isDirectDeposit = 1 THEN @incomeTransactionId ELSE transactionId END
		WHERE id = @nftIncomeDistributionId;
    END;

	COMMIT;
END;
GO

