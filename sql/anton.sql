ALTER PROCEDURE [dbo].[spGetBBCoinBook]
	@id BIGINT = NULL
   ,@customerID int = NULL
   ,@parentTransactionID INT = NULL
   ,@txID NVARCHAR(300) = NULL
   ,@opCode TINYINT = NULL
   ,@opTxId NVARCHAR(300) = NULL
   ,@resolveBurnByMint BIT = 0
AS
BEGIN
	IF @resolveBurnByMint = 1
		SELECT bb.* FROM dbo.bbCoinBook bm
		INNER JOIN dbo.bbCoinBook bb ON bb.parentTransactionID = bm.parentTransactionID AND bb.opCode = 2
		WHERE bm.opTxId = @opTxId;
	ELSE
		SELECT *
		FROM bbCoinBook
		WHERE (@id IS NOT NULL AND id = @id)
			  OR
			   ((@customerID IS NULL OR @customerID = customerID)
				AND (@parentTransactionID IS NULL OR @parentTransactionID = parentTransactionID)
				AND (@opCode IS NULL OR @opCode = opCode)
				AND (@txID IS NULL OR @txID = txID)
				AND (@opTxId IS NULL OR @opTxId = opTxId));
END;

GO



ALTER   PROCEDURE spGetMinStorageBlocks
AS
BEGIN
    SELECT b.blockchain
       ,MIN(storageLastBlock) AS StorageLastBlock
    FROM customer c
        INNER JOIN vCustomerApp app ON c.id = app.customerID
                                       AND app.bbWallet IS NOT NULL
        INNER JOIN customerAccount acc ON acc.customerID = c.id
                                          AND acc.appGroupID = app.groupID
        INNER JOIN customerCoinCode cc ON cc.customerID = c.id
        INNER JOIN walletBlocks b ON b.customerID = c.id
    WHERE ISNULL(c.runBatch, 0) = 0
          AND app.network = b.blockchain
          AND app.deleteDate IS NULL
          AND app.exchangeID IS NULL
		  AND ISNULL(app.providerId, 0) = 0
    GROUP BY b.blockchain;
END;
GO


ALTER PROC [dbo].[spSaveCustomerApp]
@id int,
@customerID int,
@groupID int,
@recreateInterval tinyint = null,
@recreateCheckDate datetime = null,
@name nvarchar(100) = null,
@exchangeID int = null,
@apiKey nvarchar(600) = null,
@secretKeyID nvarchar(500) = null,
@signerKeyID nvarchar(500)= null,
@bankID nvarchar(100) = null,
@bankName nvarchar(50) = null,
@network nvarchar(20) = null,
@plaidID int = null,
@cardExternalID nvarchar(50) = null,
@wyreUserID nvarchar(50) = null,
@autoreplenish bit = null,
@autoReplinishMinTrigger money = NULL,
@autoReplinishAmount money = NULL,
@proxyID int = null,
@locked bit = null,
@lockedType tinyint = null,
@updateBy int = NULL,
@investTypeID INT = NULL,
@investAccountID NVARCHAR(100) = NULL,
@investAccessKey NVARCHAR(200) = NULL,
@investSecretKeyID NVARCHAR(500) = NULL,
@investUsername NVARCHAR(50) = NULL,
@investPassword NVARCHAR(50) = NULL,
@archiveDate datetime = null,
@archiveScanDate datetime = null,
@archiveLastTransferDate datetime = null,
@useIntermediate tinyint = null,
@clearGas tinyint = null,
@tag nvarchar(255) = null,
@adjustedBalanceCoin decimal(38, 18) = null, --used to adjust balance for newly added wallet
@adjustedBalanceFiat decimal(38, 18) = null, --used to adjust balance for newly added wallet
@bbWallet nvarchar(100) = null,
@bbSecretKeyID nvarchar(500) = null,
@secretKeyExposedDate datetime = null,
@secretKeyExposedBy int = null,
@forwardToGroupID int = null,

@createLinkCustomerID int = NULL,
@providerData NVARCHAR(512) = NULL,
@providerId INT = NULL
as

