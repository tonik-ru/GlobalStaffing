if not exists(select top 1 1 from sys.columns where name = 'gasWallet' and object_id=object_id('customer'))
	ALTER TABLE customer ADD gasWallet as nvarchar(50) null, gasWalletPrivateKeyID as nvarchar(500) null
GO
create or alter proc spGetAllWallets
as
	select id,customerID,bankID,secretKeyID,providerID,providerData,bbWallet,bankName,network from customerApp
	where deleteDate is null and exchangeID  is null and bankid is not null and apiKey is null and (secretKeyID is not null or bbSecretKeyID is not null) and isnull(investTypeID,0)=0 and isnull(bankname,'')<>''
	union all
	select 'id'=-id,
		'customerID'=id,
		'bankID'= gasWallet,
		'secretKeyID'=gasWalletPrivateKeyID,
		'providerID' = null,
		'providerData' = null,
		'bbWallet' = null,
		'bankName' = 'USDC',
		'network' = 'ETH'
	from customer
	where DATALENGTH(gasWallet)>0 and DATALENGTH(gasWalletPrivateKeyID)>0
GO
