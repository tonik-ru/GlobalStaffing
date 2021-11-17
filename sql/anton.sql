IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='coin')
BEGIN
CREATE TABLE [dbo].[coin]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[code] [nvarchar] (10) NULL,
[decimals] [int] NOT NULL
)
ALTER TABLE [dbo].[coin] ADD CONSTRAINT [PK_coin] PRIMARY KEY CLUSTERED  ([id])
END
GO


IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='accountingRegister')
BEGIN
CREATE TABLE [dbo].[accountingRegister]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[period] [datetime] NOT NULL,
[recorderType] [int] NOT NULL,
[recorderId] [int] NOT NULL,
[accountIdDt] [int] NOT NULL,
[accountIdCt] [int] NOT NULL,
[customerIdDt] [int] NULL,
[customerIdCt] [int] NULL,
[amountFiat] [money] NOT NULL CONSTRAINT [DF_accountingRegister_amountFiat] DEFAULT ((0)),
[coinIdDt] [int] NULL,
[coinIdCt] [int] NULL,
[amountCoinDt] [decimal] (30, 18) NOT NULL CONSTRAINT [DF_accountingRegister_coinAmountDt] DEFAULT ((0)),
[amountCoinCt] [decimal] (30, 18) NOT NULL CONSTRAINT [DF_accountingRegister_coinAmountCt] DEFAULT ((0)),
[comment] [nvarchar] (256) NULL,
[walletTypeDt] [int] NULL,
[walletIdDt] [int] NULL,
[walletAddressDt] [nvarchar] (256) NULL,
[walletTypeCt] [int] NULL,
[walletIdCt] [int] NULL,
[walletAddressCt] [nvarchar] (256) NULL,
[transferReason] [int] NOT NULL
)
ALTER TABLE [dbo].[accountingRegister] ADD CONSTRAINT [PK_accountingRegister] PRIMARY KEY CLUSTERED  ([id])
ALTER TABLE [dbo].[accountingRegister] ADD CONSTRAINT [FK_accountingRegister_coin] FOREIGN KEY ([coinIdDt]) REFERENCES [dbo].[coin] ([id])
ALTER TABLE [dbo].[accountingRegister] ADD CONSTRAINT [FK_accountingRegister_coin1] FOREIGN KEY ([coinIdCt]) REFERENCES [dbo].[coin] ([id])
EXEC sp_addextendedproperty N'MS_Description', N'0 - Receipt (income), 1 - Expense', 'SCHEMA', N'dbo', 'TABLE', N'accountingRegister', 'COLUMN', N'accountIdDt'
END
GO
IF NOT EXISTS (SELECT * FROM sys.indexes o WHERE o.name='IX_accountingRegister_period_accountIdDt_customerId')
    CREATE NONCLUSTERED INDEX [IX_accountingRegister_period_accountIdDt_customerId] ON [dbo].[accountingRegister] ([period], [accountIdDt], [customerIdDt])
GO
IF NOT EXISTS (SELECT * FROM sys.indexes o WHERE o.name='IX_accountingRegister_period_accountIdCt_customerId')
    CREATE NONCLUSTERED INDEX [IX_accountingRegister_period_accountIdCt_customerId] ON [dbo].[accountingRegister] ([period], [amountCoinCt], [customerIdDt])
GO


IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='accountingPlan')
CREATE TABLE [dbo].[accountingPlan]
(
[id] [int] NOT NULL IDENTITY(1, 1),
[code] [nvarchar] (50) NULL,
[parentId] [int] NULL,
[name] [nvarchar] (256) NULL
)
GO
IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='PK_accountingPlan')
    ALTER TABLE [dbo].[accountingPlan] ADD CONSTRAINT [PK_accountingPlan] PRIMARY KEY CLUSTERED  ([id])
GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetAccountingPlan')
	DROP PROCEDURE spGetAccountingPlan;
GO

CREATE PROCEDURE [dbo].[spGetAccountingPlan]
AS
    SELECT * FROM dbo.accountingPlan
GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSaveAccountingRegisterItem')
	DROP PROCEDURE spSaveAccountingRegisterItem;
GO