DECLARE @reseveId INT = 1

if @customerID <= 0
begin
	if exists(select 1 from destinationProfile where deleteDate is null and  withdrawAppID = @id)
		THROW 50000,'Profile exists from selected app',1
	else if exists(select 1 from customerAccount ac inner join customerApp ap on ap.groupID = ac.appGroupID where ac.deleteDate is null and groupID = @groupID)
		THROW 50000,'Account exists from selected app',1 
	else if exists(select 1 from depositSchedule where deleteDate is null and  (fromGroupAppID = @groupID or toGroupAppID = @groupID))
		THROW 50000,'Recurring Deposit exists from selected app',1
	else if  exists(select 1 from transactions where fromGroupID = @groupID or toGroupID = @groupID and confirmStatus not in (2,3))
		THROW 50000,'Cannot remove app while assiciated transaction in progress',1

	update customerApp set 
		deleteDate = getdate(), updateBy = @updateBy
	where groupID = @groupID 
	and deleteDate is null
end
else if @id <= 0
begin
	if exists(select * from customerApp 
						where customerID= @customerID 
						and deleteDate is null 
						and isnull(apiKey,'') = isnull(@apiKey,'') 
						and isnull(bankID,'') = isnull(@bankID,'') 
						and isnull(bankName,'') = isnull(@bankName,'') 
						and isnull(plaidID,0) = isnull(@plaidID,0)
						and isnull(wyreUserID,0) = isnull(@wyreUserID,0))
	begin
		RAISERROR ('Account already exists', 16, 1)
		return -1
	end		

	if isnull(@groupID,0) = 0
	begin
		insert into customerAppGroup (customerID)
		select @customerID

		select @groupID = SCOPE_IDENTITY()
	end

	insert into customerApp (
		customerID,
		name,
		exchangeID,
		apiKey,
		secretKeyID,
		signerKeyID,
		bankID,
		bankName,
		network,
		plaidID,
		cardExternalID, 
		wyreUserID,
		autoReplinish, 
		autoReplinishMinTrigger,
		autoReplinishAmount,
		proxyID,
		locked,
		lockedType,
		createDate,
		updateDate,
		archiveDate,
		updateBy,
		investTypeID,
		investAccountID,
		investAccessKey,
		investSecretKeyID,
		investUsername,
		investPassword,
		groupID,
		recreateInterval,
		useIntermediate,
		clearGas,
		tag,
		bbWallet,
		bbSecretKeyID,
		secretKeyExposedDate,
		secretKeyExposedBy,
		forwardToGroupID,
		providerId,
		providerData
)
	select
		@customerID,
		@name,
		@exchangeID,
		@apiKey,
		@secretKeyID,
		@signerKeyID,
		@bankID,
		@bankName,
		@network,
		@plaidID, 
		@cardExternalID,
		@wyreUserID, 
		@autoreplenish, 
		@autoReplinishMinTrigger,
		@autoReplinishAmount,
		case when @proxyID > 0 then @proxyID else null end,
		@locked,
		@lockedType,
		getdate(),
		GETDATE(),
		@archiveDate,
		@updateBy,
		@investTypeID,
		@investAccountID,
		@investAccessKey,
		@investSecretKeyID,
		@investUsername,
		@investPassword,
		@groupID,
		@recreateInterval,
		@useIntermediate,
		@clearGas,
		@tag,
		@bbWallet,
		@bbSecretKeyID,
		@secretKeyExposedDate, 
		@secretKeyExposedBy,
		@forwardToGroupID,
		@providerId,
		@providerData

	select @id = SCOPE_IDENTITY()

	if @adjustedBalanceCoin > 0
	BEGIN
		SELECT @reseveId = c.reserveID FROM dbo.customer c
		insert into transactions (customerID , fromWallet,toWallet,fromCoinCode,toCoinCode,fromAmount,toAmount,fromAmountFiat,toAmountFiat,type,confirmStatus,confirmDate,txID,createDate,notes,destinationProfileID)
		select  @customerID,'n/a',@bankID,@bankName,@bankName,@adjustedBalanceCoin,@adjustedBalanceCoin,@adjustedBalanceFiat,@adjustedBalanceFiat,1,2,getdate(),'n/a','1/1/2019','auto ledger adjustment',
				(select top 1 id from destinationProfile where customerID=@customerID and profileType =1 and incomingTransfer =1)   
	end

	if @bbWallet != '' and ((ISNULL(@bbSecretKeyID,'') != '' and isnull(@secretKeyID,'') != '') )
		insert customerReserveWallet ( reserveID,address,privateKeyID,signerKeyID,coinCode,network,walletData, providerId)
		select @reseveId, @bankID, @secretKeyID, @signerKeyID, @bankName, @network, @providerData, @providerId

	if @createLinkCustomerID > 0
	begin
		declare @cName nvarchar(100), @vendorAddressID int
		select @cName = name from customer where id = @customerID 
		insert into customerAddress(customerID, company, name,createDate,type,linkedCustomerID) 
		select @createLinkCustomerID,'client Service - ' + @cName,'client Service - ' + @cName,getdate(),1,@customerID

		select @vendorAddressID = SCOPE_IDENTITY()

		insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
		select @createLinkCustomerID,@vendorAddressID,1,'client ' + @cName + ' - ' + @name,@bbWallet,@bankName,getdate(),@bbWallet
	end
