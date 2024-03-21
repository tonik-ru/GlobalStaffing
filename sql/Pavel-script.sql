alter proc spGetSpreads
	@transactionID int=-1,
	@entryType smallint=null 
as
	select * from spreadBook
	where (@entryType is null or entryType=@entryType) and
		(@transactionID=-1 or (transactionID=@transactionID and coinAmount>=0))
GO