IF NOT EXISTS (SELECT * FROM sys.objects t WHERE t.object_id=OBJECT_ID('reservePoolSettlementV2'))
BEGIN

CREATE TABLE [dbo].[reservePoolSettlementV2](
	[id] [INT] IDENTITY(1,1) NOT NULL,
	[reserveId] [INT] NOT NULL,
	[isIncome] [BIT] NOT NULL,
	[date] [DATETIME] NOT NULL,
	[documentTypeId] [INT] NOT NULL,
	[documentId] [INT] NULL,
	[tokenId] [INT] NOT NULL,
	[amountCoin] [DECIMAL](38, 18) NOT NULL,
	[amountFiat] [MONEY] NOT NULL,
	[feeAmountFiat] [MONEY] NOT NULL,
	[direction] [SMALLINT] NOT NULL,
 CONSTRAINT [PK_reservePoolSettlementV2] PRIMARY KEY CLUSTERED 
(
	[id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]

ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_isIncome]  DEFAULT ((0)) FOR [isIncome]

ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_amountCoin]  DEFAULT ((0)) FOR [amountCoin]

ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_amountFiat]  DEFAULT ((0)) FOR [amountFiat]

ALTER TABLE [dbo].[reservePoolSettlementV2] ADD  CONSTRAINT [DF_reservePoolSettlementV2_feeAmountFiat]  DEFAULT ((0)) FOR [feeAmountFiat]

END

GO 