CREATE PROCEDURE [dbo].[spSaveAccountingRegisterItem] @recorderType AS INT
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
AS
BEGIN
    INSERT INTO dbo.accountingRegister ([period], recorderType, recorderId, accountIdDt, accountIdCt, customerIdDt, customerIdCt, amountFiat, coinIdDt, coinIdCt, amountCoinDt, amountCoinCt, comment, walletTypeDt, walletIdDt, walletAddressDt, walletTypeCt, walletIdCt, walletAddressCt, transferReason)
    VALUES (GETDATE(), @recorderType, @recorderId, @accountIdDt, @accountIdCt, @customerIdDt, @customerIdCt, @amountFiat, @coinIdDt, @coinIdCt, @amountCoinDt, @amountCoinCt, @comment, @walletTypeDt, @walletIdDt, @walletAddressDt, @walletTypeCt, @walletIdCt, @walletAddressCt, @transferReason);
END;

GO

IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='DF_consolidationTransaction_transferReason')
ALTER TABLE [dbo].[consolidationTransaction] ADD
[transferReason] [int] NOT NULL CONSTRAINT [DF_consolidationTransaction_transferReason] DEFAULT ((0))
GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSaveConsolidationTransaction')
	DROP PROCEDURE spSaveConsolidationTransaction;
GO
CREATE PROCEDURE [dbo].[spSaveConsolidationTransaction] @id INTEGER = 0
   ,@transactionId INT = DEFAULT
   ,@reserveId INT = DEFAULT
   ,@txid NVARCHAR(300) = DEFAULT
   ,@fromCoinCode nvarchar(10) = DEFAULT
   ,@fromWallet NVARCHAR(64) = DEFAULT
   ,@fromWalletId INT = DEFAULT
   ,@toCoinCode NVARCHAR(10) = DEFAULT
   ,@toWallet NVARCHAR(64) = DEFAULT
   ,@toWalletId INT = DEFAULT
   ,@network NVARCHAR(20) = DEFAULT
   ,@amount DECIMAL(38, 18) = DEFAULT
   ,@finishDate DATETIME = DEFAULT
   ,@customerReserveRuleId INT = DEFAULT
   ,@customerId INT = DEFAULT
   ,@isSuccess BIT = 0
   ,@isDone BIT = 0
   ,@transferReason INT = DEFAULT
AS


IF @id <= 0
BEGIN
	INSERT INTO dbo.consolidationTransaction (transactionId, reserveId, txid, fromCoinCode, fromWallet, fromWalletId, toCoinCode, toWallet, toWalletId, network, amount, createDate, finishDate, isSuccess, isDone, customerReserveRuleId, customerId, feeAmountFiat, confirmDate, transferReason)
    VALUES (@transactionId, @reserveId, @txid, @fromCoinCode, @fromWallet, @fromWalletId, @toCoinCode, @toWallet, @toWalletId, @network, @amount, GETDATE(), NULL, 0, 0, @customerReserveRuleId, @customerId, 0, GETDATE(), @transferReason);

    SELECT @id = SCOPE_IDENTITY();
END;
ELSE
BEGIN
    UPDATE dbo.consolidationTransaction
    SET txid = ISNULL(@txid, txid)
       ,finishDate = ISNULL(@finishDate, finishDate)
       ,isSuccess = ISNULL(@isSuccess, isSuccess)
       ,isDone = ISNULL(@isDone, isDone)
	   ,confirmDate = GETDATE()
    WHERE id = @id;
END;

SELECT @id Id
GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetAccountingRegisterMovement')
	DROP PROCEDURE spGetAccountingRegisterMovement;
GO


CREATE PROCEDURE [dbo].[spGetAccountingRegisterMovement] @docType INT
   ,@docId AS INT
AS
SELECT *
FROM dbo.accountingRegister ar
WHERE ar.recorderType = @docType
      AND ar.recorderId = @docId;
GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetBBRest')
	DROP PROCEDURE spGetBBRest;
GO

CREATE PROCEDURE [dbo].[spGetBBRest] @coinCode AS NVARCHAR(10) = DEFAULT
AS
BEGIN
    --SELECT @coinCode CoinCode
    --   ,SUM(r.amountCoinCt) AS BalanceRest
    --FROM dbo.accountingRegister r
    --    INNER JOIN dbo.accountingPlan p ON r.accountIdCt = p.id
    --                                       AND p.code = '2'
    --    INNER JOIN dbo.coin c ON c.id = r.coinIdCt
    --WHERE c.code = @coinCode;

	SELECT bs.coinCode
       ,SUM(bs.amount * CASE WHEN bs.opCode = 1 THEN 1.0 ELSE -1.0 END) AS BalanceRest
    FROM dbo.bbCoinBook bs
    WHERE (bs.coinCode = @coinCode OR @coinCode IS NULL)
    GROUP BY bs.coinCode;
