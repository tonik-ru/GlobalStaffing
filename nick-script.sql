IF EXISTS(SELECT 1 FROM sys.columns WHERE Name = 'apiKey' AND Object_ID = Object_ID('destinationProfile'))
begin
	exec sp_rename 'destinationProfile.apiKey', 'withdrawApiKey'
	exec sp_rename 'destinationProfile.secretKeyID', 'withdrawSecretKeyID'
	alter table destinationProfile add withdrawExchangeID int null
	alter table users add passResetRequired bit null
end
GO
IF EXISTS(SELECT 1 FROM sys.columns WHERE Name = 'withdrawBankID' AND Object_ID = Object_ID('destinationProfile'))
	alter table destinationProfile add withdrawBankID nvarchar(50) null
GO

USE [globalStaffing]
GO
/****** Object:  StoredProcedure [dbo].[spGetProfiles]    Script Date: 7/15/2019 5:23:51 PM ******/
ALTER proc [dbo].[spGetProfiles]
@customerID int
as
	SELECT [id]
      ,[addressID]
      ,profileType 'type'
      ,[name]
      ,withdrawExchangeID
	  ,[withdrawApiKey]
      ,[withdrawSecretKeyID]
	  ,[withdrawBankID]
      ,[destinationWallet]
      ,[toCoinCode]
      ,[createDate]
      ,[createBy]
      ,[fiatLimit7day]
      ,[fiatLimit30day]
      ,[locked]
	FROM [dbo].[destinationProfile]
	where deleteDate is null and customerID = @customerID 
	order by profileType, name
GO

ALTER proc [dbo].[spSaveProfile]
	@id int,
	@customerID int = null,
	@addressID int = null,
	@type int = null,
	@name nvarchar(50) = null,
	@withdrawExchangeID int = null,
	@withdrawApiKey nvarchar(50) = null,
	@withdrawSecretKeyID nvarchar(500) = null,
	@withdrawBankID nvarchar(50) = null,
	@destinationWallet nvarchar(50) = null,
	@toCoinCode nvarchar(20) = null,
	@createBy int = null,
	@fiatLimit7day money = null,
	@fiatLimit30day money = null,
	@locked bit = null
	as
		if @type < 0
			update [destinationProfile] set deleteDate = getdate(), updateDate = getdate(), updateBy = @createBy where id = @id
		else if @id <= 0
		begin
			INSERT INTO [dbo].[destinationProfile]
			   ([customerID]
			   ,[addressID]
			   ,[profileType]
			   ,[name]
			   ,[withdrawExchangeID]
			   ,[withdrawapiKey]
			   ,[withdrawsecretKeyID]
			   ,[withdrawBankID]
			   ,[destinationWallet]
			   ,[toCoinCode]
			   ,[createDate]
			   ,[createBy]
			   ,updateBy
			   ,updateDate
			   ,[fiatLimit7day]
			   ,[fiatLimit30day]
			   ,[locked])
			SELECT
				@customerID,
				@addressID,
				@type,
				@name,
				@withdrawExchangeID,
				@withdrawapiKey,
				@withdrawsecretKeyID,
				@withdrawBankID,
				@destinationWallet,
				@toCoinCode,
				getdate(),
				@createBy,
				@createBy,
				getdate(), 
				@fiatLimit7day,
				@fiatLimit30day,
				@locked          

			select @id = SCOPE_IDENTITY()
		end
		else
			UPDATE [dbo].[destinationProfile]
				SET [addressID] = @addressID
				,[profileType] = @type
				,[name] = @name
				,withdrawExchangeID = @withdrawExchangeID
				,[withdrawapiKey] = @withdrawapiKey 
				,[withdrawsecretKeyID] = isnull(@withdrawsecretKeyID,withdrawsecretKeyID)
				,[withdrawBankID] = @withdrawBankID  
				,[destinationWallet] = @destinationWallet 
				,[toCoinCode] = @toCoinCode 
				,[updateDate] = getdate()
				,[updateBy] = @createBy 
				,[fiatLimit7day] = @fiatLimit7day 
				,[fiatLimit30day] = @fiatLimit30day 
			WHERE id = @id

	select 'id' = @id
GO

