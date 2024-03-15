if not exists(select top 1 1 from sys.columns where object_id=object_id('config') and name='defiSpreadCollectAmount')
	ALTER TABLE config ADD defiSpreadCollectAmount money null
go
update config set defiSpreadCollectAmount=1000
go
create or alter proc spCheckIntermediateWalletIsBusy
	@wallet nvarchar(50)
as
	select count(*) from intermediateTransaction it inner join transactions t on it.parentTransactionID = t.id
	where it.intermediateWallet = @wallet and t.confirmStatus not in(2,3)
GO