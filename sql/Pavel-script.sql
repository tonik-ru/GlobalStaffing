if not exists(select top 1 1 from sys.tables where name = 'consolidationLosses')
	create table consolidationLosses (
		id int IDENTITY(1,1) primary key,
		dt datetime not null,
		consolidationID int null,
		transactionID int null,
		reserveID int not null,
		lossAmount money not null,
		bbBookID int null,
		considered bit not null DEFAULT(0)
		)
go

create or alter procedure spGetConsolidationLosses
as
	select * from consolidationLosses 
	where considered =0
go

create or alter procedure spSaveConsolidationLosses
	@id int=-1,
	@consolidationID int=null,
	@transactionID int=null,
	@bbBookID int=null,
	@considered bit=0,
	@consideredIDs varchar(max)=null,
	@reserveID int,
	@amount money
as
	if @id<=0
	begin
		begin transaction
		insert consolidationLosses(
			dt,
			consolidationID,
			transactionID,
			reserveID,
			lossAmount,
			bbBookID,
			considered)
		select
			getdate(),
			@consolidationID,
			@transactionID,
			@reserveID,
			@amount,
			@bbBookID,
			@considered;
		select SCOPE_IDENTITY() id
		if @consideredIDs is not null
			update consolidationLosses
			set considered=1
			where id in (select value from string_split(@consideredIDs,','))
		commit transaction
	end
	else
	begin
		update consolidationLosses
		set consolidationID = isnull(@consolidationID,consolidationID),
			transactionID = isnull(@transactionID,transactionID),
			reserveID = @reserveID, 
			lossAmount = @amount,
			bbBookID = isnull(@bbBookID,bbBookID),
			considered = @considered 
		where id=@id
		select id from consolidationLosses where id=@id
	end
go
create or ALTER PROCEDURE [dbo].[spConfirmConsolidationTransactionV2] @id INTEGER
AS
BEGIN
    DECLARE @confirmStatus INT
	   ,@ctConfirmStatus INT
       ,@transactionID INT
       ,@feeAmountFiat MONEY
	   ,@tokenId INT
	   ,@direction SMALLINT
	   ,@splitAmount INT
	   ,@toWalletId INT;

    SELECT @confirmStatus = tx.confirmStatus
       ,@transactionID = ct.transactionId
	   ,@ctConfirmStatus = ct.confirmStatus
	   ,@toWalletId = ct.toWalletId
    FROM dbo.consolidationTransaction ct
        INNER JOIN dbo.transactions tx ON tx.id = ct.transactionId
    WHERE ct.id = @id;

	if @confirmStatus =2 and not exists(select top 1 1 from consolidationLosses where consolidationID=@id)
	begin
		
		insert consolidationLosses(dt,consolidationID,transactionID,reserveID,lossAmount,considered)
		select getdate(),c.id,t.id,c.reserveID,isnull(t.toAmountFiat,0) + isnull(f.spent,0) - isnull(t.fromAmountFiat,0),0
		from consolidationTransaction c 
		inner join transactions t on c.transactionId =t.id
		left outer join (select transactionID, sum(spent) spent from transactionFees group by transactionID) f on f.transactionID = t.id
		where c.id=@id

	end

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

    IF @confirmStatus = 2 AND @toWalletId > 0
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
