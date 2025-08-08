create or ALTER proc [dbo].[spGetTransactionForProcess]
	@id int = null,
	@type int = null
as
	SET ARITHABORT On

	declare @ids table (id int,themeId int,fiatCode nvarchar(10),customerName nvarchar(100),notificationChatID nvarchar(100), primary key (id))

	if @type is not null
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9) -- exclude negative,0,2,3 and 10
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			and c.inactiveDate is null and c.deleteDate is null
			and t.type = @type 
	else if @id is not null
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID 
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.id = @id
	else
		insert into @ids 
		select t.id, c.themeID, c.fiatCode, c.name,c.notificationChatID  
		FROM [dbo].[transactions] t WITH(READPAST) 
			inner join dbo.customer c ON c.id = t.customerID
		where t.confirmStatus in(1,4,5,6,7,8,9)  -- exclude negative,0,2,3 and 10
			--and (t.createDate > DATEADD(day,-7,getdate()) or t.updateDate < dateadd(hour,-1,getdate()))
			and c.inactiveDate is null and c.deleteDate is null
			and (t.id in (81701,82227) or t.id>90000)

	SELECT 
      t.[confirmStatus]
      ,t.[type]
	   ,'sortOrder' = case when t.confirmStatus = 1 then dateadd(YEAR,1,t.createDate)
						  when t.confirmStatus in (4,5,6,7,8) then dateadd(week,2,t.createDate)
						  else t.createDate end
	  ,t.customerID 
	  ,t.[id]
      ,t.[scheduleID]
      ,t.[parentTransactionID]
      ,'destinationProfileID' = p.id
      ,t.[fromWallet]
      ,t.[toWallet]
      ,t.[fromCoinCode]
      ,t.[toCoinCode]
      ,t.[fromAmount]
      ,t.[fromAmountFiat] --+ isnull(network.networkfee,0) 'fromAmountFiat'
      ,t.[toAmount]
      ,t.[toAmountFiat]
      ,t.[txID]
      ,t.[confirmDate]
      ,t.[createDate]
      ,t.[createBy]
      ,t.[notes]
      ,t.[externalPrivateInvoiceID] 
      ,t.[externalPublicInvoiceID] 
	  ,t.[externalSalesInvoiceID]
      ,t.[internalInvoiceID]
	  ,'name' = ''
	  ,'description' = ''
	  ,'fromAccountName' = ''
	  ,'fromAccountID' = 0
	  ,'toAccountName' = ''
	  ,'toAccountID' = 0
	  ,'profileType' = p.profileType
	  ,'withdrawExchangeID' = null
	  ,t.[invoice]
	  ,t.[po]
	  ,t.transactionSpeeed
	  ,t.allowedSlippage 
	  ,t.allowedFiatLoss
	  ,t.allowedRetries
	  ,t.maxAmountOverride
	  ,t.exchangeTicketID
	  ,t.exchangeState
	  ,t.exchangePauseReason 
	  ,t.exchangeData 
	  ,t.agreementID
	  ,'runningBalance' = null 
	  ,t.timeToComplete
	  ,t.replenishAmountFiat
	  ,'lastError' = left(t.lastError,300)
	  ,t.lastErrorDate 
	  ,t.withdrawInvoiceID   
	  ,t.refundTxID  
	  ,'withdrawBankName' = null
	  ,'publicQBcat' = null
	  ,'privateQBcat' = null
	  ,t.archiveDate 
	  --,'createByName' = u.fname
	  ,t.reserveProfileID
	  ,t.reserveAmount 
	  ,t.toAmountFixed
	  ,t.fromAmountFixed  
	  ,t.estimateFee
	  ,t.fromNetwork 
	  ,t.network
	  ,t.exchangeProviderType
	  ,t.exchangeProviderAppID 
	  --,'additionalReserve' = reserves.amount 
	  ,t.cancelBy 
	  ,t.lostTxID
	  ,t.sendTxDate
	  ,'activeTransactions' = 0
						/*	is needed for app.ClearGas which is temporary disabled
						case when @status not in (4,8) then 0
									else (select count(1) 
											from [transactions] tt inner join @apps ww on tt.fromGroupID = ww.groupID and tt.fromCoinCode = ww.bankName
											where tt.id != t.id
											and tt.confirmStatus not in (2,3)
										)
							  end*/
	  --,'agreement' = aat.name
	  ,'detailID' = null
	  ,'detailError' = null
	  ,t.toGroupID
	  ,t.fromGroupID 
	  ,'gasStatus' = null 
	  ,'feeStatus' = null
	  ,t.fromWalletBB
	  ,t.toWalletBB
	  ,t.txIDBB
  	  ,t.confirmStatusBB
	  ,t.lastError
	  ,t.exchangeStateDate
	  ,t.notVisible
	  ,ids.themeID
	  ,ids.notificationChatID
	  ,ids.CustomerName
	  ,t.estimateCoinAmount
	  ,'versionStamp' = convert(bigint,t.versionStamp) 
	  ,t.investID
	FROM [dbo].[transactions] t WITH(READPAST)
		inner join @ids as ids on t.id = ids.id 
		left join [destinationProfile] p WITH(READPAST) on p.id = t.destinationProfileID
		--inner join customerAddress aPr on aPr.id = p.addressID 
		--left join customerApp app on app.id = p.withdrawAppID 
		--left join customerAddress aPu on apu.id = p.publicAddressID 
		--left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		--left join payoutInvoice iSales on t.externalSalesInvoiceID  = iSales.id
		--left join (select i.id, 
		--			'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
		--			'subTotal' = sum((item.amountFiat * item.qty)  + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0)),
		--			i.networkFee,
		--			i.exchangeFee,
		--			i.groupNameExists  
		--		   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
		--		   group by i.id, i.accountingError, i.accountingSyncDate, i.networkFee,i.exchangeFee,groupNameExists 
		--		  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		--left join (select coinCode, 'amount' = sum(amount), 'tID' = parentTransactionID from reserveTransactions where confirmStatus = 2 group by parentTransactionID, coinCode) as reserves on t.id = reserves.tID  and t.fromCoinCode = reserves.coinCode 
		--left join users u on u.id = t.createBy 
		--left join (select transactionID, min(agreementID) 'agreementID' from transactionAgreements group by transactionID)  ta on t.id = ta.transactionID 
		--left join agreement ag on ag.id= ta.agreementID 
		--left join agreementTrigger aat on aat.id = ag.triggerID 
	order by sortOrder desc

	select d.*, ids.fiatCode, ids.themeID 
	from transactionDetails d  WITH(READPAST) inner join @ids ids on ids.id = d.transactionID 
	order by d.id 
