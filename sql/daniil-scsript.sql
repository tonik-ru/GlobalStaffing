<<<<<<< .mine
﻿||||||| .r7342
﻿USE [gs-prod]
GO
/****** Object:  StoredProcedure [dbo].[spGetBBCoinBook]    Script Date: 28.07.2023 13:49:05 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
ALTER PROCEDURE [dbo].[spGetBBCoinBook]
	@id BIGINT = NULL
   ,@customerID int = NULL
   ,@parentTransactionID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@opCode TINYINT = NULL
   ,@opTxId NVARCHAR(300) = NULL
   ,@resolveBurnByMint BIT = 0
   ,@status int = NULL
   ,@requestID int = NULL
AS
BEGIN
	IF @resolveBurnByMint = 1
		SELECT bb.* FROM dbo.bbCoinBook bm
		INNER JOIN dbo.bbCoinBook bb ON bb.parentTransactionID = bm.parentTransactionID AND bb.opCode = 2
		WHERE bm.opTxId = @opTxId;
	ELSE
		SELECT *
		FROM bbCoinBook
		WHERE (@id IS NOT NULL AND id = @id)
			  OR
			   ((@customerID IS NULL OR @customerID = customerID)
				AND (@parentTransactionID IS NULL OR @parentTransactionID = parentTransactionID)
				AND (@opCode IS NULL OR @opCode = opCode)
				AND (@txID IS NULL OR @txID = txID)
				AND (@opTxId IS NULL OR @opTxId = opTxId)
				AND (@status IS NULL OR @status = confirmStatus)
				AND (@requestID IS NULL OR @requestID = requestID));
END;
GO


IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'bbCoinBook'
               AND COLUMN_NAME = 'requestID')
BEGIN
    ALTER TABLE bbCoinBook
    ADD requestID nvarchar(300);
END
GO

ALTER PROCEDURE [dbo].[spSaveBBCoinBook] @id BIGINT
   ,@customerID INT = NULL
   ,@createDate DATETIME = NULL
   ,@opCode TINYINT = NULL
   ,@coinCode NVARCHAR(20) = NULL
   ,@address NVARCHAR(50) = NULL
   ,@amount DECIMAL(38, 18) = NULL
   ,@taskID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@confirmStatus TINYINT = 1
   ,@parentTransactionID INT = NULL
   ,@opTxId NVARCHAR(300) = NULL
   ,@requestID NVARCHAR(300) = NULL
AS
BEGIN
	if @id <= 0
		select top 1 @id=id from bbCoinBook where @opCode=opCode and (@requestID =requestID or (@customerID =customerID and @txid=txID and [address] = @address))
    IF @id <= 0
    BEGIN
        INSERT INTO dbo.bbCoinBook (customerID, createDate, opCode, coinCode, [address], amount, taskID, txID, updateDate, confirmStatus, parentTransactionID, opTxId, requestID)
        SELECT @customerID
           ,ISNULL(@createDate, GETDATE())
           ,@opCode
           ,@coinCode
           ,@address
           ,@amount
           ,@taskID
           ,@txID
           ,GETDATE()
           ,@confirmStatus
           ,@parentTransactionID
           ,@opTxId
           ,@requestID;
        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN
        UPDATE dbo.bbCoinBook
        SET confirmStatus = ISNULL(@confirmStatus, confirmStatus)
           ,opTxId = ISNULL(@opTxId, opTxId)
           ,taskID = ISNULL(@taskID, taskID)
        WHERE id = @id;
    END;

    SELECT @id id;
END=======
﻿USE [gs-prod]
GO
/****** Object:  StoredProcedure [dbo].[spGetBBCoinBook]    Script Date: 28.07.2023 13:49:05 ******/
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
ALTER PROCEDURE [dbo].[spGetBBCoinBook]
	@id BIGINT = NULL
   ,@customerID int = NULL
   ,@parentTransactionID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@opCode TINYINT = NULL
   ,@opTxId NVARCHAR(300) = NULL
   ,@resolveBurnByMint BIT = 0
   ,@status int = NULL
   ,@requestID nvarchar(300) = NULL
AS
BEGIN
	IF @resolveBurnByMint = 1
		SELECT bb.* FROM dbo.bbCoinBook bm
		INNER JOIN dbo.bbCoinBook bb ON bb.parentTransactionID = bm.parentTransactionID AND bb.opCode = 2
		WHERE bm.opTxId = @opTxId;
	ELSE
		SELECT *
		FROM bbCoinBook
		WHERE (@id IS NOT NULL AND id = @id)
			  OR
			   ((@customerID IS NULL OR @customerID = customerID)
				AND (@parentTransactionID IS NULL OR @parentTransactionID = parentTransactionID)
				AND (@opCode IS NULL OR @opCode = opCode)
				AND (@txID IS NULL OR @txID = txID)
				AND (@opTxId IS NULL OR @opTxId = opTxId)
				AND (@status IS NULL OR @status = confirmStatus)
				AND (@requestID IS NULL OR @requestID = requestID));
END;
GO


IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS
               WHERE TABLE_NAME = 'bbCoinBook'
               AND COLUMN_NAME = 'requestID')
BEGIN
    ALTER TABLE bbCoinBook
    ADD requestID nvarchar(300);
END
GO

ALTER PROCEDURE [dbo].[spSaveBBCoinBook] @id BIGINT
   ,@customerID INT = NULL
   ,@createDate DATETIME = NULL
   ,@opCode TINYINT = NULL
   ,@coinCode NVARCHAR(20) = NULL
   ,@address NVARCHAR(50) = NULL
   ,@amount DECIMAL(38, 18) = NULL
   ,@taskID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@confirmStatus TINYINT = 1
   ,@parentTransactionID INT = NULL
   ,@opTxId NVARCHAR(300) = NULL
   ,@requestID NVARCHAR(300) = NULL
AS
BEGIN
	if @id <= 0
		select top 1 @id=id from bbCoinBook where @opCode=opCode and (@requestID =requestID or (@customerID =customerID and @txid=txID and [address] = @address))
    IF @id <= 0
    BEGIN
        INSERT INTO dbo.bbCoinBook (customerID, createDate, opCode, coinCode, [address], amount, taskID, txID, updateDate, confirmStatus, parentTransactionID, opTxId, requestID)
        SELECT @customerID
           ,ISNULL(@createDate, GETDATE())
           ,@opCode
           ,@coinCode
           ,@address
           ,@amount
           ,@taskID
           ,@txID
           ,GETDATE()
           ,@confirmStatus
           ,@parentTransactionID
           ,@opTxId
           ,@requestID;
        SELECT @id = SCOPE_IDENTITY();
    END;
    ELSE
    BEGIN
        UPDATE dbo.bbCoinBook
        SET confirmStatus = ISNULL(@confirmStatus, confirmStatus)
           ,opTxId = ISNULL(@opTxId, opTxId)
           ,taskID = ISNULL(@taskID, taskID)
        WHERE id = @id;
    END;

    SELECT @id id;
END>>>>>>> .r7345
