declare @newCoin nvarchar(50) = N'BBWCP'
declare @newName nvarchar(50) = N'BB Wattum Coupon'
declare @newCoinContract nvarchar(128) = N'0xc993608479e9c3ea6ff9d907685f55f97483bd6c'
if not exists(SELECT TOP 1 1 FROM etherToken WHERE coinCode = @newCoin)
begin
	INSERT etherToken (coinCode,network,contractAddress,decimals,isCredit)
	select @newCoin,'BB',@newCoinContract,6,1

	insert customerCoinCode (customerID,coinCode,coinName,network)
	select customerID,@newCoin,@newName,'BB' from (select distinct customerID from customerCoinCode where coincode='BBWCR') c
end
