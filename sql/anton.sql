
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