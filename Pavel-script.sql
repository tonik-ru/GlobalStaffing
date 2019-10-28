if exists(select top 1 1 from sys.procedures where name='spGetPendingDepositTransactions')
	drop proc spGetPendingDepositTransactions
GO
create proc spGetPendingDepositTransactions
	@customerID int
as
	select * from depositTransactions dt
	inner join depositSchedule ds on dt.scheduleID = ds.id
	where ds.customerID = @customerID and isnull(dt.confirmStatus,0) >0 and dt.confirmStatus <> 2 and dt.confirmStatus <> 3
GO

if exists(select top 1 1 from sys.procedures where name='spSaveDepositTransaction')
	drop proc spSaveDepositTransaction
GO
create proc spSaveDepositTransaction
	@id int,
	@scheduleID int=null,
    @createDate datetime=null,
    @startingBalance money=null,
    @transferAmount money=null,
    @confirmDate datetime=null,
    @confirmStatus tinyint=null,
    @exchangeTicketID int=null,
    @exchangeState tinyint=null,
    @fromTransactionID nvarchar(300)=null,
    @toTransactionID nvarchar(300)=null
as
	if @id<=0
	begin
		insert depositTransactions (
			scheduleID,
			createDate,
			startingBalance,
			transferAmount,
			confirmDate,
			confirmStatus,
			exchangeTicketID,
			exchangeState,
			fromTransactionID,
			toTransactionID)
		select
			@scheduleID,
			@createDate,
			@startingBalance,
			@transferAmount,
			@confirmDate,
			@confirmStatus,
			@exchangeTicketID,
			@exchangeState,
			@fromTransactionID,
			@toTransactionID
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update depositTransactions 
		set scheduleID = ISNULL(@scheduleID,scheduleID),
			createDate = ISNULL(@createDate,createDate),
			startingBalance = ISNULL(@startingBalance,startingBalance),
			transferAmount = ISNULL(@transferAmount,transferAmount),
			confirmDate = ISNULL(@confirmDate,confirmDate),
			confirmStatus = ISNULL(@confirmStatus,confirmStatus),
			exchangeTicketID = ISNULL(@exchangeTicketID,exchangeTicketID),
			exchangeState = ISNULL(@exchangeState,exchangeState),
			fromTransactionID = ISNULL(@fromTransactionID,fromTransactionID),
			toTransactionID = ISNULL(@toTransactionID,toTransactionID)
		where id = @id
		select id from depositTransactions where id=@id
	end
GO