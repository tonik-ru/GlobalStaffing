if exists(select top 1 1 from sys.procedures where name='spGetRandomIntermediateProfile')
	drop proc spGetRandomIntermediateProfile
GO
create proc spGetRandomIntermediateProfile
	@customerID int
as
	select top 1 * from intermediateProfile
	where id not in(
		select intermediateProfileID
		from intermediateTransaction
		where customerID = @customerID and dt>DATEADD(m,-1,getdate()))
	order by newid()
GO
if exists(select top 1 1 from sys.procedures where name='spUpdateIntermediateProfile')
	drop proc spUpdateIntermediateProfile
go
create proc spUpdateIntermediateProfile
	@id int,
	@entryWallet nvarchar(50),
	@privateKeyID nvarchar(500)
as
	select id from intermediateProfile where id = @id and privateKeyID is null
	update intermediateProfile set entryWallet = @entryWallet, privateKeyID= @privateKeyID
	where id = @id and privateKeyID is null
GO
if exists(select top 1 1 from sys.procedures where name='spSaveIntermediateTransaction')
	drop proc spSaveIntermediateTransaction
go
create proc spSaveIntermediateTransaction
	@id int,
	@customerID int = NULL,
	@destinationProfileID int = NULL,
	@intermediateProfileID int = NULL,
	@parentTransactionID int = NULL,
	@dt datetime = NULL,
	@amount decimal(38, 18) = NULL,
	@txID nvarchar(300) = NULL,
	@confirmStatus tinyint = NULL,
	@accountingSyncDate datetime = NULL,
	@accountingError nvarchar(max) = NULL,
	@accountingID int = NULL
as
	if @id<=0
	begin
		insert intermediateTransaction(customerID,destinationProfileID,intermediateProfileID,parentTransactionID,dt,amount,txID,confirmStatus,accountingSyncDate,accountingError,accountingID)
		select @customerID,@destinationProfileID,@intermediateProfileID,@parentTransactionID,@dt,@amount,@txID,@confirmStatus,@accountingSyncDate,@accountingError,@accountingID 
		select SCOPE_IDENTITY() id
	end
	else
		if @customerID is null
		begin
			delete from intermediateTransaction  where id=@id
			select @id id
		end
		else
		begin
			update intermediateTransaction
			set customerID = @customerID,
				destinationProfileID  = ISNULL(@destinationProfileID,destinationProfileID),
				intermediateProfileID  = ISNULL(@intermediateProfileID,intermediateProfileID),
				parentTransactionID  = ISNULL(@parentTransactionID,parentTransactionID),
				dt  = ISNULL(@dt,dt),
				amount  = ISNULL(@amount,amount),
				txID  = ISNULL(@txID,txID),
				confirmStatus  = ISNULL(@confirmStatus,confirmStatus),
				accountingSyncDate  = ISNULL(@accountingSyncDate,accountingSyncDate),
				accountingError  = @accountingError,
				accountingID  = ISNULL(@accountingID,accountingID)
			where id=@id
			select id from intermediateTransaction where id=@id
		end
GO
if exists(select top 1 1 from sys.procedures where name='spGetIntermediateProfile')
	drop proc spGetIntermediateProfile
go
create proc spGetIntermediateProfile
	@id int
as
	select * from intermediateProfile where id=@id
GO
if exists(select top 1 1 from sys.procedures where name='spGetIntermediateTransaction')
	drop proc spGetIntermediateTransaction
GO
create proc spGetIntermediateTransaction
	@customerID int,
	@parentTransactionID int
as
	select * from intermediateTransaction
	where customerID = @customerID and parentTransactionID = @parentTransactionID 
GO
if exists(select top 1 1 from sys.tables where name='intermediateTransaction')
	drop table [dbo].[intermediateTransaction]
go
CREATE TABLE [dbo].[intermediateTransaction](
	[id] [int] IDENTITY(1,1) NOT NULL PRIMARY KEY,
	[customerID] [int] NULL,
	[destinationProfileID] [int] NULL,
	[intermediateProfileID] [int] NULL,
	[parentTransactionID] [int] NULL,
	[dt] [datetime] NULL,
	[amount] [decimal](38, 18) NULL,
	[txID] [nvarchar](300) NULL,
	[confirmStatus] [tinyint] NULL,
	[accountingSyncDate] [datetime] NULL,
	[accountingError] [nvarchar](max) NULL,
	[accountingID] [int] NULL
)
GO
ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_customer] FOREIGN KEY([customerID])
REFERENCES [dbo].[customer] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_customer]
GO

ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_destinationProfile] FOREIGN KEY([destinationProfileID])
REFERENCES [dbo].[destinationProfile] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_destinationProfile]
GO

ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_intermediateProfile] FOREIGN KEY([intermediateProfileID])
REFERENCES [dbo].[intermediateProfile] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_intermediateProfile]
GO

ALTER TABLE [dbo].[intermediateTransaction]  WITH CHECK ADD  CONSTRAINT [FK_intermediateTransaction_transactions] FOREIGN KEY([parentTransactionID])
REFERENCES [dbo].[transactions] ([id])
GO

ALTER TABLE [dbo].[intermediateTransaction] CHECK CONSTRAINT [FK_intermediateTransaction_transactions]
GO