END;

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spGetCoins')
	DROP PROCEDURE spGetCoins;
GO

CREATE PROCEDURE [dbo].[spGetCoins]
AS
	SELECT * FROM dbo.coin    
GO


IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='transferReason')
    CREATE TABLE [dbo].[transferReason]
    (
    [id] [int] NOT NULL,
    [name] [nvarchar] (256) NULL
    )
GO

IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='PK_transferReason')
BEGIN
ALTER TABLE [dbo].[transferReason] ADD CONSTRAINT [PK_transferReason] PRIMARY KEY CLUSTERED  ([id])
END
GO

IF NOT EXISTS (SELECT * FROM sys.objects o WHERE o.name='FK_accountingRegister_coin')
BEGIN
ALTER TABLE [dbo].[accountingRegister] ADD CONSTRAINT [FK_accountingRegister_coin] FOREIGN KEY ([coinIdDt]) REFERENCES [dbo].[coin] ([id])
ALTER TABLE [dbo].[accountingRegister] ADD CONSTRAINT [FK_accountingRegister_coin1] FOREIGN KEY ([coinIdCt]) REFERENCES [dbo].[coin] ([id])
END
GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spConfirmConsolidationTransaction')
	DROP PROCEDURE spConfirmConsolidationTransaction;
GO

CREATE PROCEDURE [dbo].[spConfirmConsolidationTransaction] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
       ,@feeAmountFiat AS MONEY;

    SELECT @confirmStatus = tx.confirmStatus
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

    UPDATE ct
    SET ct.isDone = 1
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       ,ct.amount = tx.toAmount
       ,ct.isSuccess = CASE WHEN tx.confirmStatus = 2 THEN 1 ELSE 0 END
       ,ct.feeAmountFiat = td.gasFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
        INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2
    BEGIN
        SELECT @feeAmountFiat = SUM(ar.amountFiat)
        FROM dbo.accountingRegister ar
            INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        WHERE p.code = '7'
              AND ar.recorderType = 1
              AND ar.recorderId = @id
              AND ar.transferReason IN (5, 6);

        INSERT INTO dbo.reservePoolSettlement (reserveId, walletId, customerReserveRuleId, isIncome, date, documentTypeId, documentId, amountCoin, amountFiat, feeAmountFiat, feeAmountCoin)
        SELECT ct.reserveId
           ,ct.toWalletId
           ,ct.customerReserveRuleId
           ,1
           ,GETDATE()
           ,1
           ,@id
           ,tx.toAmount
           ,tx.toAmountFiat
           ,@feeAmountFiat
           ,0
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
        WHERE ct.id = @id;
    END;
END;

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSettleReservePoolUsageFee')
	DROP PROCEDURE spSettleReservePoolUsageFee;
GO

CREATE PROCEDURE [dbo].[spSettleReservePoolUsageFee] @reserveId INT
   ,@walletId INT
   ,@documentTypeId INT
   ,@documentId INT
   ,@amountCoin DECIMAL(38, 18)
AS
BEGIN
	DECLARE @amountCoinRest DECIMAL(38, 18)
	   ,@amountFiatRest MONEY
	   ,@feeAmountFiatRest DECIMAL(38, 18)
	   ,@amountPercent FLOAT = 0
	   ,@settlementAmountCoin DECIMAL(38, 18) = 0
	   ,@settlementAmounFiat MONEY = 0
	   ,@settlementFeeAmount MONEY = 0;


	SELECT @amountCoinRest = r.AmountCoinRest
	   ,@amountFiatRest = r.AmountFiatRest
	   ,@feeAmountFiatRest = r.FeeAmountFiatRest
	FROM dbo.v_ReserveSettlement_Rest r WITH (NOEXPAND)
	WHERE r.reserveId = @reserveId
		  AND r.walletId = @walletId;

	IF @amountCoin > 0 AND @amountCoinRest > 0
	BEGIN
		IF @amountCoin >= @amountCoinRest
		BEGIN
			SET @settlementAmountCoin = @amountCoinRest;
			SET @settlementAmounFiat = @amountFiatRest;
			SET @settlementFeeAmount = @feeAmountFiatRest;
		END;
		ELSE
		BEGIN
			SET @amountPercent = @amountCoin / @amountCoinRest;
			SET @settlementAmountCoin = @amountCoin;
			SET @settlementAmounFiat = @amountFiatRest * @amountPercent;
			SET @settlementFeeAmount = @feeAmountFiatRest * @amountPercent;
		END;

		INSERT INTO dbo.reservePoolSettlement (reserveId, walletId, customerReserveRuleId, isIncome, date, documentTypeId, documentId, amountCoin, amountFiat, feeAmountFiat, feeAmountCoin)
		VALUES (@reserveId, @walletId, 0, 0, GETDATE(), @documentTypeId, @documentId, @settlementAmountCoin, @settlementAmounFiat, @settlementFeeAmount, 0);
	END;

	SELECT @settlementAmountCoin SettlementAmountCoin, @settlementFeeAmount FeeAmountFiat;
