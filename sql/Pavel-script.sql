if exists(select top 1 1 from sys.procedures where name = 'spFindOutgoingTransaction')
	drop proc spFindOutgoingTransaction
GO
create proc spFindOutgoingTransaction
	@customerID int,
    @txID nvarchar(300) = null,
    @from nvarchar(50) = null,
    @to nvarchar(50) = null,
    @coinCode nvarchar(20) = null,
    @amount decimal (38,18) = null,
    @fromDt datetime = null
AS
	if not exists(select top 1 1 from transactions where 
		(@txID is not null and txID = @txID) or 
		(customerID= @customerID and 
		txID is null and 
		createDate >= @fromDt and 
		fromWallet = @from and
		(@amount is null or fromAmount = @amount) and
		(@coinCode is null or fromCoinCode = @coinCode) and 
		confirmStatus in (1,4,5)))
	begin
		select 1 as alert
	end
	else
		select 0 as alert
GO