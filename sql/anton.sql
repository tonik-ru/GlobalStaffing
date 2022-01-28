
CREATE OR ALTER   proc spGetNFTLookup
as
	select
		nft.id,
		'depositAppID' = aD.id ,
		'depositCustomerID' = aD.customerID, 
		'depositAddress' = aD.bankID,
		'depositCoinCode' = aD.bankName,
		'depositNetwork' = aD.network,
		'serviceAppID' = aF.id ,
		'serviceCustomerID' = aF.customerID, 
		'serviceAddress' = aF.bankID,
		'serviceCoinCode' = aF.bankName,
		'serviceNetwork' = aF.network,
		nft.serviceFee,
		nft.contractTokenID
	from customerNft nft
		inner join customerApp aD on nft.depositAppID = aD.id
		left join customerApp aF on nft.serviceAppID = af.id 

	select 
		c.nftid,
		'customerAppID' = aC.id ,
		'customerCustomerID' = aC.customerID, 
		'customerAddress' = aC.bankID,
		'customerCoinCode' = aC.bankName,
		'customerNetwork' = aC.network,
		c.ownership
	from customerNft nft
		inner join customerAppNft c on nft.id = c.nftID 
		inner join customerApp aC on c.appID = aC.id 

GO


CREATE OR ALTER   PROCEDURE spCreateTransactionForNftIncomeDistribution @nftIncomeDistributionId INT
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
       ,CONCAT('NFT income distribution. Id: ', nid.id)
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

