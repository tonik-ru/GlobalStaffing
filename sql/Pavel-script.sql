create or alter proc spGetAllWallets
as
	select id,customerID,bankID,secretKeyID,providerID,providerData,bbWallet,bankName,network from customerApp
	where deleteDate is null and exchangeID  is null and bankid is not null and apiKey is null and (secretKeyID is not null or bbSecretKeyID is not null) and isnull(investTypeID,0)=0 and isnull(bankname,'')<>''
	union all
	select 'id'=-id,
		'customerID'=id,
		'bankID'= incomingGasWallet,
		'secretKeyID'=incomingGasWalletPKID,
		'providerID' = null,
		'providerData' = null,
		'bbWallet' = null,
		'bankName' = 'USDC',
		'network' = 'ETH'
	from customer
	where DATALENGTH(incomingGasWallet)>0 and DATALENGTH(incomingGasWalletPKID)>0
GO