GO

ALTER proc [dbo].[spInsertIncomingTransaction]
	@id int,
	@customerID int,
	@fromWallet nvarchar(100)=null,
	@toWallet nvarchar(100)=null,
	@coinCode nvarchar(20),
	@network nvarchar(10),
	@amount decimal(38,18),
	@amountFiat money,
	@txID nvarchar(128)=null,
	@confirmStatus int=null,
	@confirmDate datetime=null,
	@createBy int=null,
	@notes nvarchar(max)=null,
	@agreementID int=null,
	@createDate datetime=null,
	@fromWalletBB nvarchar(50)=null,
	@toWalletBB nvarchar(50)=null,
	@txIDBB nvarchar(128)=null,
	@confirmStatusBB int=null,
	@invoiceID int=null,
	@logIndex int=null,
	@blockHash nvarchar(128)=null
AS
	if @id<=0 and @fromWallet = @toWallet 
	begin
		--ignore transactions to itself
		select 0 id, @id oldID
	end
	else if @id<=0 
		and not exists(select top 1 1 from transactions with (FORCESEEK) 
						where customerID = @customerID and 
							((txID =@txid 
								and toWallet=@toWallet 
								and (type != 1 or isnull(logIndex,0)=isnull(@logIndex,0))
							  ) 
							 or 
							 (txIDBB = @txIDBB 
							 and toWalletBB = @toWalletBB )
							  )
							)
		and not exists(select top 1 1 from reserveTransactions where customerID = @customerID and txID = @txID and toWallet = @toWallet )
		and not exists(select top 1 1 from transactionDetails d inner join transactions t on t.id=d.transactionID where t.customerID = @customerID and d.txID = @txID)
	begin
		if @createDate is null
			set @createDate = getdate()

		declare @newid int
		declare @profileID int, @incomingName nvarchar(100)
		declare @type int, @toGroupID int

		if isnull(@toWallet,'')='' and @toWalletBB != ''
		begin
			select @toWallet = bankID
			from customerApp 
			where customerID = @customerID 
			and bbWallet = @toWalletBB
			and bankName = @coinCode 
			and deleteDate is null 
			and archiveDate is null
			and network != ''
			if isnull(@toWallet,'')=''
			begin
				select @toWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @toWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end
		if isnull(@fromWallet,'')='' and @fromWalletBB != ''
		begin
			select top 1 @fromWallet = bankID
			from customerApp 
			where (bbWallet = @fromWalletBB or bankID = @fromWalletBB) --credit wallet has bbWallet in bankID
			and bankName = @coinCode 
			and deleteDate is null 
			and (secretKeyID is not null or bbSecretKeyID is not null)
			and archiveDate is null
			and network != ''
			if isnull(@fromWallet,'')=''
			begin
				select @fromWallet = bankID
				from customerApp 
				where customerID = @customerID 
				and bbWallet = @fromWalletBB
				and isnull(bankName,'')=''
				and deleteDate is null 
				and archiveDate is null
				and network != ''
			end
		end

		if isnull(@invoiceID,0) = 0 --in case of vendor autoPay, reuse customer receipt as vendor invoice
		begin
			select @invoiceID = externalPrivateInvoiceID 
			from transactions with (FORCESEEK)
			where customerid != @customerID 
			and type = 6
			and txIDBB = @txIDBB 
			if isnull(@invoiceID,0) = 0
				select @invoiceID = externalPrivateInvoiceID 
				from transactions t with (FORCESEEK)
				inner join bbCoinBook b on t.id=b.parentTransactionID 
				where t.customerid != @customerID 
				and t.type = 6
				and b.opTxId = @txIDBB 
		end

		select @profileID=id, @incomingName = name from destinationProfile where customerID= @customerID and profileType = 1 and deleteDate is null and (incomingWallet = isnull(@fromWallet,@fromWalletBB) or (@fromWalletBB != '' and incomingWallet = @fromWalletBB))
		if @profileID is null
		begin
			declare @cAppID int, @nftID int
			select @cAppID = id 
			from customerApp 
			where customerID != @customerID 
			and (
				(bankID = @fromWallet and secretKeyID is not null)
				or 
				(@fromWalletBB != '' and bbWallet = @fromWalletBB and bbSecretKeyID is not null)
				)
			
			if @cAppID is not null
			begin
				declare @addressID int, @cName nvarchar(200)
				select @addressID = addressID from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null

				--check if its nft distribution and not just regular income
				select @nftID = n.id, @cName = left('Distribution (' + cast(n.id as varchar(20)) + ') ' + n.name ,200)
				from customerNft n inner join nftIncome i on n.id = i.tokenId 
					inner join nftIncomeDistribution d on i.id = d.nftIncomeId 
					inner join transactions t on t.id = d.transactionId 
				where t.txIDBB = @txIDBB and t.type != 1 and t.notes like 'NFT income distribution. Id: %'

				if isnull(@nftID ,0) = 0
					select @cName = name from customer where id = (select customerid from customerApp where id = @cAppID)

				insert into destinationProfile(customerID,addressID,profileType,name,destinationWallet,toCoinCode,createDate,incomingWallet)      
				select @customerID,@addressID,1,'income ' + @cName,isnull(@fromWallet,@fromWalletBB),bankName,getdate(),isnull(@fromWallet,@fromWalletBB)
				from customerApp
				where id = @cAppID 

				select @profileID=SCOPE_IDENTITY(), @incomingName = @fromWallet
			end
			else
				select @profileID=id, @incomingName = @fromWallet from destinationProfile where incomingTransfer=1 and customerID= @customerID and profileType = 1 and deleteDate is null
		end

		if @agreementID is null 
			select @agreementID = id from agreement where entryWalletTxID = @txID 

		select @type = 1, @toGroupID = groupID
		from customerApp app 
		where app.customerID = @customerID 
			and exchangeID is null 
			and bankID = @toWallet
			and (bankName = @coinCode or isnull(bankName,'')='')
			and deleteDate is null
			and network != ''

		declare @msg nvarchar(max) = 'Incoming Wallet cannot be resolved toWallet: ' + isnull(@toWallet,'') + ' txID: ' + isnull(@txid,'')
		if isnull(@type,0) != 1
			THROW 50000,@msg,1


		insert transactions (
			customerID,
			destinationProfileID,
			fromWallet,
			toWallet,
			fromCoinCode,
			toCoinCode,
			network,
			fromAmount,
			fromAmountFiat,
			toAmount,
			toAmountFiat,
			txID,
			confirmStatus,
			confirmDate,
			type,
			createDate,
			createBy,
			notes,
			agreementID,
			toGroupID,
			fromWalletBB,
			toWalletBB,
			txIDBB,
			confirmStatusBB,
			externalPrivateInvoiceID,
			logIndex,
			blockHash
			)
		select @customerID,
			@profileID,
			@fromWallet,
			@toWallet,
			@coinCode,
			@coinCode,
			@network, 
			@amount,
			@amountFiat,
			@amount,
			@amountFiat,
			@txID,
			@confirmStatus,
			@confirmDate,
			@type,
			@createDate,
			@createBy,
			@notes,
			@agreementID,
			@toGroupID,
			@fromWalletBB,
			@toWalletBB,
			@txIDBB,
			@confirmStatusBB,
			@invoiceID,
		   	@logIndex,
			@blockHash

		select @newid = SCOPE_IDENTITY()

		declare @depositWalletID int = null
		--declare @withdrawWalletID int = null
		select @depositWalletID = (select top 1 id from customerAccount where appGroupID = (select top 1 groupID from vCustomerApp where customerID = @customerID and bankID = @toWallet and network != '') and deleteDate is null)
		--select @withdrawWalletID = (select id from customerAccount where appid = (select top 1 id from customerApp where customerID = @customerID and bankID = @fromWallet))
		/*if @depositWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @depositWalletID,@newid, dbo.fAvailableBalanace(@customerID,@toWallet, 0, '') --+ isnull(@amountFiat,0)   
		*/
		/*if @withdrawWalletID is not null
			insert into customerAccountBalance (accountID,transactionID,balance)
			select @withdrawWalletID,@newid, dbo.fAvailableBalanace(@customerID,@fromWallet, 0) - isnull(@amountFiat,0) 
		*/

		if exists(select 1 from customerTransferRule where appGroupID = @toGroupID and deleteDate is null and typeID != 4 )
			update customerTransferRule set lastCheckDate=DATEADD(day,-1,getdate()) where appGroupID = @toGroupID and deleteDate is null and typeID != 4

		select @newid id, @id oldID

		select @incomingName 'incomename', t.url
		from  customer c inner join theme t on c.themeID = t.id 
		where c.id = @customerID 

	end
	else
	begin
		select @newid = id  from transactions with (FORCESEEK) where customerID = @customerID and  ((txID =@txid and toWallet=@toWallet) or (txIDBB = @txIDBB and toWalletBB = @toWalletBB ))

		if @newid is not null
			update transactions
			set confirmDate = @confirmDate,
				createBy = isnull(createBy,@createBy),
				notes = isnull(@notes,notes),
				agreementID = isnull(@agreementID,agreementID),
				createDate = isnull(@createDate,createDate),
				fromWalletBB = isnull(@fromWalletBB,fromWalletBB),
				toWalletBB = isnull(@toWalletBB,toWalletBB),
				txIDBB = isnull(@txIDBB,txIDBB),				
				externalPrivateInvoiceID = isnull(@invoiceID,externalPrivateInvoiceID)				
			where id = @newid
		else
		begin
			select @newid=transactionID from transactionDetails d inner join transactions t on d.transactionID=t.id where t.customerID=@customerID and d.txID = @txID

			if @newid is null
				select @newid = parentTransactionID from reserveTransactions where customerid = @customerID and txID = @txID 
		end
		
		select @newid 'id', @newid 'oldID'
	end
