if  exists(select top 1 1 from sys.procedures where name = 'spSaveCustomerAccountBalanceResult')
	drop proc spSaveCustomerAccountBalanceResult
GO
create proc spSaveCustomerAccountBalanceResult
	@id int,
	@lastCheckDt datetime,
	@lastError nvarchar(max)=null
as
	update customerAccount 
	set balanceLastCheckDt = @lastCheckDt, 
		balanceLastError = @lastError 
	where id =@id
GO
if exists(select top 1 1 from sys.procedures where name='spSaveCustomerAccountBankBalance')
	drop proc spSaveCustomerAccountBankBalance
GO
create proc spSaveCustomerAccountBankBalance
	@id int,
	@accountID int,
	@createDate datetime,
	@amount money = null,
	@currency nvarchar(10) = null,
	@pending bit = null
as
	if @id<=0
	begin
		insert customerAccountBankBalance (accountID,createDate,amount,currency,pending)
		select @accountID,@createDate,@amount,@currency,@pending
		select SCOPE_IDENTITY() id
	end
	else
	begin
		update customerAccountBankBalance
		set accountID = accountID, 
			createDate = @createDate,
			amount = isnull(@amount,amount),
			currency = isnull(@currency,currency),
			pending = isnull(@pending,pending)
		where id=@id 
		if @@ROWCOUNT >0 
			select @id id
		else
			select 0 id
	end
GO