ALTER proc [dbo].[spGetTransactions]
@customerID int,
@type int,
@fromDt datetime = null,
@toDt datetime = null,
@profileID int = null,
@status int = null,
@invoice int = null,
@scheduleID int = null,
@parentTransactionID int = null
as
	SELECT t.[id]
      ,[scheduleID]
      ,[parentTransactionID]
      ,[destinationProfileID]
      ,[fromWallet]
      ,[toWallet]
      ,[fromCoinCode]
      ,t.[toCoinCode]
      ,[fromAmount]
      ,[fromAmountFiat]
      ,[toAmount]
      ,[toAmountFiat]
      ,[txID]
      ,[confirmStatus]
      ,[confirmDate]
      ,t.[type]
      ,t.[createDate]
      ,t.[createBy]
      ,[notes]
      ,[externalPrivateInvoiceID] 
      ,[externalPublicInvoiceID] 
      ,[internalInvoiceID]
	  ,p.name 
	  ,p.profileType 
	  ,[invoice]
	  ,[po]
	  ,transactionSpeeed
	  ,exchangeTicketID

	  ,'publicInvoiceID' = iPublic.id
	  ,'publicInvoiceStatus' = case when iPublic.accountingError != '' then 'error' when iPublic.accountingSyncDate is not null then 'synced' else 'none' end
	  ,'privateInvoiceID' = iPrivate.id
	  ,'privateInvoiceStatus' = iPrivate.status 
	  ,'subTotal' = iPrivate.subTotal 
	FROM [dbo].[transactions] t
		inner join [destinationProfile] p on p.id = t.destinationProfileID 
		inner join customerAddress a on a.id = p.addressID 
		left join payoutInvoice iPublic on t.externalPublicInvoiceID = iPublic.id
		left join (select i.id, 
					'status' = case when i.accountingError != '' then 'error' when i.accountingSyncDate is not null then 'synced' else 'none' end,
					'subTotal' = sum(item.amountFiat + isnull(shipping,0) + isnull(tax,0) - isnull(discount,0))
				   from payoutInvoice i inner join payoutInvoiceItem item on i.id = item.invoiceID 
				   group by i.id, i.accountingError, i.accountingSyncDate
				  ) as iPrivate on t.externalPrivateInvoiceID = iPrivate.id
		
	where t.customerID = @customerID 
		and (@type=-1 or t.[type] = @type)
		and (@fromDt is null or t.createDate >= @fromDt)
		and (@toDt is null or t.createDate <= @toDt)
		and (@profileID is null or destinationProfileID = @profileID)
		and (@status is null or confirmStatus = @status)
		and (@scheduleID is null or scheduleID = @scheduleID) 
		and (@parentTransactionID is null or parentTransactionID = @parentTransactionID)
		and (@invoice is null 
				or (@invoice=1 and [externalPublicInvoiceID] is not null and [externalPrivateInvoiceID] is not null and [internalInvoiceID] is not null)
				or (@invoice=2 and [internalInvoiceID] is not null)
				or (@invoice=3 and [externalPublicInvoiceID] is not null )
				or (@invoice=4 and [externalPrivateInvoiceID] is not null )
				or (@invoice=5 and [internalInvoiceID] is null)
				or (@invoice=6 and [externalPublicInvoiceID] is null )
				or (@invoice=7 and [externalPrivateInvoiceID] is null )
			)
	order by t.[createDate] desc
GO

ALTER proc [dbo].[spSaveUser]
	@operatorUserID int,
	@customerID int,
	@id int,
	@username nvarchar(50) = null,
	@password nvarchar(50) = null,
	@fname nvarchar(50) = null,
	@lname nvarchar(50) = null,
	@allowTransfer bit = null,
	@allowProfiles bit = null,
	@allowInvoices bit = null,
	@allowUsers bit = null,
	@allowInternalInvoices bit = null,
	@twoFactorKeyID nvarchar(500) = null,
	@passResetRequired bit = null
as

if @username != '' and exists(select 1 from users where deleteDate is null and username = @username and customerID = @customerID and id != @id)
	RAISERROR (N'Username already exists', 16, 1)

if @password != ''
	update users set
		[password] = @password,
		passwordLastChange = getdate(),
		passResetRequired = @passResetRequired,
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id
else if @username = ''
	update users set 
		deleteDate = getdate(),
		updateBy = @operatorUserID,
		updateDate = getdate() 
	 where id = @id
else if @twoFactorKeyID is not null
	update users set
		twoFactorKeyID = isnull(@twoFactorKeyID,twoFactorKeyID),
		updateBy = @operatorUserID,
		updateDate = getdate() 
	where id = @id
else if @id <= 0
begin

	INSERT INTO [dbo].[users]
           ([customerID]
           ,[username]
           ,[password]
		   ,[twoFactorKeyID] 
           ,[fname]
           ,[lname]
           ,[allowTransfer]
           ,[allowProfiles]
           ,[allowInvoices]
		   ,[allowUsers]
		   ,[allowInternalInvoices]
           ,[createDate]
		   ,[updateBy]
		   ,[updateDate]
			)
	select @customerID,
		@username,
		@password,
		@twoFactorKeyID,
		@fname,
		@lname,
		@allowTransfer,
		@allowProfiles,
		@allowInvoices,
		@allowUsers,
		@allowInternalInvoices,
		getdate() ,
		@operatorUserID,
		getdate() 

	select @id = SCOPE_IDENTITY()
end		       
else
begin
	update users set
		username = @username,
		fname = @fname,
		lname = @lname,
		allowTransfer = @allowTransfer,
		allowProfiles = @allowProfiles,
		allowInvoices = @allowInvoices,
		allowUsers = @allowUsers,
		allowInternalInvoices = @allowInternalInvoices,
		twoFactorKeyID = isnull(@twoFactorKeyID,twoFactorKeyID),
		updateBy = @operatorUserID,
		updateDate = getdate()
	where id = @id
end

select 'id' = @id
GO