CREATE OR ALTER VIEW [dbo].[v_ReserveSettlementV2_Rest]
WITH SCHEMABINDING 
AS
SELECT st.reserveId, st.tokenId, SUM(st.amountCoin * CASE WHEN st.IsIncome = 1 THEN 1.0 ELSE - 1.0 END) AS AmountCoinRest, SUM(st.amountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS AmountFiatRest, 
             SUM(st.feeAmountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS FeeAmountFiatRest, COUNT_BIG(*) AS cb, et.coinCode, et.network, st.direction
FROM   dbo.reservePoolSettlementV2 AS st INNER JOIN
             dbo.etherToken AS et ON et.id = st.tokenId
GROUP BY st.reserveId, st.tokenId, et.coinCode, et.network, st.direction

GO

IF NOT EXISTS (SELECT * FROM sys.indexes o WHERE o.name='IX_v_ReserveSettlementV2_Rest')
BEGIN

CREATE UNIQUE CLUSTERED INDEX [IX_v_ReserveSettlementV2_Rest] ON [dbo].[v_ReserveSettlementV2_Rest]
(
	[reserveId] ASC,
	[tokenId] ASC,
	[direction] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, SORT_IN_TEMPDB = OFF, IGNORE_DUP_KEY = OFF, DROP_EXISTING = OFF, ONLINE = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]

END

GO

CREATE OR ALTER PROCEDURE [dbo].[spConfirmConsolidationTransactionV2] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY
	   ,@tokenId INT
	   ,@direction SMALLINT
	   ,@splitAmount INT;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	IF @ctConfirmStatus = 2 OR @ctConfirmStatus = 3
	BEGIN
		RETURN 0
    END


    SELECT @feeAmountFiat = ISNULL(SUM(-amount), 0)
    FROM dbo.transactionFees
    WHERE transactionID = @transactionID;

    UPDATE ct
    SET ct.confirmStatus = CASE WHEN tx.confirmStatus = 2 THEN 2 ELSE 3 END
       ,ct.txid = tx.txID
       ,ct.finishDate = GETDATE()
       --,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2
    BEGIN
		DELETE FROM dbo.reservePoolSettlementV2 WHERE documentTypeId = 1 AND documentId = @id

        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

		SELECT @direction = CASE
					WHEN etTo.coinCode = 'USDC' THEN
							1 --sell
						ELSE
							0 --buy
					END,
				@tokenId = CASE
					WHEN etTo.coinCode = 'USDC' THEN
						etFrom.id
					ELSE
						etTo.id
					END,
				--if no conversion, add half of amount to buy and sell
				@splitAmount = CASE WHEN etTo.id = etFrom.id THEN 2 ELSE 1 END
		FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN dbo.customerReserveWallet crwFrom ON crwFrom.id = ct.fromWalletId
			INNER JOIN dbo.etherToken etFrom ON etFrom.coinCode = crwFrom.coinCode AND etFrom.network = crwFrom.network
			INNER JOIN dbo.customerReserveWallet crwTo ON crwTo.id = ct.toWalletId
			INNER JOIN dbo.etherToken etTo ON etTo.coinCode = crwTo.coinCode AND etTo.network = crwTo.network
		WHERE ct.id = @id;

		INSERT INTO dbo.reservePoolSettlementV2
		(
		    reserveId,
		    isIncome,
		    date,
		    documentTypeId,
		    documentId,
		    tokenId,
		    amountCoin,
		    amountFiat,
		    feeAmountFiat,
		    direction --buy (USDC->XXX) - 0, sell - 1 (XXX->USDC)
		)
		SELECT ct.reserveId
		    ,1
		    ,GETDATE()
		    ,1
		    ,@id
		    ,@tokenId
		    ,CASE WHEN @direction = 0 THEN tx.toAmount ELSE tx.fromAmount END
		    ,tx.toAmountFiat
		    ,@feeAmountFiat / CONVERT(FLOAT, @splitAmount)
		    ,ABS(@direction - r.v)
        FROM dbo.consolidationTransaction ct
            INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
			INNER JOIN (SELECT 0 AS v UNION ALL SELECT 1) r ON 1 = 1
        WHERE ct.id = @id
		--if we have @splitAmount = 2, add 2 lines
		AND (r.v < @splitAmount)

    END;
END;

GO

CREATE OR ALTER PROCEDURE [dbo].[spSettleReservePoolUsageFeeV2] @reserveId INT
   ,@fromTokenId INT
   ,@toTokenId INT
   ,@documentTypeId INT = NULL
   ,@documentId INT = NULL
   ,@fromAmountCoin DECIMAL(38, 18)
   ,@toAmountCoin DECIMAL(38, 18)
   ,@estimate BIT = 0
AS
BEGIN
    DECLARE @i INT = 0
		,@settlementAmountCoin DECIMAL(38, 18) = 0
		,@settlementAmounFiat MONEY = 0
		,@settlementFeeAmount MONEY = 0
		,@settlementId INT
	    ,@totalSettlementFeeAmount MONEY = 0;

    --we do not check amount. maybe we should remove old record if we called with a different amount
    --but this should not happen
    SELECT @settlementId = MAX(rps.id)
       ,@settlementAmountCoin = SUM(rps.amountCoin)
       ,@settlementFeeAmount = SUM(rps.feeAmountFiat)
    FROM dbo.reservePoolSettlementV2 rps
    WHERE rps.documentTypeId = @documentTypeId
          AND rps.documentId = @documentId

    IF @settlementId IS NOT NULL
    BEGIN
        SELECT 0.0 SettlementAmountCoin
           ,@settlementFeeAmount FeeAmountFiat;
        RETURN;
    END;

	WHILE @i < 2
	BEGIN
		DECLARE @amountCoinRest DECIMAL(38, 18) = -1
		   ,@amountFiatRest MONEY
		   ,@feeAmountFiatRest DECIMAL(38, 18)
		   ,@amountPercent FLOAT
		   ,@amountCoin MONEY
		   ,@direction SMALLINT
		   ,@tokenId INT
		
		SET @direction = CASE WHEN @i=0 THEN 1 ELSE 0 END -- 1 - sell
		SET @tokenId = CASE WHEN @i=0 THEN @fromTokenId ELSE @toTokenId END
		SET @amountCoin = CASE WHEN @i=0 THEN @fromAmountCoin ELSE @toAmountCoin END

		SELECT @amountCoinRest = r.AmountCoinRest
			,@amountFiatRest = r.AmountFiatRest
			,@feeAmountFiatRest = r.FeeAmountFiatRest
		FROM dbo.v_ReserveSettlementV2_Rest r WITH (NOEXPAND)
		WHERE r.reserveId = @reserveId
				AND r.tokenId = @tokenId
				AND r.direction = @direction

		PRINT CONCAT('i: ',@i, ' dir: ', @direction, ' amountCoin: ', @amountCoin, ' acRest: ', @amountCoinRest)

		IF @amountCoin > 0
			AND @amountCoinRest > 0
		BEGIN
			IF @amountCoin >= @amountCoinRest
			BEGIN
				SET @settlementAmountCoin = @amountCoinRest;
				SET @settlementAmounFiat = @amountFiatRest;
				SET @settlementFeeAmount = @feeAmountFiatRest;
			END;
			ELSE
			BEGIN
				SET @amountPercent = CONVERT(FLOAT, @amountCoin) / @amountCoinRest;
				SET @settlementAmountCoin = @amountCoin;
				SET @settlementAmounFiat = @amountFiatRest * @amountPercent;
				SET @settlementFeeAmount = @feeAmountFiatRest * @amountPercent;
			END;

			SET @totalSettlementFeeAmount = @totalSettlementFeeAmount + @settlementFeeAmount

			IF @estimate = 0
			BEGIN
				INSERT INTO dbo.reservePoolSettlementV2 (reserveId, isIncome, date, documentTypeId, documentId, tokenId, amountCoin, amountFiat, feeAmountFiat, direction)
				VALUES
				(   @reserveId,
				    0,
				    GETDATE(),
				    @documentTypeId,
				    @documentId,
				    @tokenId,
				    @settlementAmountCoin,
				    @settlementAmounFiat,
				    @settlementFeeAmount,
				    @direction
				);
			END;
		END;
		SET @i = @i + 1;
    END;   

    SELECT 0.0 SettlementAmountCoin
       ,@totalSettlementFeeAmount FeeAmountFiat;
END;
GO