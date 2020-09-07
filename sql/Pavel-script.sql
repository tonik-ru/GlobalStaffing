if exists (select top 1 1 from sys.procedures where name='spGetTransactionDetails')
	drop proc spGetTransactionDetails
GO
create proc spGetTransactionDetails
	@transactionID int=null,
	@status int=-1
as
	select d.*, t.customerID, t.transactionSpeeed 
	from transactionDetails d
	left join transactions t on d.transactionID = t.id
	where @transactionID is null or @transactionID = transactionID
		and dateadd(dd,3,dt)>getdate()
		and ((@status is null and status is null) or @status = status or @status=-1)
go
if not exists(select top 1 1 from sys.columns where object_id=object_id('transactionDetails') and name = 'pkID')
	ALTER TABLE transactionDetails ADD pkID nvarchar(500) null, skID nvarchar(500) null
go
ALTER proc [dbo].[spSaveTransactionDetail]	
@id int = null,
@transactionID int = null,
@intermediateID int = NULL,
@reserveID int = NULL,
@investID int = NULL,
@txID nvarchar(300) = NULL,
@rawTx nvarchar(max) = NULL,
@fromWallet nvarchar(50) = NULL,
@toWallet nvarchar(50) = NULL,
@fromCoinCode nvarchar(20) = NULL,
@fromAmount decimal(38,0) = NULL,
@gasLimit decimal(38, 0) = NULL,
@gasPrice decimal(38, 0) = NULL,
@nonce decimal(38, 0) = NULL,
@isGas bit = NULL,
@status int = null,
@groupID nvarchar(50) = null,
@pkID nvarchar(500) = null,
@skID nvarchar(500) = null
as

if isnull(@id,0) <= 0
begin
	if @rawTx is null
		THROW 50000,'RawTx must exis',1

	insert into transactionDetails (dt,transactionID,intermediateID,reserveID,investID,txID,rawTx,fromWallet,toWallet,fromCoinCode,fromAmount,gasLimit,gasPrice,nonce,isGas,groupID,pkID,skID)
	select getdate(),
		@transactionID,
		@intermediateID,
		@reserveID,
		@investID,
		@txID,
		@rawTx, 
		@fromWallet,
		@toWallet,
		@fromCoinCode,
		@fromAmount,
		@gasLimit,
		@gasPrice,
		@nonce,
		@isGas,
		@groupID,
		@pkID,
		@skID

	set @id = SCOPE_IDENTITY()

	update transactionDetails set
		status = 1 --cancel 
	from transactionDetails
	where fromWallet = @fromWallet and nonce = @nonce and status is null and id < @id
end
else
	update transactionDetails set 
		status = @status
	where id = @id


if @status is not null
begin
	update transactionDetails set
		status = @status 
	from transactionDetails d inner join (select fromwallet,nonce 
											from transactionDetails 
											where id = @id) as data on d.fromWallet = data.fromWallet and d.nonce = data.nonce 
	where d.status is null
end

select * from transactionDetails where id = @id
