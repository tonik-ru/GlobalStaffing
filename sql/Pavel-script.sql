
/* To prevent any potential data loss issues, you should review this script in detail before running it outside the context of the database designer.*/
BEGIN TRANSACTION
SET QUOTED_IDENTIFIER ON
SET ARITHABORT ON
SET NUMERIC_ROUNDABORT OFF
SET CONCAT_NULL_YIELDS_NULL ON
SET ANSI_NULLS ON
SET ANSI_PADDING ON
SET ANSI_WARNINGS ON
COMMIT
BEGIN TRANSACTION
GO
ALTER TABLE dbo.transactionDetails
	DROP CONSTRAINT FK_transactionDetails_reserveTransactions
GO
ALTER TABLE dbo.reserveTransactions SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
BEGIN TRANSACTION
GO
ALTER TABLE dbo.transactionDetails
	DROP CONSTRAINT FK_transactionDetails_intermediateTransaction
GO
ALTER TABLE dbo.intermediateTransaction SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
BEGIN TRANSACTION
GO
ALTER TABLE dbo.transactionDetails
	DROP CONSTRAINT FK_transactionDetails_transactions
GO
ALTER TABLE dbo.transactions SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
BEGIN TRANSACTION
GO
CREATE TABLE dbo.Tmp_transactionDetails
	(
	id int NOT NULL IDENTITY (1, 1),
	transactionID int NULL,
	intermediateID int NULL,
	reserveID int NULL,
	dt datetime NULL,
	txID nvarchar(300) NULL,
	rawTx nvarchar(MAX) NULL,
	fromWallet nvarchar(50) NULL,
	toWallet nvarchar(50) NULL,
	fromCoinCode nvarchar(20) NULL,
	fromAmount decimal(38, 18) NULL,
	gasLimit decimal(38, 0) NULL,
	gasPrice decimal(38, 0) NULL,
	nonce decimal(38, 0) NULL,
	isGas bit NULL
	)  ON [PRIMARY]
	 TEXTIMAGE_ON [PRIMARY]
GO
ALTER TABLE dbo.Tmp_transactionDetails SET (LOCK_ESCALATION = TABLE)
GO
SET IDENTITY_INSERT dbo.Tmp_transactionDetails ON
GO
IF EXISTS(SELECT * FROM dbo.transactionDetails)
	 EXEC('INSERT INTO dbo.Tmp_transactionDetails (id, transactionID, intermediateID, reserveID, dt, txID, rawTx, fromWallet, toWallet, fromCoinCode, fromAmount, gasLimit, gasPrice, nonce, isGas)
		SELECT id, transactionID, intermediateID, reserveID, dt, txID, rawTx, fromWallet, toWallet, fromCoinCode, fromAmount, CONVERT(decimal(38, 0), gasLimit), CONVERT(decimal(38, 0), gasPrice), CONVERT(decimal(38, 0), nonce), isGas FROM dbo.transactionDetails WITH (HOLDLOCK TABLOCKX)')
GO
SET IDENTITY_INSERT dbo.Tmp_transactionDetails OFF
GO
DROP TABLE dbo.transactionDetails
GO
EXECUTE sp_rename N'dbo.Tmp_transactionDetails', N'transactionDetails', 'OBJECT' 
GO
ALTER TABLE dbo.transactionDetails ADD CONSTRAINT
	PK_transactionDetails PRIMARY KEY CLUSTERED 
	(
	id
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

GO
CREATE NONCLUSTERED INDEX IX_transactionTransactionID ON dbo.transactionDetails
	(
	transactionID
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
GO
ALTER TABLE dbo.transactionDetails ADD CONSTRAINT
	FK_transactionDetails_transactions FOREIGN KEY
	(
	transactionID
	) REFERENCES dbo.transactions
	(
	id
	) ON UPDATE  NO ACTION 
	 ON DELETE  NO ACTION 
	
GO
ALTER TABLE dbo.transactionDetails ADD CONSTRAINT
	FK_transactionDetails_intermediateTransaction FOREIGN KEY
	(
	intermediateID
	) REFERENCES dbo.intermediateTransaction
	(
	id
	) ON UPDATE  NO ACTION 
	 ON DELETE  NO ACTION 
	
GO
ALTER TABLE dbo.transactionDetails ADD CONSTRAINT
	FK_transactionDetails_reserveTransactions FOREIGN KEY
	(
	reserveID
	) REFERENCES dbo.reserveTransactions
	(
	id
	) ON UPDATE  NO ACTION 
	 ON DELETE  NO ACTION 
	
GO
COMMIT
GO
ALTER proc [dbo].[spSaveTransactionDetail]	
@transactionID int,
@intermediateID int=NULL,
@reserveID int=NULL,
@txID nvarchar(300),
@rawTx nvarchar(max),
@fromWallet nvarchar(50),
@toWallet nvarchar(50),
@fromCoinCode nvarchar(20),
@fromAmount decimal(38,18),
@gasLimit decimal(38,0),
@gasPrice decimal(38,0),
@nonce decimal(38,0),
@isGas bit = NULL
as

insert into transactionDetails (dt,transactionID,intermediateID,reserveID,txID,rawTx,fromWallet,toWallet,fromCoinCode,fromAmount,gasLimit,gasPrice,nonce,isGas)
select getdate(),
	@transactionID,
	@intermediateID,
	@reserveID,
	@txID,
	@rawTx, 
	@fromWallet,
	@toWallet,
	@fromCoinCode,
	@fromAmount,
	@gasLimit,
	@gasPrice,
	@nonce,
	@isGas     

select * from transactionDetails where id = SCOPE_IDENTITY()
GO