end
else
begin
	update customerApp set
		name = isnull(@name,name),
		exchangeID = isnull(@exchangeID,exchangeID),
		apiKey = isnull(@apiKey,apiKey),
		secretKeyID = isnull(@secretKeyID,secretKeyID),
		signerKeyID = isnull(@signerKeyID,signerKeyID),
		bankID = isnull(@bankID,bankID),
		bankName = isnull(@bankName,bankName),
		network = isnull(@network,network),
		plaidID = isnull(@plaidID,plaidID), 
		cardExternalID = isnull(@cardExternalID,cardExternalID),
		wyreUserID = isnull(@wyreUserID,wyreUserID),
		autoReplinish = isnull(@autoreplenish,autoReplinish),
		autoReplinishMinTrigger = isnull(@autoReplinishMinTrigger,autoReplinishMinTrigger),
		autoReplinishAmount = isnull(@autoReplinishAmount,autoReplinishAmount),
		proxyID = isnull(@proxyID,case when @proxyID = 0 then null else proxyID end),
		investTypeID = ISNULL(@investTypeID,investTypeID),
		investAccountID = ISNULL(@investAccountID,investAccountID),
		investAccessKey = ISNULL(@investAccessKey,investAccessKey),
		investSecretKeyID = ISNULL(@investSecretKeyID,investSecretKeyID),
		investUsername = ISNULL(@investUsername,investUsername),
		investPassword = ISNULL(@investPassword,investPassword),
		recreateInterval = isnull(@recreateInterval,recreateInterval),	
		recreateCheckDate = isnull(@recreateCheckDate,recreateCheckDate),
		useIntermediate = isnull(@useIntermediate,useIntermediate),
		clearGas = isnull(@clearGas,clearGas), 
		tag = isnull(@tag,tag),
		archiveDate = ISNULL (@archiveDate,archiveDate),
		archiveScanDate = isnull(@archiveScanDate, archiveScanDate), 
		archiveLastTransferDate = isnull(@archiveLastTransferDate, archiveLastTransferDate), 
		bbWallet = isnull(@bbwallet,bbWallet),
		bbSecretKeyID = isnull(@bbsecretkeyid,bbSecretKeyID),
		secretKeyExposedDate = isnull(@secretKeyExposedDate,secretKeyExposedDate), 
		secretKeyExposedBy = isnull(@secretKeyExposedBy,secretKeyExposedBy),
		forwardToGroupID = isnull(@forwardToGroupID,forwardToGroupID),
		updateDate = getdate(),
		updateBy = @updateBy
	where id = @id
end

select 'id' = @id, 'groupId' = @groupID


GO