END;

GO

IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spFindConsolidationTransactions')
	DROP PROCEDURE spFindConsolidationTransactions;
GO

CREATE PROCEDURE [dbo].[spFindConsolidationTransactions] @id AS INTEGER = NULL
   ,@isDone AS BIT = NULL
   ,@transactionId AS INTEGER = NULL
AS
BEGIN
    SELECT *
    FROM dbo.consolidationTransaction tr
    WHERE tr.id = @id
          OR tr.isDone = @isDone
          OR tr.transactionId = @transactionId;
END;

GO

if not exists (select * from sys.columns where object_id=object_id('transactionDetails') and name='network')
	ALTER TABLE dbo.transactionDetails ADD network NVARCHAR(10) NULL

GO


IF EXISTS (SELECT * FROM sys.objects o WHERE o.name='spSaveTransactionDetail')
	DROP PROCEDURE spSaveTransactionDetail;
GO


SET QUOTED_IDENTIFIER ON
SET ANSI_NULLS ON
GO
CREATE proc [dbo].[spSaveTransactionDetail]	
@id int = null,
@transactionID int = null,
@intermediateID int = NULL,
@reserveID int = NULL,
@investID int = NULL,
@txID nvarchar(300) = NULL,
@rawTx nvarchar(max) = NULL,
@fromWallet nvarchar(50) = NULL,
@toWallet nvarchar(50) = NULL,
@fromCoinCode nvarchar(20) = NULL,
@fromAmount decimal(38,0) = NULL,
@gasLimit decimal(38, 0) = NULL,
@gasPrice decimal(38, 0) = NULL,
@gasUsed decimal(38, 18) = NULL,
@gasFiat money = null,
@nonce decimal(38, 0) = NULL,
@isGas bit = NULL,
@status int = null,
@groupID nvarchar(50) = null,
@pkID nvarchar(500) = null,
@skID nvarchar(500) = null,
@lastError nvarchar(max) = NULL,
@network NVARCHAR(10) = NULL
as

if isnull(@id,0) <= 0
begin
	if @rawTx is null
		THROW 50000,'RawTx must exis',1

	insert into transactionDetails (dt,transactionID,intermediateID,reserveID,investID,txID,rawTx,fromWallet,toWallet,fromCoinCode,fromAmount,gasLimit,gasPrice,gasused,gasFiat,nonce,isGas,groupID,pkID,skID,lastError,network)
	select getdate(),
		@transactionID,
		@intermediateID,
		@reserveID,
		@investID,
		@txID,
		@rawTx, 
		@fromWallet,
		@toWallet,
		@fromCoinCode,
		@fromAmount,
		@gasLimit,
		@gasPrice,
		@gasUsed,
		@gasFiat, 
		@nonce,
		@isGas,
		@groupID,
		@pkID,
		@skID,
		@lastError,
		@network

	set @id = SCOPE_IDENTITY()

	update transactionDetails set
		status = 1 --cancel
		,lastError = null
		,gasPrice = case when gasPrice >= @gasPrice then @gasPrice-1 else gasPrice end
	from transactionDetails
	where fromWallet = @fromWallet and nonce = @nonce and status is null and id < @id

	if isnull(@isGas,0) = 0
	begin
		update transactions set
			txID = @txID 
		where id = @transactionID 

		if @reserveID > 0
			update reserveTransactions set
				txID = @txID 
			where id= @reserveID
		if @intermediateID > 0
			update intermediateTransaction set
				txID = @txID 
			where id = @intermediateID 
		if @investID > 0
			update investTransaction set
				txID = @txID 
			where id = @investID 
	end
