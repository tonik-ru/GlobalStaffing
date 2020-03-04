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
CREATE TABLE dbo.Tmp_customerReserve
	(
	id int NOT NULL IDENTITY (1, 1),
	name nvarchar(50) NULL
	)  ON [PRIMARY]
GO
ALTER TABLE dbo.Tmp_customerReserve SET (LOCK_ESCALATION = TABLE)
GO
SET IDENTITY_INSERT dbo.Tmp_customerReserve ON
GO
IF EXISTS(SELECT * FROM dbo.customerReserve)
	 EXEC('INSERT INTO dbo.Tmp_customerReserve (id, name)
		SELECT id, name FROM dbo.customerReserve WITH (HOLDLOCK TABLOCKX)')
GO
SET IDENTITY_INSERT dbo.Tmp_customerReserve OFF
GO
ALTER TABLE dbo.customer
	DROP CONSTRAINT FK_customer_customerReserve
GO
ALTER TABLE dbo.customerReserveWallet
	DROP CONSTRAINT FK_customerReserveWallet_customerReserve
GO
DROP TABLE dbo.customerReserve
GO
EXECUTE sp_rename N'dbo.Tmp_customerReserve', N'customerReserve', 'OBJECT' 
GO
ALTER TABLE dbo.customerReserve ADD CONSTRAINT
	PK_customerReserve PRIMARY KEY CLUSTERED 
	(
	id
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

GO
COMMIT
BEGIN TRANSACTION
GO
ALTER TABLE dbo.customerReserveWallet ADD CONSTRAINT
	FK_customerReserveWallet_customerReserve FOREIGN KEY
	(
	reserveID
	) REFERENCES dbo.customerReserve
	(
	id
	) ON UPDATE  NO ACTION 
	 ON DELETE  NO ACTION 
	
GO
ALTER TABLE dbo.customerReserveWallet SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
BEGIN TRANSACTION
GO
ALTER TABLE dbo.customer ADD CONSTRAINT
	FK_customer_customerReserve FOREIGN KEY
	(
	reserveID
	) REFERENCES dbo.customerReserve
	(
	id
	) ON UPDATE  NO ACTION 
	 ON DELETE  NO ACTION 
	
GO
ALTER TABLE dbo.customer SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
GO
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
ALTER TABLE dbo.customerReserveWallet
	DROP CONSTRAINT FK_customerReserveWallet_customerReserve
GO
ALTER TABLE dbo.customerReserve SET (LOCK_ESCALATION = TABLE)
GO
COMMIT
BEGIN TRANSACTION
GO
CREATE TABLE dbo.Tmp_customerReserveWallet
	(
	id int NOT NULL IDENTITY (1, 1),
	reserveID int NULL,
	address nvarchar(50) NULL,
	privateKeyID nvarchar(500) NULL,
	signerKeyID nvarchar(500) NULL,
	coinCode nchar(10) NULL
	)  ON [PRIMARY]
GO
ALTER TABLE dbo.Tmp_customerReserveWallet SET (LOCK_ESCALATION = TABLE)
GO
SET IDENTITY_INSERT dbo.Tmp_customerReserveWallet ON
GO
IF EXISTS(SELECT * FROM dbo.customerReserveWallet)
	 EXEC('INSERT INTO dbo.Tmp_customerReserveWallet (id, reserveID, address, privateKeyID, signerKeyID, coinCode)
		SELECT id, reserveID, address, privateKeyID, signerKeyID, coinCode FROM dbo.customerReserveWallet WITH (HOLDLOCK TABLOCKX)')
GO
SET IDENTITY_INSERT dbo.Tmp_customerReserveWallet OFF
GO
DROP TABLE dbo.customerReserveWallet
GO
EXECUTE sp_rename N'dbo.Tmp_customerReserveWallet', N'customerReserveWallet', 'OBJECT' 
GO
ALTER TABLE dbo.customerReserveWallet ADD CONSTRAINT
	PK_customerReserveWallet PRIMARY KEY CLUSTERED 
	(
	id
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

GO
ALTER TABLE dbo.customerReserveWallet ADD CONSTRAINT
	FK_customerReserveWallet_customerReserve FOREIGN KEY
	(
	reserveID
	) REFERENCES dbo.customerReserve
	(
	id
	) ON UPDATE  NO ACTION 
	 ON DELETE  NO ACTION 
	
GO
COMMIT
GO