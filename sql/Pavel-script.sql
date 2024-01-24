create or alter proc spGetSpreads
	@transactionID int
as
	select * from spreadBook
	where transactionID=@transactionID and coinAmount>=0
GO
