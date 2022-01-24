
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name='recorderStep')
BEGIN
	
CREATE TABLE [dbo].[nftIncome]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[transactionId] [int] NOT NULL,
[tokenId] [int] NOT NULL,
[createDate] [datetime] NOT NULL,
[updateDate] [datetime] NULL,
[status] [int] NOT NULL CONSTRAINT [DF_nftIncome_status] DEFAULT ((0)),
[amountCoin] [decimal] (30, 18) NOT NULL CONSTRAINT [DF_nftIncome_amountCoin] DEFAULT ((0)),
[amountFiat] [money] NOT NULL CONSTRAINT [DF_nftIncome_amountFiat] DEFAULT ((0)),
[serviceFeePercent] [float] NOT NULL,
[serviceAddress] [nvarchar] (64) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[distributionBlockNumber] [int] NULL CONSTRAINT [DF_nftIncome_distributionBlockNumber] DEFAULT ((0)),
[appId] [int] NOT NULL,
[nftContractTokenId] [int] NOT NULL,
[nftContractAddress] [nvarchar] (64) COLLATE SQL_Latin1_General_CP1_CI_AS NULL,
[serviceCustomerId] [int] NULL,
[etherTokenId] [int] NOT NULL
)
ALTER TABLE [dbo].[nftIncome] ADD CONSTRAINT [PK_nftIncome] PRIMARY KEY CLUSTERED  ([id])
CREATE NONCLUSTERED INDEX [IX_nftIncome_status] ON [dbo].[nftIncome] ([status])



CREATE TABLE [dbo].[nftIncomeDistribution]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[nftIncomeId] [int] NOT NULL,
[address] [nvarchar] (64) COLLATE SQL_Latin1_General_CP1_CI_AS NOT NULL,
[shares] [int] NOT NULL CONSTRAINT [DF_nftIncomeDistribution_shares] DEFAULT ((0)),
[amountCoin] [decimal] (30, 18) NOT NULL CONSTRAINT [DF_nftIncomeDistribution_amountCoin] DEFAULT ((0)),
[amountFiat] [money] NOT NULL CONSTRAINT [DF_nftIncomeDistribution_amountFiat] DEFAULT ((0)),
[status] [int] NOT NULL CONSTRAINT [DF_nftIncomeDistribution_status] DEFAULT ((0)),
[bbBookId] [int] NULL,
[customerId] [int] NOT NULL
)

ALTER TABLE [dbo].[nftIncomeDistribution] ADD CONSTRAINT [PK_nftIncomeDistribution] PRIMARY KEY CLUSTERED  ([id])
CREATE NONCLUSTERED INDEX [IX_nftIncomeDistribution_NftIncomeId] ON [dbo].[nftIncomeDistribution] ([nftIncomeId])
ALTER TABLE [dbo].[nftIncomeDistribution] ADD CONSTRAINT [FK_nftIncomeDistribution_nftIncome] FOREIGN KEY ([nftIncomeId]) REFERENCES [dbo].[nftIncome] ([id])

END

GO

CREATE OR ALTER PROCEDURE [dbo].[spFindNftIncome] @id AS INTEGER = NULL
   ,@status AS INTEGER = NULL
   ,@transactionId AS INTEGER = NULL
AS
BEGIN
    DECLARE @ids TABLE (id INT);

    INSERT INTO @ids (id)
    SELECT n.id
    FROM dbo.nftIncome n
    WHERE (@id IS NOT NULL AND n.id = @id)
          OR
           (   @id IS NULL
               AND ((@status IS NULL OR n.status = @status) AND (@transactionId IS NULL OR n.transactionId = @transactionId)));

    SELECT n.* FROM dbo.nftIncome n INNER JOIN @ids i ON i.id = n.id;

    SELECT d.* FROM dbo.nftIncomeDistribution d INNER JOIN @ids i ON i.id = d.nftIncomeId;
END;

GO


CREATE OR ALTER PROCEDURE [dbo].[spSaveNftIncome] @id INT
   ,@transactionId INT = NULL
   ,@tokenId INT = NULL
   ,@amountFiat MONEY = NULL
   ,@amountCoin DECIMAL(30, 18) = NULL
   ,@serviceFeePercent FLOAT = NULL
   ,@serviceAddress NVARCHAR(64) = NULL
   ,@distributionBlockNumber INT = NULL
   ,@appId INT = NULL
   ,@nftContractTokenId INT = NULL
   ,@status INT = NULL
   ,@nftContractAddress NVARCHAR(64) = NULL
   ,@serviceCustomerId INT = NULL
   ,@etherTokenId INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    IF @id <= 0
    BEGIN
        SELECT @id = n.id
        FROM dbo.nftIncome n
        WHERE n.transactionId = @transactionId
              AND @transactionId IS NOT NULL;

        IF @id > 0 BEGIN
