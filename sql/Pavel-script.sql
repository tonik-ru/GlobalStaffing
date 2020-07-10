if exists(select top 1 1 from sys.procedures where name='spGetPendingTransactionsCount')
	drop proc spGetPendingTransactionsCount
GO
create proc spGetPendingTransactionsCount
	@customerID int,
	@fromWallet nvarchar(50)
as
	select count(*) cnt from transactions where customerID =@customerID and confirmStatus in (1,4,5,6,7,8) and fromWallet = @fromWallet 
	-- exclude confirmStatuses 0,2,3 and any not defined also
GO
