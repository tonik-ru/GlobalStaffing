ALTER proc [dbo].[spGetCustomerApps]
@customerID int,
@bbLookup bit = NULL,
@wyreLookup BIT = NULL
as
	if @bbLookup = 1 
	begin
		select a.id
			,a.customerID 
			,a.bankID
			,isnull(a.bankName,'USDC') 'bankName'
			,a.secretKeyID 
			,a.bbWallet
			,a.bbSecretKeyID
			,t.bbCoinCode
		from customerApp  a
			inner join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
		where a.deleteDate is null and (secretKeyID is not null or bbSecretKeyID is not null) and exchangeID is null and apiKey is null
	END
    ELSE IF @wyreLookup = 1
	BEGIN
		SELECT a.id
			,a.customerID 
			,a.bankID AS Address
			,a.bankName AS CoinCode
			,a.secretKeyID
			,a.providerId
			,a.providerData
			,a.network
		FROM customerApp  a
		WHERE a.deleteDate IS NULL AND a.providerId = 1 AND a.providerData IS NOT NULL 
    END
	else
	begin
		declare @runBatch bit
		select @runBatch = isnull(runbatch,0) from customer where id = @customerID 

		select acc.*,
			a.[id]
			,a.[customerID]
			,a.groupID 
			,a.recreateInterval
			,a.recreateCheckDate 
			,a.[name]
			,[exchangeID]
			,[apiKey]
			,a.[secretKeyID]
			,[signerKeyID]
			,[bankID]
			,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
			,a.network
			,a.[plaidID]
			,cardExternalID 
			,wyreUserID 
			,[proxyID]
			,[createDate]
			,a.[deleteDate]
			,a.[updateDate]
			,a.[updateBy]
			,[locked]
			,[lockedType]
			,autoReplinish 
			,autoReplinishMinTrigger
			,autoReplinishAmount
			,archiveDate 
		
			,investTypeID
			,investAccountID
			,investAccessKey
			,investSecretKeyID
			,investUsername
			,investPassword

			,multisig
			,useIntermediate
			,clearGas
			,a.tag
			,a.bbWallet
			,a.bbSecretKeyID
			,a.secretKeyExposedDate
			,a.secretKeyExposedBy
			,t.bbCoinCode
			,a.forwardToGroupID
			,isnull(t2.isCredit,0) isCredit
			,a.providerId
			,a.providerData
		from customerApp  a
			left join (select distinct appGroupID from customerAccount where typeID = 1 and deleteDate is null) as acc on a.groupID = acc.appGroupID 
			left join etherToken t on a.bankName = t.coinCode and a.network=t.network and isnull(bbWallet,'') !=''
			left join etherToken t2 on a.bankName = t2.coinCode and a.network=t2.network
		where a.deleteDate is null
		and ((@runBatch = 1 and acc.appGroupID is not null) or (@runBatch = 0 and a.customerID = @customerID))
		and a.archiveDate is null
		order by network desc --for multi-coin wallet network will be empty and not the first one in the list

		--dependancies
		select a.id, p.name, 1 'type'
		from customerApp  a inner join destinationProfile p on p.withdrawAppID =a.id
		where a.deleteDate is null and p.deleteDate is null
		and ((@runBatch = 1 and 0=1) or (@runBatch = 0 and a.customerID = @customerID))
		and a.archiveDate is null
		union
		select a.id, acc.name, 2 'type'
		from customerApp  a inner join customerAccount acc on acc.appGroupID = a.groupID   
		where a.deleteDate is null and acc.deleteDate is null
		and ((@runBatch = 1 and acc.typeID=1) or (@runBatch = 0 and a.customerID = @customerID))
		--and a.customerID = @customerID
		and a.archiveDate is null
		union
		select a.id, cast(d.frequency as nvarchar(50)), 3 'type'
		from customerApp  a inner join depositSchedule d on d.fromGroupAppID = a.groupID or d.toGroupAppID = a.groupID    
		where a.deleteDate is null and d.deleteDate is null
		and ((@runBatch = 1 and 0=1) or (@runBatch = 0 and a.customerID = @customerID))
		and a.archiveDate is null

		--floating wallet archived apps
		select a.id
			,a.groupID
			,a.name
			,[bankID]
			,a.secretKeyID 
			,'bankName' = case when bankName is null and exchangeID is null then 'USDC' else [bankName] end
			,[createDate]
			,archiveDate 
			,archiveScanDate
			,archiveLastTransferDate  
		from customerApp a
		where a.deleteDate is null
		and a.customerID = @customerID
		and a.archiveDate is not null
	end

GO

