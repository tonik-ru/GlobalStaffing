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
			--and t.createDate > DATEADD(day,-2,getdate())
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
alter table investBalance alter column deposits decimal(38,18) null;
alter table investBalance alter column withdrawals decimal(38,18) null;
GO
