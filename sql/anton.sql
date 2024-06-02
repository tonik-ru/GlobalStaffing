ALTER TABLE dbo.finalizationTransactions ALTER COLUMN finalizationRawTx NVARCHAR(2048)
GO

ALTER   PROCEDURE [dbo].[spSaveFinalizationTransaction]
	@id INT,
	@parentTransactionId INT = NULL,
	@status TINYINT = NULL,
	@txId NVARCHAR(128) = NULL,
	@coinCode NVARCHAR(10) = NULL,
	@network NVARCHAR(20) = NULL,
	@finalizationTxId NVARCHAR(128) = NULL,
	@finalizationRawTx NVARCHAR(2048) = NULL
AS
BEGIN
	SET NOCOUNT ON;

	IF @id <=0
    BEGIN
		INSERT INTO dbo.finalizationTransactions
		(
			parentTransactionId,
			status,
			txId,
			coinCode,
			network,
			finalizationTxId,
			finalizationRawTx,
			createDate
		)
		VALUES
		(   @parentTransactionId,
			@status,
			@txId,
			@coinCode,
			@network,
			@finalizationTxId,
			@finalizationRawTx,
			GETDATE()
		)

		SELECT @id = SCOPE_IDENTITY();
	END
	ELSE
	BEGIN
        UPDATE dbo.finalizationTransactions SET
			status = ISNULL(@status, status),
			txId = ISNULL(@txid, txid),
			finalizationTxId = ISNULL(@finalizationTxId, finalizationTxId),
			finalizationRawTx = ISNULL(@finalizationRawTx, finalizationRawTx),
			updateDate = GETDATE()
		WHERE id = @id
    END

	SELECT @id AS id
END