SELECT @id AS id;
RETURN 0;
        END;
    END;

    IF @id <= 0
    BEGIN
        INSERT INTO dbo.nftIncome (transactionId, tokenId, createDate, updateDate, status, amountCoin, amountFiat, serviceAddress, serviceFeePercent, distributionBlockNumber, appId, nftContractTokenId, nftContractAddress, serviceCustomerId, etherTokenId)
        VALUES (@transactionId, @tokenId, GETDATE(), NULL, @status, @amountCoin, @amountFiat, @serviceAddress, @serviceFeePercent, @distributionBlockNumber, @appId, @nftContractTokenId, @nftContractAddress, @serviceCustomerId, @etherTokenId);

        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN
        UPDATE dbo.nftIncome
        SET updateDate = GETDATE()
           ,transactionId = ISNULL(@transactionId, transactionId)
           ,tokenId = ISNULL(@tokenId, tokenId)
           ,status = ISNULL(@status, status)
           ,amountCoin = ISNULL(@amountCoin, amountCoin)
           ,amountFiat = ISNULL(@amountFiat, amountFiat)
           ,serviceFeePercent = ISNULL(@serviceFeePercent, serviceFeePercent)
           ,serviceAddress = ISNULL(@serviceAddress, serviceAddress)
           ,distributionBlockNumber = ISNULL(@distributionBlockNumber, distributionBlockNumber)
           ,appId = ISNULL(@appId, appId)
           ,nftContractTokenId = ISNULL(@nftContractTokenId, nftContractTokenId)
           ,nftContractAddress = ISNULL(@nftContractAddress, nftContractAddress)
           ,serviceCustomerId = ISNULL(@serviceCustomerId, serviceCustomerId)
           ,etherTokenId = ISNULL(@etherTokenId, etherTokenId)
        WHERE id = @id;

    END;

    SELECT @id AS id;

END;
GO



CREATE OR ALTER PROCEDURE [dbo].[spSaveNftIncomeDistribution] @id INT = NULL
   ,@nftIncomeId INT = NULL
   ,@address NVARCHAR(64) = NULL
   ,@shares INT = NULL
   ,@amountCoin DECIMAL(30, 18) = NULL
   ,@amountFiat MONEY = NULL
   ,@status INT = NULL
   ,@bbBookId INT = NULL
   ,@customerId INT = NULL

AS
BEGIN
    SET NOCOUNT ON;

    IF @id <= 0
    BEGIN
        INSERT INTO dbo.nftIncomeDistribution (nftIncomeId, address, shares, amountCoin, amountFiat, status, bbBookId, customerId)
        VALUES (@nftIncomeId, @address, @shares, @amountCoin, @amountFiat, @status, @bbBookId, @customerId);

        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN

        UPDATE [dbo].[nftIncomeDistribution]
        SET [address] = ISNULL(@address, address)
           ,[shares] = ISNULL(@shares, shares)
           ,[amountCoin] = ISNULL(@amountCoin, amountCoin)
           ,[amountFiat] = ISNULL(@amountFiat, amountFiat)
           ,[status] = ISNULL(@status, status)
		   ,[bbBookId] = ISNULL(@bbBookId, bbBookId)
		   ,[customerId] = ISNULL(@customerId, customerId)
        WHERE id = @id;
    END;

	SELECT @id AS Id
END;
GO



CREATE OR ALTER PROCEDURE [dbo].[spSaveNftIncomeDistributionBatch] @nftIncomeId AS INTEGER
   ,@nftIncomeStatus AS INT
   ,@json AS NVARCHAR(MAX)
   ,@blockNumber AS INT
AS
BEGIN
    BEGIN TRY
        BEGIN TRANSACTION;

        INSERT INTO dbo.nftIncomeDistribution (nftIncomeId, address, shares, amountCoin, amountFiat, status, bbBookId, customerId)
        SELECT @nftIncomeId
           ,j.address
           ,j.shares
           ,j.amountCoin
           ,j.amountFiat
           ,j.status
           ,j.bbBookId
           ,j.customerId
        FROM
            OPENJSON(@json)
            WITH
               (Address NVARCHAR(64)
               ,Shares INT
               ,AmountCoin DECIMAL(36, 18)
               ,AmountFiat REAL
               ,Status INT
               ,BbBookId INT
               ,CustomerId INT) j;

        UPDATE dbo.nftIncome
        SET status = @nftIncomeStatus
           ,distributionBlockNumber = @blockNumber
        WHERE id = @nftIncomeId;

        COMMIT TRAN;
    END TRY
    BEGIN CATCH
        ROLLBACK TRAN;

		THROW
    END CATCH;
END;
GO