end
else
	update transactionDetails set 
		status = isnull(@status,status)
		,lastError = @lastError 
	where id = @id


if @status is not null
begin
	update transactionDetails set
		status = @status,
		gasused = isnull(@gasUsed,gasused),
		gasFiat = isnull(@gasFiat,gasfiat)  
	from transactionDetails d inner join (select fromwallet,nonce 
											from transactionDetails 
											where id = @id) as data on d.fromWallet = data.fromWallet and d.nonce = data.nonce 
	where d.status is null

	if @status = 2
	begin
		update transactionDetails set
			gasused = isnull(@gasUsed,gasused),
			gasFiat = isnull(@gasFiat,gasfiat)  
		where id = @id and (@gasUsed is not null or @gasFiat is not null)

		declare @tID int, @trID int, @tiID int, @iID int, @newTxID nvarchar(500)
		select @tID = transactionID , @trID = reserveID, @tiID = intermediateID, @iID = investID, @newTxID = txID 
					from transactionDetails d 
					where id = @id
					and isnull(isGas,0)=0

		if isnull(@iID,0) > 0
			update investTransaction set
				txID = @newTxID
			where id = @iID 
		else if isnull(@tiID,0) > 0
			update intermediateTransaction set
				txID = @newTxID,
				confirmStatus = 2
			where id = @tiID 
		else if isnull(@trID,0) > 0
			update reserveTransactions set
				txID = @newTxID,
				confirmStatus = 2 
			where id = @trID 
		else if isnull(@tid,0) > 0
			update transactions set
				txID = @newTxID 
			where id = @tID 
	end
end
else
	update transactionDetails set
		gasLimit = isnull(@gaslimit,gasLimit),
		gasprice = isnull(@gasPrice,gasPrice)
 	where id = @id


select d.*, t.customerID, t.transactionSpeeed, c.fiatCode 
from transactionDetails d
left join transactions t on d.transactionID = t.id
	left join customer c on t.customerID = c.id
where d.id = @id
GO





INSERT INTO dbo.coin (code, decimals)
SELECT 'USDC', 6 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='USDC')
INSERT INTO dbo.coin (code, decimals)
SELECT 'USDT', 6 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='USDT')
INSERT INTO dbo.coin (code, decimals)
SELECT 'ETH', 18 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='ETH')
INSERT INTO dbo.coin (code, decimals)
SELECT 'BTC', 8 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='BTC')
INSERT INTO dbo.coin (code, decimals)
SELECT 'BBUSDC', 6 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='BBUSDC')
INSERT INTO dbo.coin (code, decimals)
SELECT 'BBUSDT', 6 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='BBUSDT')
INSERT INTO dbo.coin (code, decimals)
SELECT 'BBETH', 18 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='BBETH')
INSERT INTO dbo.coin (code, decimals)
SELECT 'BBBTC', 8 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='BBBTC')
INSERT INTO dbo.coin (code, decimals)
SELECT 'TRX', 6 WHERE NOT EXISTS (SELECT * FROM dbo.coin c WHERE c.code='TRX')

GO



INSERT INTO dbo.accountingPlan (code, parentId, name)
select '1', NULL, 'Company account' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='1')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '2', NULL, 'Minted tokens' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='2')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '2.1', (SELECT ap.id FROM dbo.accountingPlan ap WHERE ap.code='2') , 'Intermediate' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='2.1')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '2.2', (SELECT ap.id FROM dbo.accountingPlan ap WHERE ap.code='2'), 'Burning' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='2.2')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '3', NULL, 'Transit' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='3')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '4', NULL, 'Customer Settlements' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='4')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '5', NULL, 'Customer account' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='5')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '6', NULL, 'Customer Withdraw Settlements' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='6')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '7', NULL, 'Commission' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='7')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '8', NULL, 'Client Commission' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='8')

INSERT INTO dbo.accountingPlan (code, parentId, name)
select '9', NULL, 'Client Commission Settlement' 
WHERE NOT EXISTS (SELECT * FROM  dbo.accountingPlan p WHERE p.code='9')

GO

