DROP INDEX IF EXISTS IX_accountingRegister_period_accountIdCt_customerId ON accountingRegister
DROP INDEX IF EXISTS IX_accountingRegister_period_accountIdDt_customerId ON accountingRegister
DROP INDEX IF EXISTS IX_accountingRegister_RecorderType_RecorderId ON accountingRegister

GO

CREATE NONCLUSTERED INDEX [IX_accountingRegister_RecorderType_RecorderId] ON [dbo].[accountingRegister]
(
	[recorderType] ASC,
	[recorderId] ASC
)
GO



INSERT INTO dbo.accountingPlan (code, parentId, name)
select '1.1', (SELECT ap.id FROM dbo.accountingPlan ap WHERE ap.code='1') , 'Exchange funds' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='1.1')

GO

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '8.1', (SELECT ap.id FROM dbo.accountingPlan ap WHERE ap.code='8') , 'Client Commissions' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='8.1')

GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE name='recorderStep' AND object_id=OBJECT_ID('accountingRegister'))
BEGIN
	ALTER TABLE dbo.accountingRegister
		ADD [recorderStep] INTEGER NULL
END

GO


CREATE OR ALTER PROCEDURE spSaveAccountingRegisterBatch @json AS NVARCHAR(MAX)
AS
BEGIN
    INSERT INTO dbo.accountingRegister (period, recorderType, recorderId, accountIdDt, accountIdCt, customerIdDt, customerIdCt, amountFiat, coinIdDt, coinIdCt, amountCoinDt, amountCoinCt, comment, walletTypeDt, walletIdDt, walletAddressDt, walletTypeCt, walletIdCt, walletAddressCt, transferReason, recorderStep)
    SELECT GETDATE()
       ,j.RecorderType
       ,j.RecorderId
       ,j.AccountIdDt
       ,j.AccountIdCt
       ,j.CustomerIdDt
       ,j.CustomerIdCt
       ,CONVERT(MONEY, j.AmountFiat)
       ,j.CoinIdDt
       ,j.CoinIdCt
       ,j.AmountCoinDt
       ,j.AmountCoinCt
       ,j.Comment
       ,j.WalletTypeDt
       ,j.WalletIdDt
       ,j.WalletAddressDt
       ,j.WalletTypeCt
       ,j.WalletIdCt
       ,j.WalletAddressCt
       ,j.TransferReason
	   ,j.RecorderStep
    FROM
        OPENJSON(@json)
        WITH
           (RecorderType INT
           ,RecorderId INT
           ,AccountIdDt INT
           ,AccountIdCt INT
           ,CustomerIdDt INT
           ,CustomerIdCt INT
           ,AmountFiat REAL
           ,CoinIdDt INT
           ,CoinIdCt INT
           ,AmountCoinDt DECIMAL(30, 18)
           ,AmountCoinCt DECIMAL(30, 18)
           ,Comment NVARCHAR(256)
           ,WalletTypeDt INT
           ,WalletIdDt INT
           ,WalletAddressDt NVARCHAR(256)
           ,WalletTypeCt INT
           ,WalletIdCt INT
           ,WalletAddressCt NVARCHAR(256)
           ,TransferReason INT
		   ,RecorderStep INT) j;

END;


GO

CREATE OR ALTER PROCEDURE [dbo].[spSaveAccountingRegisterItem] @recorderType AS INT
   ,@recorderId INT
   ,@accountIdDt AS INT
   ,@accountIdCt AS INT
   ,@customerIdDt AS INT = NULL
   ,@customerIdCt AS INT = NULL
   ,@amountFiat AS MONEY
   ,@coinIdDt AS INT = NULL
   ,@coinIdCt AS INT = NULL
   ,@amountCoinDt AS DECIMAL(30, 18)
   ,@amountCoinCt AS DECIMAL(30, 18)
   ,@comment NVARCHAR(256) = NULL
   ,@walletTypeDt AS INT = NULL
   ,@walletIdDt AS INT = NULL
   ,@walletAddressDt AS NVARCHAR(256) = NULL
   ,@walletTypeCt AS INT = NULL
   ,@walletIdCt AS INT = NULL
   ,@walletAddressCt AS NVARCHAR(256) = NULL
   ,@transferReason INT
   ,@recorderStep INT = NULL
AS
BEGIN
    INSERT INTO dbo.accountingRegister ([period], recorderType, recorderId, accountIdDt, accountIdCt, customerIdDt, customerIdCt, amountFiat, coinIdDt, coinIdCt, amountCoinDt, amountCoinCt, comment, walletTypeDt, walletIdDt, walletAddressDt, walletTypeCt, walletIdCt, walletAddressCt, transferReason, recorderStep)
    VALUES (GETDATE(), @recorderType, @recorderId, @accountIdDt, @accountIdCt, @customerIdDt, @customerIdCt, @amountFiat, @coinIdDt, @coinIdCt, @amountCoinDt, @amountCoinCt, @comment, @walletTypeDt, @walletIdDt, @walletAddressDt, @walletTypeCt, @walletIdCt, @walletAddressCt, @transferReason, @recorderStep);
END;

GO

