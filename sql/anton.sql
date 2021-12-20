CREATE OR ALTER PROCEDURE [dbo].[spConfirmConsolidationTransaction] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY;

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
       ,ct.amount = tx.toAmount
       ,ct.feeAmountFiat = @feeAmountFiat
       ,ct.confirmDate = GETDATE()
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON ct.transactionId = tx.id
    --INNER JOIN dbo.transactionDetails td ON td.transactionID = ct.transactionId
    WHERE ct.id = @id;

    IF @confirmStatus = 2
    BEGIN
        --SELECT @feeAmountFiat = SUM(ar.amountFiat)
        --FROM dbo.accountingRegister ar
        --    INNER JOIN dbo.accountingPlan p ON p.id = ar.accountIdDt
        --WHERE p.code = '7'
        --      AND ar.recorderType = 1
        --      AND ar.recorderId = @id
        --      AND ar.transferReason IN (5, 6);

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


CREATE OR ALTER PROCEDURE [dbo].[spSaveBBCoinBookStatus] @opCode TINYINT
   ,@taskID INT
   ,@confirmStatus TINYINT
   ,@opTxId NVARCHAR(300) = NULL
AS
BEGIN
    DECLARE @id INTEGER;

    UPDATE dbo.bbCoinBook
    SET confirmStatus = @confirmStatus
       ,opTxId = ISNULL(@opTxId, opTxId)
       ,@id = id
    WHERE opCode = @opCode
          AND taskID = @taskID;

    SELECT * FROM dbo.bbCoinBook WHERE id = @id;
END;
GO


CREATE OR ALTER PROCEDURE [dbo].[spSettleReservePoolUsageFee] @reserveId INT
   ,@walletId INT
   ,@documentTypeId INT = NULL
   ,@documentId INT = NULL
   ,@amountCoin DECIMAL(38, 18)
   ,@estimate BIT = 0
AS
BEGIN
    DECLARE @amountCoinRest DECIMAL(38, 18)
       ,@amountFiatRest MONEY
       ,@feeAmountFiatRest DECIMAL(38, 18)
       ,@amountPercent FLOAT = 0
       ,@settlementAmountCoin DECIMAL(38, 18) = 0
       ,@settlementAmounFiat MONEY = 0
       ,@settlementFeeAmount MONEY = 0
       ,@settlementId INT;

    --we do not check amount. maybe we should remove old record if we called with a different amount
    --but this should not happen
    SELECT @settlementId = rps.id
       ,@settlementAmountCoin = rps.amountCoin
       ,@settlementFeeAmount = rps.feeAmountFiat
    FROM dbo.reservePoolSettlement rps
    WHERE rps.documentTypeId = @documentTypeId
          AND rps.documentId = @documentId
          AND rps.walletId = @walletId;

    IF @settlementId IS NOT NULL
    BEGIN
        SELECT @settlementAmountCoin SettlementAmountCoin
           ,@settlementFeeAmount FeeAmountFiat;
        RETURN;
    END;

    SELECT @amountCoinRest = r.AmountCoinRest
       ,@amountFiatRest = r.AmountFiatRest
       ,@feeAmountFiatRest = r.FeeAmountFiatRest
    FROM dbo.v_ReserveSettlement_Rest r WITH (NOEXPAND)
    WHERE r.reserveId = @reserveId
          AND r.walletId = @walletId;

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
            SET @amountPercent = @amountCoin / @amountCoinRest;
            SET @settlementAmountCoin = @amountCoin;
            SET @settlementAmounFiat = @amountFiatRest * @amountPercent;
            SET @settlementFeeAmount = @feeAmountFiatRest * @amountPercent;
        END;

        IF @estimate = 0
        BEGIN
            INSERT INTO dbo.reservePoolSettlement (reserveId, walletId, customerReserveRuleId, isIncome, date, documentTypeId, documentId, amountCoin, amountFiat, feeAmountFiat, feeAmountCoin)
            VALUES (@reserveId, @walletId, 0, 0, GETDATE(), @documentTypeId, @documentId, @settlementAmountCoin, @settlementAmounFiat, @settlementFeeAmount, 0);
        END;
    END;

    SELECT @settlementAmountCoin SettlementAmountCoin
       ,@settlementFeeAmount FeeAmountFiat;
