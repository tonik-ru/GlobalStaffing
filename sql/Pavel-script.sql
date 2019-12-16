if not exists(select top 1 1 from sys.columns where object_id=object_id('intermediateTransaction') and name ='transactionType')
	alter table intermediateTransaction ADD transactionType tinyint null
go
ALTER proc [dbo].[spGetIntermediateTransaction]
	@customerID int,
	@parentTransactionID int,
	@getAll bit=0
as
	select * from intermediateTransaction
	where customerID = @customerID and parentTransactionID = @parentTransactionID 
		and (@getAll =1 or isnull(transactionType,0) =0)
GO
ALTER proc [dbo].[spSaveIntermediateTransaction]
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
	@accountingID int = NULL,
	@transactionType tinyint = null
as
	if @id<=0
	begin
		insert intermediateTransaction(customerID,destinationProfileID,intermediateProfileID,parentTransactionID,dt,amount,txID,confirmStatus,accountingSyncDate,accountingError,accountingID,transactionType)
		select @customerID,@destinationProfileID,@intermediateProfileID,@parentTransactionID,@dt,@amount,@txID,@confirmStatus,@accountingSyncDate,@accountingError,@accountingID,@transactionType 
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
				accountingID  = ISNULL(@accountingID,accountingID),
				transactionType = isnull(@transactionType,transactionType)
			where id=@id
			select id from intermediateTransaction where id=@id
		end
GO
ALTER proc [dbo].[spGetIntermediateProfile]
	@id int
as
	select * from intermediateProfile where @id<=0 or id=@id
GO
if not exists(select top 1 1 from sys.tables where name='intermediateBalance')
	CREATE TABLE dbo.intermediateBalance
	(
	profileID int NOT NULL,
	coinCode nvarchar(50) NOT NULL,
	balance money NOT NULL,
	CONSTRAINT PK_intermediateBalance PRIMARY KEY CLUSTERED 
	(
	profileID,
	coinCode
	) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	)  ON [PRIMARY]
GO
if exists(select top 1 1 from sys.procedures where name='spSaveIntermediateBalance')
	drop proc spSaveIntermediateBalance
GO
create proc spSaveIntermediateBalance
	@profileID int,
	@coinCode nvarchar(50),
	@balance money
AS
	declare @cnt int=0
	update intermediateBalance
	set balance=@balance
	where profileID=@profileID and coinCode=@coinCode
	select @cnt = @@rowcount

	if @cnt=0
		insert intermediateBalance(profileID,coinCode,balance) select @profileID,@coinCode,@balance
GO