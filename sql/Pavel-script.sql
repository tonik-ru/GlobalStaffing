create or alter function ftIsBalanceGood
(
	@appID int = null,
	@customerID int = null,
	@address nvarchar(100) = null,
	@coinCode nvarchar(50) = null
)
returns @balance TABLE(
	customerID int,
	id int,
	appID int,
	accountID int,
	updateDate datetime,
	blockchainBalance decimal(38,18),
	dbBalance decimal(38,18),
	dbPending decimal(38,18),
	lastTxID int,
	lastBlockNumber bigint,
	isGood bit,
	bankID nvarchar(100),
	bbWallet nvarchar(100),
	bankname nvarchar(50),
	providerId int,
	providerData nvarchar(512)
	)
AS
begin
	if @appID is null and isnull(@address,'')<>'' and isnull(@coinCode,'')<>'' and @customerID is not null
		select @appID = id from customerApp where bankid=@address and bankName = @coinCode and customerID=@customerID

	insert into @balance
	select a.customerID, t.id,t.appID,t.accountID,t.updateDate,t.blockchainBalance,t.dbBalance,t.dbPending,t.lastTxID,t.lastBlockNumber,t.isGood , a.bankID, a.bbWallet, a.bankname, a.providerId, a.providerData
	from customerWalletBalanceTracking t
	inner join (select appID, max(id) maxid from customerWalletBalanceTracking group by appID) m on t.id=m.maxid 
	inner join customerApp a on t.appID = a.id 
	inner join customer c on a.customerID = c.id
	where (@appID is null or a.id=@appID) and c.deleteDate is null and a.deleteDate is null

	return
end
go
create or alter proc spCheckBalanceIsGood
	@badOnly bit = 0, -- set 1 to get issues only
	@appID int = null, -- send appID or all other parameters to get just one customerApp row
	@customerID int = null,
	@address nvarchar(100) = null,
	@coinCode nvarchar(50) = null
AS
	select * 
	from ftIsBalanceGood(@appID,@customerID,@address,@coinCode)
	where @badOnly =0 or isGood =0
	order by customerID, appID 
GO