END;



GO

ALTER VIEW [dbo].[v_ReserveSettlement_Rest]
WITH SCHEMABINDING 
AS
SELECT st.reserveId, st.walletId, SUM(st.amountCoin * CASE WHEN st.IsIncome = 1 THEN 1.0 ELSE - 1.0 END) AS AmountCoinRest, SUM(st.amountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS AmountFiatRest, 
             SUM(st.feeAmountFiat * CASE WHEN st.IsIncome = 1 THEN 1 ELSE - 1 END) AS FeeAmountFiatRest, COUNT_BIG(*) AS cb, crw.coinCode, crw.network
FROM   dbo.reservePoolSettlement AS st INNER JOIN
             dbo.customerReserveWallet AS crw ON st.walletId = crw.id
GROUP BY st.walletId, st.reserveId, crw.coinCode, crw.network


GO
CREATE UNIQUE CLUSTERED INDEX [IX_v_ReserveSettlement_Rest] ON [dbo].[v_ReserveSettlement_Rest] ([reserveId], [walletId], [coinCode], [network]) ON [PRIMARY]
GO



CREATE OR ALTER PROCEDURE [dbo].[spSaveAuditLog] @TableName AS VARCHAR(128), @columnsUpdated AS VARBINARY(1)
AS

DECLARE @bit INT ,
       @field INT ,
	   @fieldid INT,
       @maxfield INT ,
       @char INT ,
       @fieldname VARCHAR(128) ,
       @PKCols VARCHAR(1000) ,
       @sql NVARCHAR(2000), 
       @UpdateDate VARCHAR(21) ,
       @UserName VARCHAR(128) ,
       @Type CHAR(1) ,
       @PKSelect VARCHAR(1000)

SET NOCOUNT ON;

IF EXISTS (SELECT * FROM sys.columns c WHERE c.name='updateBy' AND c.object_id=OBJECT_ID(@TableName))
BEGIN
	SET @sql ='IF EXISTS (SELECT * FROM #ins)
		SELECT @UserName = updateBy FROM #ins
	ELSE
		SELECT @UserName = updateBy FROM #del'
	exec sp_executeSQl @sql, N'@UserName varchar(128) output', @UserName output
END

IF (@UserName IS NULL OR @UserName = '')
	SELECT @UserName = SYSTEM_USER

SELECT @UpdateDate = CONVERT (NVARCHAR(30),GETDATE(),126)

-- Action
IF EXISTS (SELECT * FROM #ins )
       IF EXISTS (SELECT * FROM #del )
               SELECT @Type = 'U'
       ELSE
               SELECT @Type = 'I'
ELSE
       SELECT @Type = 'D'

-- get list of columns
-- SELECT * INTO #ins FROM inserted
-- SELECT * INTO #del FROM deleted


-- Get primary key columns for full outer join
SELECT @PKCols = COALESCE(@PKCols + ' and', ' on') + ' i.' + c.COLUMN_NAME + ' = d.' + c.COLUMN_NAME
       FROM    INFORMATION_SCHEMA.TABLE_CONSTRAINTS pk ,
              INFORMATION_SCHEMA.KEY_COLUMN_USAGE c
       WHERE   pk.TABLE_NAME = @TableName
       AND     CONSTRAINT_TYPE = 'PRIMARY KEY'
       AND     c.TABLE_NAME = pk.TABLE_NAME
       AND     c.CONSTRAINT_NAME = pk.CONSTRAINT_NAME

-- Get primary key select for insert
SELECT @PKSelect = COALESCE(@PKSelect+'+','') + '''<' + COLUMN_NAME + '=''+convert(varchar(100), coalesce(i.' + COLUMN_NAME +',d.' + COLUMN_NAME + '))+''>''' 
       FROM    INFORMATION_SCHEMA.TABLE_CONSTRAINTS pk ,
               INFORMATION_SCHEMA.KEY_COLUMN_USAGE c
       WHERE   pk.TABLE_NAME = @TableName
       AND     CONSTRAINT_TYPE = 'PRIMARY KEY'
       AND     c.TABLE_NAME = pk.TABLE_NAME
       AND     c.CONSTRAINT_NAME = pk.CONSTRAINT_NAME

IF @PKCols IS NULL
BEGIN
       RAISERROR('no PK on table %s', 16, -1, @TableName)
       RETURN
END

SELECT  @field = 0, 
       @maxfield = MAX(ORDINAL_POSITION) 
       FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @TableName
WHILE @field < @maxfield
BEGIN
		SELECT @field = MIN(ORDINAL_POSITION)
		FROM INFORMATION_SCHEMA.COLUMNS
		WHERE TABLE_NAME = @TableName
			AND ORDINAL_POSITION > @field
			AND COLUMN_NAME not in ('updateDate','updateBy')
		--AND DATA_TYPE NOT IN ('IMAGE', 'DATETIME')

		SELECT @fieldname = COLUMN_NAME from INFORMATION_SCHEMA.COLUMNS
		WHERE TABLE_NAME = @TableName
			AND ORDINAL_POSITION = @field
		--AND DATA_TYPE NOT IN ('IMAGE', 'DATETIME')

		SELECT @fieldid = COLUMNPROPERTY(OBJECT_ID('dbo.'+@TableName), @fieldname, 'ColumnID')
		select @bit = (@fieldid - 1 )% 8 + 1
		select @bit = power(2,@bit - 1)
		select @char = ((@fieldid - 1) / 8) + 1
		if substring(@columnsUpdated,@char, 1) & @bit > 0 or @Type in ('I','D')

       BEGIN

               SELECT @fieldname = COLUMN_NAME 
                       FROM INFORMATION_SCHEMA.COLUMNS 
                       WHERE TABLE_NAME = @TableName 
						AND ORDINAL_POSITION = @field
               SELECT @sql = 'insert globalStaffingAudit.dbo.Audit (    Type, 
								   TableName, 
								   PK, 
								   FieldName, 
								   OldValue, 
								   NewValue, 
								   UpdateDate, 
								   UserName)
							select ''' + @Type + ''',''' 
								   + @TableName + ''',' + @PKSelect
								   + ',''' + @fieldname + ''''
								   + ',convert(varchar(1000),d.' + @fieldname + ')'
								   + ',convert(varchar(1000),i.' + @fieldname + ')'
								   + ',''' + @UpdateDate + ''''
								   + ',''' + ISNULL(@UserName, '-1') + ''''
								   + ' from #ins i full outer join #del d'
								   + @PKCols
								   + ' where i.' + @fieldname + ' <> d.' + @fieldname 
								   + ' or (i.' + @fieldname + ' is null and  d.'
															+ @fieldname
															+ ' is not null)' 
								   + ' or (i.' + @fieldname + ' is not null and  d.' 
															+ @fieldname
															+ ' is null)' 
               EXEC (@sql)

			   if @Type = 'I' or @Type = 'D' --for insert or delete, add only single entry
					break
       END
END


GO


CREATE OR ALTER TRIGGER [dbo].[trConsolidationTransaction]
ON [dbo].[consolidationTransaction]
AFTER UPDATE, DELETE, INSERT
AS

DECLARE @TableName VARCHAR(128)
   ,@columnsUpdated AS VARBINARY(1);

SET NOCOUNT ON;

SELECT @TableName = OBJECT_NAME(parent_object_id) 
             FROM sys.objects 
             WHERE sys.objects.name = OBJECT_NAME(@@PROCID)

SELECT * INTO #ins FROM inserted;
SELECT * INTO #del FROM deleted;
SELECT @columnsUpdated = COLUMNS_UPDATED();
EXEC spSaveAuditLog @TableName, @columnsUpdated


GO


