if not exists (select top 1 1 from sys.tables where name='announcement')
begin
	CREATE TABLE dbo.announcement
		(
		id int NOT NULL IDENTITY (1, 1),
		title nvarchar(200) NULL,
		text nvarchar(MAX) NULL,
		announceDate datetime NULL,
		expireDate datetime NULL,
		onePerUser bit NULL,
		applyToAllCustomers bit NULL
		)  ON [PRIMARY]
		 TEXTIMAGE_ON [PRIMARY]

	ALTER TABLE dbo.announcement ADD CONSTRAINT PK_announcement PRIMARY KEY CLUSTERED (id) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]

	CREATE TABLE dbo.announcementCustomer
		(
		announceID int NOT NULL,
		customerID int NOT NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT PK_announcementCustomer PRIMARY KEY CLUSTERED (announceID,customerID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT FK_announcementCustomer_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementCustomer ADD CONSTRAINT FK_announcementCustomer_announcement FOREIGN KEY (announceID) REFERENCES dbo.announcement (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 

	CREATE TABLE dbo.announcementUser
		(
		userID int NOT NULL,
		announceID int NOT NULL,
		customerID int NOT NULL,
		viewDate datetime NULL
		)  ON [PRIMARY]
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT PK_announcementUser PRIMARY KEY CLUSTERED (userID,announceID,customerID) WITH( STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_announcement FOREIGN KEY (announceID) REFERENCES dbo.announcement (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_users FOREIGN KEY (userID) REFERENCES dbo.users (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
	ALTER TABLE dbo.announcementUser ADD CONSTRAINT FK_announcementUser_customer FOREIGN KEY (customerID) REFERENCES dbo.customer (id) ON UPDATE  NO ACTION ON DELETE  NO ACTION 
end

if not exists(select top 1 1 from sys.columns where name = 'type' AND object_id = object_id ('announcement'))
	alter table announcement add type int null
GO

if not exists(select top 1 1 from sys.columns where name = 'masterWyreApiKey' AND object_id = object_id ('theme'))
begin
	alter table theme add masterWyreApiKey nvarchar(300) null
	alter table theme add masterWyreApiSecret nvarchar(300) null
end
GO

if not exists(select top 1 1 from sys.columns where name = 'ethReplenishAddress' AND object_id = object_id ('theme'))
begin
	alter table intermediateProfile add themeID int null
	alter table theme add masterCustomerID int null

	alter table theme add ethReplenishAddress nvarchar(100) null
	alter table theme add ethReplenishKeyId nvarchar(300) null
	alter table theme add ethReplenishProfileId int null

	alter table theme add ethInterReplenishAddress nvarchar(100) null
	alter table theme add ethInterReplenishKeyId nvarchar(300) null
	alter table theme add ethInterReplenishProfileId int null

	alter table theme add trxReplenishAddress nvarchar(100) null
	alter table theme add trxReplenishKeyId nvarchar(300) null
	alter table theme add trxReplenishProfileId int null

	alter table theme add ethRefundReplenishAddress nvarchar(100) null
	alter table theme add ethRefundReplenishKeyId nvarchar(300) null
end
GO

create or ALTER FUNCTION [dbo].[fAvailableBalanaceV2]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@upToID int = 0,
	@coinCode nvarchar(10) = ''
)
RETURNS money
AS
BEGIN
	declare @accountID int, @typeID int, @appID int, @amount money, @groupID int = null
	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = ''
			select top 1 @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = isnull(app.bankName,'USDC'), @groupID = app.groupID 
			from customerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress and network != ''
					and app.deleteDate is null and a.deleteDate is null and app.archiveDate is null
		else
			select top 1 @accountID = a.id, @typeID = case when isnull(secretKeyID,'') = '' then 5 else  typeID end, @appID = app.id, @groupID = app.groupID 
			from customerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress  and network != ''
					and app.deleteDate is null and a.deleteDate is null and app.archiveDate is null
					and isnull(app.bankName,'USDC') = @coinCode

	
	if @typeID in (1,2)
	begin
		if exists(select 1 from transactions where customerID = @customerID and fromWallet = @walletAddress and fromCoinCode = @coinCode and fromAmount = -100)
			select @amount=0
		else
		begin
			select @amount = balanceFiat 
			from customerAppBalance where appId = @appID

			set @amount = FLOOR(@amount * 100) / 100
		end
	end
	else if @typeID = 5
		select @amount =
		isnull(
			(select sum(amountFiat) from customerAccountBankBalance 
					where accountID = @accountID and createDate = (select top 1 createDate from customerAccountBankBalance where accountID = @accountID order by id desc))
		,0)
	else
		select @amount =
		isnull(
			(select top 1 amountFiat from customerAccountBankBalance where accountID = @accountID and currency = @coinCode order by id desc)
		,0)

	return isnull(@amount,0)
END
GO

create or ALTER FUNCTION [dbo].[ftAvailableBalanaceV2]
(
	@customerID int,
	@walletAddress nvarchar(500),
	@upToID int = 0,
	@coinCode nvarchar(10) = ''
)
RETURNS @balance TABLE (
        amountCoin decimal(38, 18),
        amountFiat money,
		amountCoinPending decimal(38, 18),
		amountFiatPending money,
		amountFiatTotal money,
		interestFiatPending money,
		dt datetime,
		amountEarned money,
		toAmountCoinPending decimal(38, 18)
    )
AS
BEGIN
	declare @accountID int, @typeID int, @appID int, @amountFiat money, @amountCoin decimal(38, 18), @amountCoinPending decimal(38, 18), @amountFiatPending money, @amountFiatTotal money, @interestFiatPending money, @dt datetime, @amountEarned money, @toAmountCoinPending decimal(38, 18)

	if @walletAddress like 'plaid%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = ''
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.plaidID = replace(@walletAddress,'plaid','')
				and app.deleteDate is null and a.deleteDate is null
	else if @walletAddress like 'exchange%'
		select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode =  case when app.exchangeID in (3,5) then 'USDC' else '' end
		from vCustomerApp app inner join customerAccount a on a.appGroupID = app.groupID 
		where app.customerID = @customerID and app.id = replace(@walletAddress,'exchange','')
				and app.deleteDate is null and a.deleteDate is null
	else
		if @coinCode = '' or @typeID in(4,5)  --bank/exchange
			select @accountID = a.id, @typeID = typeID, @appID = app.id, @coinCode = isnull(app.bankName,'USDC') 
			from customerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null and app.archiveDate is null
		else
			select @accountID = a.id, @typeID = case when isnull(secretKeyID,'') = '' and isnull(bbSecretKeyID,'') = '' then 5 else  typeID end, @appID = app.id
			from customerApp app inner join customerAccount a on a.appGroupID = app.groupID 
			where app.customerID = @customerID and bankID = @walletAddress 
					and app.deleteDate is null and a.deleteDate is null and app.archiveDate is null
					and (typeID in (4,5) 
						or isnull(app.bankName,'USDC') = @coinCode
						or (app.bankName='USD' and @coinCode = 'USDC'))

	
	if @typeID in (1,2) --primary/storage
	begin
		if exists(select 1 from transactions where customerID = @customerID and fromWallet = @walletAddress and fromCoinCode = @coinCode and fromAmount = -100)
			select @amountCoin = 0,
				@amountFiat=0,
				@dt = 0,
				@amountFiatPending = 0,
				@amountCoinPending = 0
		else
		begin
			select @amountCoin = balance,
				@amountFiat = balanceFiat 
			from customerAppBalance 
			where appId = @appID
	
			set @amountFiat = FLOOR(@amountCoin * 100) / 100

			set @dt = getdate() 

			select 
				@amountFiatPending = sum(isnull(fromAmountFiat,0)),
				@amountCoinPending = sum(isnull(fromAmount,0))
			from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 

			select
				@toAmountCoinPending = sum(isnull(toAmount,0))	
			from transactions where customerID = @customerID and toWallet = @walletAddress  and confirmStatus not in (2,3)  and (@uptoID = 0 or id < @upToID) and toCoinCode = @coinCode 
		end
	end
	else if @typeID = 3 --saving interest
	begin
		select @amountCoin = balance,
			 @amountFiat = balance,
			 @interestFiatPending = marketPendingAccrual,
			 @amountFiatTotal = accrued,
			 @amountEarned = accrued
		from customerAccountInvestBalance
		where accountID = @accountID

		select @amountFiatTotal = @amountFiatTotal + sum(case when typeID = 1 then amountFiat else amountFiat * -1 end)
		from investTransaction 
		where accountID = @accountID 
		and confirmStatus in (2,4)

		select @amountFiatPending = 0,--sum(isnull(estimateFee,0)) from transactions where customerID = @customerID and fromWallet = @walletAddress  and confirmStatus not in (2,3,8)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
			@amountCoinPending=0

		set @dt = getdate() 
	end
	else if @typeID = 5 --exchange/bank app
	begin
		if @coinCode = ''
		begin
			select top 1 @dt=createDate from customerAccountBankBalance where accountID = @accountID order by id desc

			select @amountFiat = sum(amountFiat),
				@amountCoin =sum(amountCoin)
			from customerAccountBankBalance where accountID = @accountID and createDate=@dt
		end
		else
			select top 1 @amountFiat = amountFiat,
				@amountCoin =amountCoin,
				@dt = createDate  
			from customerAccountBankBalance where accountID = @accountID and (currency = @coinCode or (currency='USD' and @coinCode='USDC')) order by id desc

		select 
			@amountFiatPending = sum(isnull(fromAmountFiat,0) + isnull(estimateFee,0)) ,
			@amountCoinPending=sum(isnull(fromAmount,0)) 
		from transactions where customerID = @customerID and fromWallet = @walletAddress and confirmStatus in (-1,1,4,5,6)  and (@uptoID = 0 or id < @upToID) and fromCoinCode = @coinCode 
	end
	else
	begin
		select top 1 @amountFiat = amountFiat,
			@amountCoin = 0,
			@dt = createDate  
		from customerAccountBankBalance where accountID = @accountID and currency = @coinCode order by id desc
	end

	insert into @balance select isnull(@amountCoin,0),  isnull(@amountFiat,0), isnull(@amountCoinPending,0), isnull(@amountFiatPending,0), isnull(@amountFiatTotal,0), isnull(@interestFiatPending,0), @dt, isnull(@amountEarned,0), isnull(@toAmountCoinPending,0)

	return 
END
GO

create or alter proc spSaveAnnouncement
	@id int = null,
	@ids nvarchar(max) = null,
	@type int = null,
	@title nvarchar(200) = NULL,
	@text nvarchar(MAX) = NULL,
	@announceDate datetime = NULL,
	@expireDate datetime = NULL,
	@onePerUser bit = NULL,
	@applyToAllCustomers bit = NULL,
	@customerIDs nvarchar(max) = null,
	@viewUserID int = null,
	@viewCustomerID int = null
as

if @viewUserID > 0
begin
	if exists(select 1 from announcement where id = @id and applyToAllCustomers = 1)
		select @viewCustomerID = null

	if not exists(select 1 from announcementUser where announceID = @id and userID = @viewUserID and isnull(customerID,0) = isnull(@viewCustomerID,0))
		if @id is not null
			insert into announcementUser (announceID,userID,customerID,viewDate)
			select @id,@viewUserID,@viewCustomerID,getdate()
		else
			insert into announcementUser (announceID,userID,customerID,viewDate)
			select value,@viewUserID,@viewCustomerID,getdate()
			from string_split(@ids,',')

end		
else if @id<=0
begin
	if isnull(@applyToAllCustomers,0) = 0 and isnull(@customerIDs,'') = ''
		throw 50000, 'UVE:Customer list not defined',1
	if isnull(@type,0) = 0
		throw 50000, 'UVE:Announcement Type is required',1

	if @onePerUser is null
		set @onePerUser = 0
	if @applyToAllCustomers is null
		set @applyToAllCustomers = 0

	insert into announcement (type,title,text,announceDate,expireDate,onePerUser,applyToAllCustomers)
	select @type,@title,@text,isnull(@announceDate,getdate()),@expireDate,@onePerUser,@applyToAllCustomers 

	select @id = SCOPE_IDENTITY()

	if @customerIDs is not null
		insert into announcementCustomer (announceID,customerID)
		select @id,value
		from string_split(@customerIDs,',')
end
else
	update announcement set
		text = isnull(@text,text),
		expireDate = isnull(@expireDate,expireDate)
	where id = @id


select 'id' = @id
GO

create or alter proc spGetAnnouncement
	@userID int,
	@customerID int,
	@includeViewed bit = null
as

if @includeViewed is null 
	set @includeViewed = 0

select a.id,a.type,a.title,a.text,a.announceDate,
	'lastView' = max(isnull(auc.viewDate,au.viewDate))
from announcement a 
	left join announcementCustomer ac on a.id = ac.announceID and ac.customerID = @customerID  
	left join announcementUser au on a.id = au.announceID and au.userID = @userID 
	left join announcementUser auc on a.id = au.announceID and au.userID = @userID and au.customerID = @customerID 
where (a.applyToAllCustomers = 1 or ac.customerID is not null)
	and (@includeViewed = 1 or (@includeViewed != 1 and a.onePerUser = 1 and au.userID is null) or (@includeViewed != 1 and a.onePerUser != 1 and auc.userID is null))
	and (@includeViewed = 1 or a.announceDate <= getdate())
	and isnull(a.expireDate,getdate()) >= getdate()
group by a.id,a.type,a.title,a.text,a.announceDate
GO

create or alter proc [spGetReportCredits]
@customerID int,
@clientName nvarchar(300) = null,
@fromIssueDt datetime = null,
@toIssueDt datetime = null,
@fromUsedDt datetime = null,
@toUsedDt datetime = null
as
select issued.name,issued.coinCode, issued.issued, isnull(spent.spent,0) 'spent', isnull(spent.used,0) 'used', issued.issued - isnull(spent.spent,0) 'remaining'
from
	(select p.id,p.name, token.coinCode,  sum(tIssue.fromamountfiat) 'issued'
	from transactions tIssue
		inner join etherToken token on tIssue.fromCoinCode = token.coinCode and token.isCredit = 1
		inner join destinationProfile p on p.id = tIssue.destinationProfileID 
	where tIssue.customerID = @customerID 
	and tIssue.type = 6 
	and toWallet != 'Burn'
	and (@clientName is null or p.name like '%' + @clientName + '%')
	and (@fromIssueDt is null or tIssue.createDate >= @fromIssueDt)
	and (@toIssueDt is null or tIssue.createDate <= dateadd(day,1,@toIssueDt) )
	group by p.id, p.name, token.coinCode
	having sum(tIssue.fromamountfiat) >0 
	) as issued
	left join
	(select p.id, token.coinCode,isnull(sum(tSpent.fromAmountFiat),0) 'spent', isnull(count(*),0) 'used'
	from transactions tSpent
		inner join etherToken token on tSpent.fromCoinCode = token.coinCode and token.isCredit = 1
		inner join destinationProfile p on p.id = tSpent.destinationProfileID 
	where tSpent.customerID = 195 
	and tSpent.type = 1 
	and tSpent.fromWallet is not null
	and (@fromUsedDt is null or tSpent.createDate >= @fromUsedDt)
	and (@toUsedDt is null or tSpent.createDate <= dateadd(day,1,@toUsedDt) )
	group by p.id, p.name, token.coinCode
	) as spent on issued.id = spent.id and issued.coinCode = spent.coinCode 
GO

ALTER proc [dbo].[spGetInvoiceToSync]
	@customerID int,
	@id int = null,
	@approveStatus tinyint = null
AS

declare @ids table  (id int primary key, dt datetime, toCoin nvarchar(10), network nvarchar(10), transactionType int, profileID int)

declare @output table (id int, invoiceDate datetime, toCoin nvarchar(10), transactionType int, 
			customerID int, accountingCompany nvarchar(300), accountingToken nvarchar(300), 
			accountingTokenExpireDate datetime,accountingVendor nvarchar(300),accountingCategory nvarchar(100),
			type int, discount money, shipping money, tax money, exchangeFee decimal(18,2), networkFee decimal(18,2), 
			accountingID int,  accountingCustomer nvarchar(300), coinID int, accountingProxy nvarchar(300),
			profileID int, attachmentID nvarchar(50), hasPublicInvoice bit, addressID int, accountingSyncDate datetime, themeID int, groupNameExists bit)

SET NOCOUNT ON;

insert into @ids
select 
	[pi1].id,
	isnull(t.invoiceDate, pi1.createDate),
	max(t.toCoinCode),
	max(t.network),
	t.type,
	t.destinationProfileID
from transactions t with (NOLOCK)
		inner join payoutInvoice [pi1] with (NOLOCK) on [pi1].id = t.externalPrivateInvoiceID
		inner join customerAddress ca1 with (NOLOCK) on ca1.id = [pi1].addressID 
where
ca1.type=1 and t.externalPrivateInvoiceID is not null 
and (
		(isnull(@id,0) > 0 and [pi1].id = @id and (@approveStatus is null or @approveStatus = pi1.approveStatus))
		or
		(
		isnull(@id,0)=0 and @approveStatus = 1 and @approveStatus = pi1.approveStatus --approved
		and (
			(isnull([pi1].accountingError,'') ='' and ([pi1].accountingSyncDate is null or [pi1].attachmentID is null))
			or (dateadd(MINUTE,30,[pi1].accountingSyncDate) < getdate() and  [pi1].accountingError like 'Error getting GetQBclient for company%')
			or (dateadd(MINUTE,30,[pi1].accountingSyncDate) < getdate() and  [pi1].accountingError like 'The remote server returned an error%')
			or (dateadd(MINUTE,30,[pi1].accountingSyncDate) < getdate() and  [pi1].accountingError like 'Access token cannot be null or empty%')
			)
		)
		or
		(
		isnull(@id,0)=0 and @approveStatus = 0 and isnull([pi1].approveStatus,0) = 0 and [pi1].accountingSyncDate is null --pending
		)
		or 
		(
		isnull(@id,0)=0 and @approveStatus = 2 and [pi1].approveStatus = 2 --synced or gave up syncing
		)
)
and confirmStatus = 2 --completed
and (@customerID=-1 or t.customerID = @customerID)
group by [pi1].id,isnull(t.invoiceDate, pi1.createDate),
	t.type,
	t.destinationProfileID  --need group by in case invoice was covered by credits and coins

UNION -- add public

select 
	[pi2].id,
	isnull(t.invoiceDate, pi2.createDate),
	t.toCoinCode,
	t.network,
	t.type ,
	t.destinationProfileID
from transactions t  with (NOLOCK)
		inner join payoutInvoice [pi2] with (NOLOCK) on [pi2].id = t.externalPublicInvoiceID 
		inner join customerAddress ca2 with (NOLOCK) on ca2.id = [pi2].addressID 
where
ca2.type=2 and t.externalPublicInvoiceID is not null 
and (
		(isnull(@id,0) > 0 and [pi2].id = @id and (@approveStatus is null or @approveStatus = pi2.approveStatus))
		or
		(
		isnull(@id,0)=0 and @approveStatus = 1 and @approveStatus = pi2.approveStatus --approved
		and (
			(isnull([pi2].accountingError,'') ='' and ([pi2].accountingSyncDate is null or [pi2].attachmentID is null))
			or (dateadd(MINUTE,30,[pi2].accountingSyncDate) < getdate() and  [pi2].accountingError like 'Error getting GetQBclient for company%')
			or (dateadd(MINUTE,30,[pi2].accountingSyncDate) < getdate() and  [pi2].accountingError like 'The remote server returned an error%')
			or (dateadd(MINUTE,30,[pi2].accountingSyncDate) < getdate() and  [pi2].accountingError like 'Access token cannot be null or empty%')
			)
		)
		or
		(
		isnull(@id,0)=0 and @approveStatus = 0 and isnull([pi2].approveStatus,0) = 0 and [pi2].accountingSyncDate is null --pending
		)
		or 
		(
		isnull(@id,0)=0 and @approveStatus = 2 and  [pi2].approveStatus = 2 --synced or gave up syncing
		)
)
and confirmStatus = 2 --completed
and (@customerID=-1 or t.customerID = @customerID)

UNION -- add sale

select 
	[pi3].id,
 	isnull(t.invoiceDate, pi3.createDate),
	t.toCoinCode,
	t.network,
	100,
	t.destinationProfileID     
from transactions t with (NOLOCK)
		inner join payoutInvoice [pi3] with (NOLOCK) on [pi3].id = t.externalSalesInvoiceID 
where
t.externalSalesInvoiceID is not null 
and (
		(isnull(@id,0) > 0 and [pi3].id = @id and (@approveStatus is null or @approveStatus = pi3.approveStatus))
		or
		(
		isnull(@id,0)=0 and @approveStatus = 1 and @approveStatus = pi3.approveStatus --approved
		and (
			(isnull([pi3].accountingError,'') ='' and ([pi3].accountingSyncDate is null or [pi3].attachmentID is null))
			or (dateadd(MINUTE,30,[pi3].accountingSyncDate) < getdate() and  [pi3].accountingError like 'Error getting GetQBclient for company%')
			or (dateadd(MINUTE,30,[pi3].accountingSyncDate) < getdate() and  [pi3].accountingError like 'The remote server returned an error%')
			or (dateadd(MINUTE,30,[pi3].accountingSyncDate) < getdate() and  [pi3].accountingError like 'Access token cannot be null or empty%')
			)
		)
		or
		(
		isnull(@id,0)=0 and @approveStatus = 0 and isnull([pi3].approveStatus,0) = 0 and [pi3].accountingSyncDate is null --pending
		)
		or 
		(
		isnull(@id,0)=0 and @approveStatus = 2 and  [pi3].approveStatus = 2 --synced or gave up syncing
		)
)
and confirmStatus = 2 --completed
and (@customerID=-1 or t.customerID = @customerID) 

UNION --add pending invoices to be paid

select 
	[p].id,
 	isnull(t.invoiceDate, p.createDate),
	isnull(t.toCoinCode,app.bankName),
	isnull(t.network,app.network),
	0,
	null    
from payoutInvoice p  with (NOLOCK) 
	inner join customerAccount ac on ac.id = p.toAccountID 
	inner join vCustomerApp app on app.groupID = ac.appGroupID 
	left join transactions t on p.id = t.externalPrivateInvoiceID 
where p.id = @id 
and t.id is null

--and (accountingSyncDate is null or accountingSyncDate < [pi].updateDate)

insert into @output 
select i.id,
	'invoiceDate' = ids.dt,
	ids.toCoin, 
	ids.transactionType,
	i.customerID,
	'accountingCompany'= case when ca.type=1 then isnull(c.accountingCompanyPrivate,'') 
							when ca.type=2 then isnull(c.accountingCompanyPublic,'')
							else '' end,
	'accountingToken' = case when ca.type=1 then isnull(c.accountingTokenPrivate,'')
					when ca.type=2 then isnull(c.accountingTokenPublic,'')
					else '' end,
	'accountingTokenExpireDate' = case when ca.type=1 then c.accountingTokenExpireDatePrivate 
					when ca.type=2 then c.accountingTokenExpireDatePublic end,
	isnull(ca.accountingVendor,''),
	isnull(ca.accountingCategory,''),
	ca.type,
	discount,
	shipping,
	tax,
	i.exchangeFee,
	networkFee,
	isnull(i.accountingID,0),
	'accountingCustomer'= case when ca.type=1 then isnull(cc.accountingCustomerIDPrivate,'') 
					when ca.type=2 then isnull(cc.accountingCustomerIDPublic,'') 
					else '' end,
	'coinID' = cc.id,
	'accountingProxy' = case when ca.type=1 then ziPr.proxy  
					when ca.type=2 then ziPu.proxy  
					else '' end,
	ids.profileID,
	i.attachmentID,
	c.publicInvoice,
	i.addressID,
	i.accountingSyncDate,
	c.themeID,
	i.groupNameExists     
from payoutInvoice i with (NOLOCK) inner join @ids as ids on i.id = ids.id and ids.transactionType != 100
	left join customer c on c.id = i.customerID 
	left join customerAddress ca with (NOLOCK) on ca.id = i.addressID 
	left join customerCoinCode cc on c.id = cc.customerID  and ids.toCoin = cc.coinCode and ids.network = cc.network 
	left join proxyZoneItem ziPu on ziPu.id = c.accountingProxyPublicID
	left join proxyZoneItem ziPr on ziPr.id = c.accountingProxyPublicID
where (ids.transactionType = 1 or (accountingVendor != '' and accountingCategory != '') or ids.id = @id)

-- add sale
insert into @output
select i.id,
	'invoiceDate' = ids.dt,
	ids.toCoin, 
	ids.transactionType,
	i.customerID,
	'accountingCompany'= isnull(p.accountingCompanySale,'') ,
	'accountingToken' = isnull(p.accountingTokenSale,'') ,
	'accountingTokenExpireDate' = p.accountingTokenExpireDateSale ,
	'accountingVendor' = '',
	'accountingCategory' = '',
	'type' = 0,
	discount,
	shipping,
	tax,
	i.exchangeFee,
	networkFee,
	isnull(i.accountingID,0),
	'accountingCustomer'= CONCAT( ip.name , '|' , ip.company, '|', ip.address1, '|', ip.address2, '|', ip.city, '|', ip.state, '|', ip.zip,'|', ip.country,'|', ip.phone,'|', ip.emailAddress),
	'coinID' = 0,  
	'accountingProxy' = isnull(zi.proxy,''),
	ids.profileID,
	i.attachmentID,
	c.publicInvoice ,
	i.addressID,
	i.accountingSyncDate,
	c.themeID,
	i.groupNameExists     
from payoutInvoice i with (NOLOCK) inner join @ids as ids on i.id = ids.id and ids.transactionType = 100
	inner join transactions t with (NOLOCK) on t.externalSalesInvoiceID = i.id 
	inner join intermediateTransaction it with (NOLOCK) on it.parentTransactionID = t.id and it.transactionType is null
	inner join intermediateProfile [ip] with (NOLOCK) on [ip].id = it.intermediateProfileID 
	inner join destinationProfile p with (NOLOCK) on it.destinationProfileID = p.id 
	inner join customer c on c.id = i.customerID 
	left join proxyZoneItem zi on zi.id = p.accountingCompanySaleProxyID


select o.*,t.url from @output o inner join theme t on t.id = o.themeID  where isnull(accountingCompany,'') != '' or o.id = @id


select invoiceID,
 	description,
	item.qty,
	item.amountFiat,
	'amount' = item.qty * item.amountFiat,
	groupName 
from payoutInvoiceItem item with (NOLOCK) inner join @output as ids on item.invoiceID = ids.id 
where isnull(accountingCompany,'') != '' or ids.id = @id


select distinct p.* from destinationProfile p with (NOLOCK)
	inner join @output as o on p.id = o.profileID 
where isnull(accountingCompany,'') != '' or o.id = @id

select distinct a.* from customerAddress a with (NOLOCK)
	left join destinationProfile p with (NOLOCK) on (p.addressID = a.id or  p.publicAddressID= a.id )
	inner join @output as o on p.id = o.profileID or o.addressID = a.id
where isnull(accountingCompany,'') != '' or o.id = @id
OPTION (MAXDOP 2);

select distinct c.id, 
	'billToHTML' = 
				isnull(
				c.company +
				case when isnull(c.address1,'') != '' then '<br/>' + c.address1 else '' end +
				case when isnull(c.address2,'') != '' then '<br/>' + c.address2 else '' end +
				case when isnull(c.city,'') != '' or isnull(c.state,'') != '' or isnull(c.zip,'') != '' then '<br/>' else '' end +
				case when isnull(c.city,'') != '' then c.city else '' end +
				case when isnull(c.state,'') != '' then ', ' + c.state else '' end +
				case when isnull(c.zip,'') != '' then ' ' + c.zip else '' end +
				case when isnull(c.country,'') != '' then '<br/>' + c.country else '' end +
				case when isnull(c.phone,'') != '' then '<br/>' + c.phone else '' end
				,'') 
from customer c 
	JOIN @output o ON c.id = o.customerID
--where id in (select distinct customerID from @output) 


SET NOCOUNT OFF;
GO

ALTER proc [dbo].[spGetAgreements]
@customerID int,
@pending bit = null,
@fromDt datetime = null,
@toDt datetime = null,
@status int = null,
@source int = null
as

if isnull(@pending,0) <> 0
	select [source],'amount' = sum(amount) from agreement 
	where customerID = @customerID 
	and @fromDt > DATEADD(day,-5,getdate()) and status != 4
	group by [source]
else
	select * from agreement 
	where ((@customerID = -1 and customerID is not null) or customerID = @customerID)
	and (@fromDt is null or createDate >= @fromDt)
	and (@toDt is null or createDate <= @toDt)
	and (@status is null or (@status=-1 and status in (2,3)) or (status<>-1 and status = @status))  
	and (@source is null or source = @source)
GO

ALTER   proc [dbo].[spGetReportNFTIncome]
@customerID int,
@userID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@clientName nvarchar(300) = null
as
select u.fname + ' ' + u.lname 'Client', n.name 'NFT', loc.name 'Location'
	,'Units' = max(units.units)
	,'Hosting' = cast(sum(data.Hosting) as numeric(9,2) )
	,'Management' = cast(sum(data.Management) as numeric(9,2))
	,'Sent' = cast(sum(data.Hosting) + sum(data.Management) as numeric(9,2))
	,'Credits' = cast(sum(isnull(tCR.toAmountFiat,0)) as numeric(9,2))
	,'Coupons' = cast(sum(isnull(tCP.toAmountFiat,0)) as numeric(9,2))
	,'Balance' = cast(sum(isnull(tCoin.toAmountFiat,0) ) as numeric(9,2)) --+ isnull(tCR.toAmountFiat,0) + isnull(tCP.toAmountFiat,0)
	,'Paid' = cast(sum(
				isnull(case when tCoin.confirmstatus=2 then tCoin.toAmountFiat end,0)
				--+ isnull(case when tCR.confirmstatus=2 then tCR.toAmountFiat end,0)
				--+ isnull(case when tCP.confirmstatus=2 then tCP.toAmountFiat end,0)
				) as numeric(9,2))
	,'Past Due' = cast(sum(isnull(tCoin.toAmountFiat,0) + isnull(tCR.toAmountFiat,0) + isnull(tCP.toAmountFiat,0))
				-
			  sum(
				isnull(case when tCoin.confirmstatus=2 then tCoin.toAmountFiat end,0)
				+ isnull(case when tCR.confirmstatus=2 then tCR.toAmountFiat end,0)
				+ isnull(case when tCP.confirmstatus=2 then tCP.toAmountFiat end,0)
				) as numeric(9,2))
	,'Received' = cast(sum(isnull(tIncome.toAmountFiat,0)) as numeric(9,2)) 
	,'Profile' = p.name 
	,'Pending' = cast(cast(round(sum(n.pendingBalance),5) as decimal(10,5)) as varchar(50))
from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
	inner join customer c on c.id = appn.customerID 
	inner join users u on u.id = c.masterUserID
	inner join (select nftID, 'units' = count(*) from customerNftAsset where deleteDate is null group by nftID) as units on n.id = units.nftID 
	left join customerAccount a on a.id = appN.preferredFeeAccountID
	inner join customerNftLocation loc on loc.id = n.locationID 
	left join nftIncomeDistributionFees dist on n.id = dist.nftID and dist.feeTypeID = 2
	left join (select min(id) 'id', externalPrivateInvoiceID from transactions group by externalPrivateInvoiceID) tPrep on tPrep.id = dist.feeTransactionID  
	left join payoutInvoice i on i.id = tPrep.externalPrivateInvoiceID 
	left join (select i2.id,'Hosting' = sum(case when items2.groupName like 'Management%' then 0 else qty * amountFiat  end)
					  ,'Management' = sum(case when items2.groupName like 'Management%' then qty * amountFiat else 0 end)
				from payoutInvoice i2 inner join payoutInvoiceitem items2 on items2.invoiceID = i2.id
				where 
					 (@fromDt is null or (createDate >= @fromDt))
					and (@toDt is null or (createDate < dateadd(day,1,@toDt) ))
				group by i2.id 
			   ) as data on data.id = i.id
	inner join customerApp appC1prep on appC1prep.id = appN.appID
	left join customerApp appC1 on appC1.customerid = c.id and appC1.bankID = appC1prep.bankID and appC1.deleteDate is null and appC1.archiveDate is null and appC1.bankName != ''
left join customerApp appC2 on appC2.groupID = a.appGroupID and appC2.deleteDate is null and appC2.archiveDate is null and appC2.bankName != ''
left join customerApp appCCR on appCCR.customerID = appN.customerID and appCCR.deleteDate is null and appCCR.archiveDate is null and appCCR.bankName = 'BBWCR'
left join customerApp appCCP on appCCP.customerID = appN.customerID and appCCP.deleteDate is null and appCCP.archiveDate is null and appCCP.bankName = 'BBWCP'
left join customerApp appVCR on appVCR.customerID = @customerID and appVCR.deleteDate is null and appVCR.archiveDate is null and appVCR.bankName = 'BBWCR'
left join customerApp appVCP on appVCP.customerID = @customerID and appVCP.deleteDate is null and appVCP.archiveDate is null and appVCP.bankName = 'BBWCP'
left join transactions tCoin on tCoin.externalPrivateInvoiceID = i.id and tCoin.customerID = c.id and tCoin.confirmStatus not in (3,8) and tCoin.type = 6 and (tCoin.fromGroupID = appC1.groupID or tCoin.fromGroupID = appC2.groupID) and tCoin.notes ='hosting'
left join transactions tCR on tCR.externalPrivateInvoiceID = i.id and tCR.customerID = c.id and tCR.confirmStatus not in (3,8) and tCR.type = 6 and tCR.fromGroupID = appCCR.groupID and tCR.notes ='hosting'
left join transactions tCP on tCP.externalPrivateInvoiceID = i.id and tCP.customerID = c.id and tCP.confirmStatus not in (3,8) and tCP.type = 6 and tCP.fromGroupID = appCCP.groupID and tCP.notes ='hosting'
left join transactions tIncome on tIncome.externalPrivateInvoiceID = i.id and tIncome.customerID = @customerID and tIncome.type = 1 
left join destinationProfile p on tIncome.destinationProfileID = p.id 

where n.customerID = @customerID
	and (@fromDt is null or tIncome.createDate >= @fromDt) --dist.id is null or (dist.createDate >= @fromDt and i.createDate >= @fromDt))
	and (@toDt is null or tIncome.createDate < dateadd(day,1,@toDt))--dist.id is null or (dist.createDate < dateadd(day,1,@toDt) and i.createDate < dateadd(day,1,@toDt) ))
	and (@userID is null or u.id = @userID)
	and (@clientName is null or u.fname like @clientName + '%' or u.lname like @clientName + '%')
group by u.fname + ' ' + u.lname, n.id, n.name, loc.name,p.name 
GO

ALTER proc [dbo].[spGetNFT]
@depositCustomerID int = null,
@serialNumbers nvarchar(max) = null,
@serialNum nvarchar(100) = null,
@tokenID int = null,
@name nvarchar(100) = null,
@id int = null,
@appID int = null,
@ownerCustomerID int = null,
@ownerCustomerIDs nvarchar(max) = null,
@tagIDs nvarchar(max) = null,
@logicalOperator tinyint = null,
@lockState int = null,
@taskState int = null,
@locations nvarchar(max) = null,
@brands nvarchar(max) = null,
@models nvarchar(max) = null,
@clientApps nvarchar(max) = null,
@assets nvarchar(max) = null,
@assetID int = null,
@searchType tinyint = null,
@searchPhrase nvarchar(max) = null,
@activeStatus nvarchar(max) = null,

@includeHashrate bit = null,
@includeFilters bit = null,
@includeHistory bit = null,
@operatorUerId int = null
as
	declare @aIDtags table (id int) 
	declare @aIDtags2 table (id int) 

	--declare @aIDhash table (id int, activeStatus tinyint, currentHashrate bigint, avgHashrate bigint)

	declare @nids table (id int)
	declare @aids table (id int, nftID int, activeStatus tinyint, currentHashrate bigint, avgHashrate bigint, upTimeMinutes int)

	if @tagIDs is not null
	begin
		--get all assets for all tags
		declare @tID int
		declare cur CURSOR FORWARD_ONLY FOR 
			SELECT cast(value as int) from string_split(@tagIDs,',')
		open cur
		FETCH NEXT FROM cur into @tID
		WHILE @@FETCH_STATUS = 0
		BEGIN		
			insert into @aIDtags 
			select assetID 
			from nftTag where tagID = @tid

			FETCH NEXT FROM cur into @tID
		end
		close cur
		deallocate cur

		--segment tags by logical operator
		declare @totalTags int
		select @totalTags = (SELECT count(*) from string_split(@tagIDs,','))
		if @logicalOperator = 1 -- AND
			insert into @aIDtags2
			select distinct id
			from @aIDtags 
			group by id
			having count(*) = @totalTags 
		else if @logicalOperator = 3 --NOT
			insert into @aIDtags2
			select distinct c.id
			from customerNftAsset c left join @aIDtags as ids on c.id = ids.id
			where ids.id is null
			and c.deleteDate is null
		else if @logicalOperator = 2 --OR
			insert into @aIDtags2
			select distinct id
			from @aIDtags 
	end

	/*
	insert into @aIDhash
	select a.id, case 
				when max(wLong.assetID) is null and max(wShort.assetID) is null then 0 --unknown
				when max(wShort.assetID) is not null and avg(wShort.hourHashrate) < avg(wVeryLong.hourHashrate) * .8 then 2 --partial 
				when min(isnull(wShort.assetID,0)) is null and max(isnull(wMed.assetID,0)) is not null then 3 --interruption
				when min(isnull(wShort.assetID,0)) is null and max(isnull(wMed.assetID,0)) is null then 4 --inactive
				else 1 --active
			 end
			,avg(wShort.hourHashrate),avg(wLong.hourHashrate)
	from customerNftAsset a 
		left join (select assetID, max(createDate) dt from nftMininStatsWorkers group by assetID) as wShortPrep on a.id = wShortPrep.assetID 
		left join nftMininStatsWorkers wShort on wShort.createDate = wShortPrep.dt and wShort.assetID = wShortPrep.assetID and a.id = wShort.assetID 
		left join nftMininStatsWorkers wMed on wMed.createDate > dateadd(hour,-1,getdate()) and  a.id = wMed.assetID 
		left join nftMininStatsWorkers wLong on wLong.createDate > dateadd(hour,-3,getdate()) and  a.id = wLong.assetID 
		left join nftMininStatsWorkers wVeryLong on wVeryLong.createDate > dateadd(day,-3,getdate()) and a.id = wVeryLong.assetID 
	group by a.id
	*/


	insert into @aids (id,nftID,activeStatus,currentHashrate,avgHashrate,upTimeMinutes) 
	SELECT distinct a.id, n.id,isnull(w.activeStatus,0), w.hourHashrate, w.hour3Hashrate,w.upTimeMinutes 
	FROM customerNft n inner join customerNftAsset a on n.id = a.nftID 
		inner join customerAppNft app on n.id = app.nftID 
		left join @aIDtags2 as tags on a.id = tags.id 
		left join (select nftID, max(createDate) 'dt' from nftMininStatsWorkers group by nftID) as dts on n.id = dts.nftID 
		left join nftMininStatsWorkers w on w.assetID = a.id and w.createDate = dts.dt 
		left join customerNftAssetLock l on a.id = l.assetID 
		left join helpDeskTasks task on a.id = task.assetID and task.createDate > dateadd(month,-2,getdate()) and task.platformID = 1
		left join helpDeskTasks ticket on a.id = ticket.assetID and ticket.createDate > dateadd(month,-2,getdate()) and ticket.platformID != 1
	where
		a.deleteDate is null
		and (@serialNum is null or a.serialNumber = @serialNum)
		and (@id is null or n.id = @id)
		and (@tokenID is null or n.contractTokenID = @tokenID)
		and (@name is null or n.name = @name)
		and (@serialNumbers is null or a.serialNumber in (select value from string_split(@serialNumbers,',')))
		and (@appID is null or app.appID = @appID)
		and (@depositCustomerID is null or n.customerID = @depositCustomerID)
		and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
		and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
		and (@tagIDs is null or tags.id is not null)
		and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
		and (@brands is null or a.brand in (select value from string_split(@brands,',')))
		and (@models is  null or a.name in (select value from string_split(@models,',')))
		and (@clientApps is null or n.depositAppID in (select cast(value as int) from string_split(@clientApps,',')))
		and (@assetID is null or a.id = @assetID)
		and (@assets is null or a.id in (select cast(value as int) from string_split(@assets,',')))
		and (@activeStatus is null or isnull(activeStatus,0) in (select cast(value as int) from string_split(@activeStatus,',')))
		and (@searchType is null 
				or (@searchType in(0,1) and (a.name like @searchPhrase + '%' or a.brand like @searchPhrase + '%'))
				or (@searchType in(0,2) and cast(a.output as nvarchar(20)) like @searchPhrase + '%')
				or (@searchType in(0,3) and a.address like @searchPhrase + '%')
				or (@searchType in(0,4) and (a.ipAddress like @searchPhrase + '%' or a.macAddress like @searchPhrase + '%'))
				or (@searchType in(0,5) and a.internalName like @searchPhrase + '%')
				or (@searchType in(0,9) and (a.serialNumber like @searchPhrase + '%' or a.psuSerialNumber like @searchPhrase + '%'))
			)
		and (@lockState is null
				or (@lockState = 1 and l.assetID is null) --not locked
				or (@lockState = 2 and l.lockBy = @operatorUerId) --locked by me
				or (@lockState = 3 and l.lockBy is not null) --locked by anybody
				or (@lockState = 4 and l.lockBy is not null and l.lockBy != @operatorUerId) --locked by me
			)
		and (@taskState is null
				or (@taskState = 1 and task.id is null) --no task
				or (@taskState = 2 and task.id is not null and task.closeDate is null) --open task
				or (@taskState = 3 and task.id is not null and task.closeDate is not null) --closed task
				or (@taskState = 4 and ticket.id is not null and task.closeDate is null) --open ticket
				or (@taskState = 5 and ticket.id is not null and task.closeDate is not null) --closed ticket
			)

	if @id is not null --during nft create process assets might not be available yet
		insert into @nids select @id
	else
		insert into @nids
		SELECT distinct nftID 
		FROM @aids 


	SELECT n.id,n.createDate,n.startDate,n.type,n.tokenID,n.contractTokenID,n.contractAddress,n.mintTaskID,
		n.depositAppID,n.name,n.serviceAppID,n.serviceFee,n.vendorAppID,vApp.customerid 'vendorCustomerID', n.vendorFees, dApp.bankID, n.harvestData,
		loc.name 'locationName',locationCost,loc.basePriceMarketPairID, 'locationID' = loc.id, 
		n.harvestData, n.pendingBalance, n.pendingBalanceCheckDt   
	FROM customerNft n inner join @nids as ids on n.id = ids.id
		inner join customerNftLocation loc on loc.id = n.locationID  
		left join customerapp dApp on dapp.id = n.depositAppID 
		left join customerapp vApp on vApp.id = n.vendorAppID 

	SELECT 'id' = a.nftID,
		'assetID' = a.id,
		a.serialNumber,
		a.brand, 
		a.name,
		a.description,
		'MinerName' = a.internalName,
		'MinerPower' = a.power,
		'OutputTH' =  a.output,
		a.address,
		a.createDate,
		a.internalName,
		a.ipAddress,
		a.macAddress,
		a.psuSerialNumber,
		ids.activeStatus,
		ids.currentHashrate,
		ids.avgHashrate,
		ids.upTimeMinutes,
		l.lockBy,
		'lockByName' = u.fname + ' ' + u.lname, 
		l.lockByDate,
		'versionStamp' = convert(bigint,l.versionStamp),
		'locationId' = loc.id,
		'locationName' = loc.name,
		a.hostingType,
		a.sellerwarrantydate,
		a.manufwarrantydate 
	FROM customerNftAsset a
		inner join @aids as ids on a.id = ids.id
		inner join customerNft n on n.id = a.nftID 
		inner join customerNftLocation loc on loc.id = n.locationID  
		--inner join @aIDhash as h on a.id = h.id 
		left join customerNftAssetLock l on a.id = l.assetID 
		left join users u on l.lockBy = u.id 

	SELECT n.id, n.preferredFeeAccountID, n.nftID, n.customerID,n.appID,n.ownership, n.createDate , c.coinCode,c.fiatCode, c.name, 'user' = u.fname + ' ' + u.lname
	from customerAppNft n inner join @nids ids on n.nftID = ids.id 
		inner join customer c on c.id = n.customerID 
		inner join users u on c.masterUserID = u.id

	SELECT n.id,
		fees.value('(Description/text())[1]', 'nvarchar(100)') AS Description,
		fees.value('(valueP/text())[1]', 'money') AS valueP,
		fees.value('(valueF/text())[1]', 'money') AS valueF
	FROM customerNft n
		inner join @nids as ids on n.id = ids.id
		cross apply vendorFees.nodes('/ArrayOfNFTFeeDetail/NFTFeeDetail') AS a(fees)

	SELECT n.id,
		fees.value('(name/text())[1]', 'nvarchar(100)') AS name,
		fees.value('(value/text())[1]', 'decimal(8,4)') AS value
	FROM customerNft n
		inner join @nids as ids on n.id = ids.id
		cross apply vendorFees.nodes('/ArrayOfNFTFeeDetail/NFTFeeDetail/extras/NFTFeeDetailExtra') AS a(fees)

	select t.assetID,t.tagID, ts.tag, ts.color, ts.icon, ts.dueDate
	from nftTag t inner join customerNftAsset a on t.assetID = a.id 
		inner join @aids as ids on a.id = ids.id
		inner join nftTags ts on ts.id = t.tagID 

	select att.id, att.type, att.nftId, att.assetID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
	from customerNftAttachment att 
		inner join @nids as ids on att.nftID = ids.id
		inner join users u on u.id = att.createBy 
	where att.deleteDate is null
	UNION
	select att.id, att.type, att.nftId, att.assetID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
	from customerNftAttachment att 
		inner join @aids ids on ids.id = att.assetID
		inner join users u on u.id = att.createBy 
	where att.deleteDate is null

	if @includeHashrate=1
		select a.id, stamp, 'workerName' = a.internalName,  'hashrate' = avg(isnull(hourHashrate,0) / 10000000) * 10000000, 'minHashrate' = min(hourHashrate)
		from nftMininStatsWorkers w inner join customerNftAsset a on a.id = w.assetID 
			inner join @aids as ids on a.id = ids.id
		where stamp >= dateadd(HOUR,-72,getdate())
		group by  a.id, a.internalName, stamp
		order by  a.id, a.internalName, stamp
	else
		select null 'id' where 1=0

	if @includeFilters=1
	begin
		select distinct type=1,brand 'id', brand 'value','parent'='','tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
		where isnull(brand,'') != ''
			and n.customerID = @depositCustomerID
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and a.deleteDate is null
		union

		select distinct type=2,a.name 'id',a.name 'value','parent'=brand,'tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
		where isnull(brand,'') != ''
			and n.customerID = @depositCustomerID
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and a.deleteDate is null
		union

		select distinct type=3,cast(loc.id as varchar(50)), loc.name 'value','parent'='','tag2'='' 
		from customerNftAsset a 
			inner join customerNft n on n.id = a.nftID 
			inner join customerAppNft app on n.id = app.nftID 
			inner join customerNftLocation loc on loc.id = n.locationID  
		where n.customerID = @depositCustomerID
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@ownerCustomerID is null or app.customerID = @ownerCustomerID)
			and (@ownerCustomerIDs is null or app.customerID in (select value from string_split(@ownerCustomerIDs,',')))
			and a.deleteDate is null
		union

		select distinct type=4,cast(c.id as varchar(20)), 'user' = u.fname + ' ' + u.lname, 'parent'='','tag2'=isnull(clientAdd.name,c.name  )
		from customerApp app 
			inner join customerNft n on n.depositAppID = app.id 
			inner join customerNftAsset a on n.id = a.nftID 
			inner join customerAppNft an on n.id = an.nftID 
			--inner join customerNftLocation loc on loc.id = n.locationID  
			inner join customer c on c.id = an.customerID 
			inner join users u on c.masterUserID = u.id 
			left join customerApp clientApp on clientApp.id = an.appID 
			left join destinationProfile clientP on clientP.customerID = @depositCustomerID and clientP.incomingWallet = clientApp.bankID 
			left join customerAddress clientAdd on clientAdd.id = clientP.addressID 
		where n.customerID = @depositCustomerID
			and (@brands is null or a.brand in (select value from string_split(@brands,',')))
			and (@models is  null or a.name in (select value from string_split(@models,',')))
			and (@locations is null or n.locationID in (select cast(value as int) from string_split(@locations,',')))
			and a.deleteDate is null

	end
	else
		select null 'type' where 1=0

	if @includeHistory=1
	begin
		select h.id,h.assetID, h.changeType, h.createDate, 'createBy' = u.fname + ' ' + u.lname, notes, h.changeReason, h.cost , h.fromAddress, h.toAddress, 
			h.poNumber, h.salesNumber, h.shippingCost, h.taxCost, h.trackingNumber 
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID 
			left join users u on u.id= h.createBy
		where h.createDate > dateadd(month,-6,getdate())
			and systemLock is null
		order by h.createDate desc

		select att.id, att.type, att.nftId, att.historyID, att.name, att.filename, att.startDate,att.endDate,att.renewInterval,att.createDate 
		,'createBy' =  u.fname + ' ' + u.lname
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID
		inner join customerNftAttachment att on h.id = att.historyID 
		inner join users u on u.id = att.createBy 
		where att.deleteDate is null
		order by att.createDate desc

		select t.assetID, 'createBy' = u.fname + ' ' + u.lname,t.createDate,t.closeDate,'title' = t.summary, t.url, t.platformID
		from helpDeskTasks t inner join @aids ids on ids.id = t.assetID 
			left join users u on u.id= t.createBy
		where t.createDate > dateadd(month,-6,getdate())
		order by t.createDate desc
	end
	else
	begin
		select 'id'=h.assetID,h.assetID, 'ct'=count(*) 
		from customerNftAssetHistory h inner join @aids ids on ids.id = h.assetID --id=hassetID is dummy data to make it unique
		where h.createDate > dateadd(month,-6,getdate())
			and systemLock is null
		group by h.assetID 

		select att.historyID, 'ct'=0
		from customerNftAttachment att
		where 1=0
		
		select t.assetID, 'ct'=0,
			'ctTask'= sum(case when t.platformID=1 then 1 else 0 end),
			'ctTicket' = sum(case when t.platformID !=1 then 1 else 0 end)
		from helpDeskTasks t inner join @aids ids on ids.id = t.assetID 
		where t.createDate > dateadd(month,-6,getdate())
		and t.closeDate is null
		group by t.assetID 
	end
GO

ALTER proc [dbo].[spGetReportNFTIncome]
@customerID int,
@userID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@clientName nvarchar(300) = null
as

select Client,NFT,Location
	,'units' = max(units.units)
	,'Hosting' = cast(sum(data.Hosting) as numeric(9,2) )
	,'Management' = cast(sum(data.Management) as numeric(9,2))
	,'Invoiced' = cast(sum(data.Hosting) + sum(data.Management) as numeric(9,2))
	,'Balance' = cast(sum(isnull(Balance,0)) as numeric(9,2))
	,'Credits' = cast(sum(isnull(Credits,0)) as numeric(9,2))
	,'Coupons' = cast(sum(isnull(Coupons,0)) as numeric(9,2))
	,'Paid' = cast(sum(isnull(Paid,0)) as numeric(9,2))
	,'Past Due' = cast(sum(isnull([Past Due],0)) as numeric(9,2))
	,'Received' = cast(sum(isnull(Received,0)) as numeric(9,2))
	,'Profile' = combined.Profile 
	,'Pending' = cast(cast(round(max(Pending),5) as decimal(10,5)) as varchar(50))
from
(
	select n.id, u.fname + ' ' + u.lname 'Client', n.name 'NFT', loc.name 'Location', i.id 'invoiceID'
		,'Credits' = 0
		,'Coupons' = 0
		,'Balance' = cast(sum(isnull(tCoin.toAmountFiat,0) ) as numeric(9,2)) --+ isnull(tCR.toAmountFiat,0) + isnull(tCP.toAmountFiat,0)
		,'Paid' = cast(sum(
					isnull(case when tCoin.confirmstatus=2 then tCoin.toAmountFiat end,0)
					--+ isnull(case when tCR.confirmstatus=2 then tCR.toAmountFiat end,0)
					--+ isnull(case when tCP.confirmstatus=2 then tCP.toAmountFiat end,0)
					) as numeric(9,2))
		,'Past Due' = cast(sum(isnull(tCoin.toAmountFiat,0))
					-
				  sum(
					isnull(case when tCoin.confirmstatus=2 then tCoin.toAmountFiat end,0)
					) as numeric(9,2))
		,'Received' = cast(sum(isnull(tIncomeCoin.toAmountFiat,0)) as numeric(9,2)) 
		,'Profile' = pCoin.name
		,'Pending' = cast(cast(round(max(n.pendingBalance),5) as decimal(10,5)) as varchar(50))
	from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
		inner join customer c on c.id = appn.customerID 
		inner join users u on u.id = c.masterUserID
		left join customerAccount a on a.id = appN.preferredFeeAccountID
		inner join customerNftLocation loc on loc.id = n.locationID 
		left join nftIncomeDistributionFees dist on n.id = dist.nftID and dist.feeTypeID = 2
		left join (select min(id) 'id', externalPrivateInvoiceID from transactions group by externalPrivateInvoiceID) tPrep on tPrep.id = dist.feeTransactionID  
		left join payoutInvoice i on i.id = tPrep.externalPrivateInvoiceID 
		inner join customerApp appC1prep on appC1prep.id = appN.appID
		left join customerApp appC1 on appC1.customerid = c.id and appC1.bankID = appC1prep.bankID and appC1.deleteDate is null and appC1.archiveDate is null and appC1.bankName != ''
		left join customerApp appC2 on appC2.groupID = a.appGroupID and appC2.deleteDate is null and appC2.archiveDate is null and appC2.bankName != ''
		left join transactions tCoin on tCoin.externalPrivateInvoiceID = i.id and tCoin.customerID = c.id and tCoin.confirmStatus not in (3,8) and tCoin.type = 6 and (tCoin.fromGroupID = appC1.groupID or tCoin.fromGroupID = appC2.groupID) and tCoin.notes ='hosting'
		left join transactions tIncomeCoin on tIncomeCoin.externalPrivateInvoiceID = i.id and tIncomeCoin.customerID = @customerID and tIncomeCoin.type = 1 and tIncomeCoin.fromCoinCode = tCoin.fromCoinCode
		left join destinationProfile pCoin on tIncomeCoin.destinationProfileID = pCoin.id 
	where n.customerID = @customerID
		and (@fromDt is null or tIncomeCoin.createDate >= @fromDt)
		and (@toDt is null or tIncomeCoin.createDate < dateadd(day,1,@toDt))
		and (@userID is null or u.id = @userID)
		and (@clientName is null or u.fname like @clientName + '%' or u.lname like @clientName + '%')
	group by u.fname + ' ' + u.lname, n.id, n.name, loc.name,pCoin.name,tIncomeCoin.fromCoinCode, i.id

	union	

	select n.id, u.fname + ' ' + u.lname 'Client', n.name 'NFT', loc.name 'Location', i.id 'invoiceID'
		,'Credits' = cast(sum(isnull(tCR.toAmountFiat,0)) as numeric(9,2))
		,'Coupons' = 0
		,'Balance' = cast(sum(isnull(tCR.toAmountFiat,0)) as numeric(9,2))
		,'Paid' = cast(sum(isnull(tCR.toAmountFiat,0)) as numeric(9,2))
		,'Past Due' = 0
		,'Received' = cast(sum(isnull(tIncomeCR.toAmountFiat,0)) as numeric(9,2)) 
		,'Profile' = pCR.name
		,'Pending' = cast(cast(round(max(n.pendingBalance),5) as decimal(10,5)) as varchar(50))
	from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
		inner join customer c on c.id = appn.customerID 
		inner join users u on u.id = c.masterUserID
		inner join customerNftLocation loc on loc.id = n.locationID 
		left join nftIncomeDistributionFees dist on n.id = dist.nftID and dist.feeTypeID = 2
		left join (select min(id) 'id', externalPrivateInvoiceID from transactions group by externalPrivateInvoiceID) tPrep on tPrep.id = dist.feeTransactionID  
		left join payoutInvoice i on i.id = tPrep.externalPrivateInvoiceID 
		left join customerApp appCCR on appCCR.customerID = appN.customerID and appCCR.deleteDate is null and appCCR.archiveDate is null and appCCR.bankName = 'BBWCR'
		left join customerApp appVCR on appVCR.customerID = @customerID and appVCR.deleteDate is null and appVCR.archiveDate is null and appVCR.bankName = 'BBWCR'
		left join transactions tCR on tCR.externalPrivateInvoiceID = i.id and tCR.customerID = c.id and tCR.confirmStatus not in (3,8) and tCR.type = 6 and tCR.fromGroupID = appCCR.groupID and tCR.notes ='hosting'
		left join transactions tIncomeCR on tIncomeCR.externalPrivateInvoiceID = i.id and tIncomeCR.customerID = @customerID and tIncomeCR.type = 1 and tIncomeCR.fromCoinCode = appCCR.bankName
		left join destinationProfile pCR on tIncomeCR.destinationProfileID = pCR.id 
	where n.customerID = @customerID
		and (@fromDt is null or tIncomeCR.createDate >= @fromDt)
		and (@toDt is null or tIncomeCR.createDate < dateadd(day,1,@toDt))
		and (@userID is null or u.id = @userID)
		and (@clientName is null or u.fname like @clientName + '%' or u.lname like @clientName + '%')
	group by u.fname + ' ' + u.lname, n.id, n.name, loc.name,pCR.name,tIncomeCR.fromCoinCode, i.id

	union	

	select n.id, u.fname + ' ' + u.lname 'Client', n.name 'NFT', loc.name 'Location', i.id 'invoiceID'
		,'Credits' = 0
		,'Coupons' = cast(sum(isnull(tCP.toAmountFiat,0)) as numeric(9,2))
		,'Balance' = cast(sum(isnull(tCP.toAmountFiat,0)) as numeric(9,2))
		,'Paid' = cast(sum(isnull(tCP.toAmountFiat,0)) as numeric(9,2))
		,'Past Due' = 0
		,'Received' = cast(sum(isnull(tIncomeCP.toAmountFiat,0)) as numeric(9,2)) 
		,'Profile' = pCP.name
		,'Pending' = cast(cast(round(max(n.pendingBalance),5) as decimal(10,5)) as varchar(50))
	from customerNFT n inner join customerAppNft appN on n.id = appN.nftID 
		inner join customer c on c.id = appn.customerID 
		inner join users u on u.id = c.masterUserID
		inner join customerNftLocation loc on loc.id = n.locationID 
		left join nftIncomeDistributionFees dist on n.id = dist.nftID and dist.feeTypeID = 2
		left join (select min(id) 'id', externalPrivateInvoiceID from transactions group by externalPrivateInvoiceID) tPrep on tPrep.id = dist.feeTransactionID  
		left join payoutInvoice i on i.id = tPrep.externalPrivateInvoiceID 
		left join customerApp appCCP on appCCP.customerID = appN.customerID and appCCP.deleteDate is null and appCCP.archiveDate is null and appCCP.bankName = 'BBWCP'
		left join customerApp appVCP on appVCP.customerID = @customerID and appVCP.deleteDate is null and appVCP.archiveDate is null and appVCP.bankName = 'BBWCP'
		left join transactions tCP on tCP.externalPrivateInvoiceID = i.id and tCP.customerID = c.id and tCP.confirmStatus not in (3,8) and tCP.type = 6 and tCP.fromGroupID = appCCP.groupID and tCP.notes ='hosting'
		left join transactions tIncomeCP on tIncomeCP.externalPrivateInvoiceID = i.id and tIncomeCP.customerID = @customerID and tIncomeCP.type = 1 and tIncomeCP.fromCoinCode = appCCP.bankName
		left join destinationProfile pCP on tIncomeCP.destinationProfileID = pCP.id 
	where n.customerID = @customerID
		and (@fromDt is null or tIncomeCP.createDate >= @fromDt)
		and (@toDt is null or tIncomeCP.createDate < dateadd(day,1,@toDt))
		and (@userID is null or u.id = @userID)
		and (@clientName is null or u.fname like @clientName + '%' or u.lname like @clientName + '%')
	group by u.fname + ' ' + u.lname, n.id, n.name, loc.name,pCP.name,tIncomeCP.fromCoinCode, i.id   
) as combined
	inner join (select nftID, 'units' = count(*) from customerNftAsset where deleteDate is null group by nftID) as units on combined.id = units.nftID 
	left join (select i2.id,'Hosting' = sum(case when items2.groupName like 'Management%' then 0 else qty * amountFiat  end)
						,'Management' = sum(case when items2.groupName like 'Management%' then qty * amountFiat else 0 end)
				from payoutInvoice i2 inner join payoutInvoiceitem items2 on items2.invoiceID = i2.id
				where 
						(@fromDt is null or (createDate >= @fromDt))
					and (@toDt is null or (createDate < dateadd(day,1,@toDt) ))
				group by i2.id 
				) as data on data.id = combined.invoiceID 
group by Client,NFT,Location,Profile
GO

ALTER proc [dbo].[spLoginUser]

	@username nvarchar(100)=null,
	@password nvarchar(100)=null,
	@ipAddress nvarchar(100) = null,
	@inviteID int = null,
	@themeID int = null,

	@clearPass  nvarchar(100) = null,
	@country  nvarchar(50) = null,
	@region  nvarchar(50) = null,
	@postalCode  nvarchar(50) = null,
	@lat float = null,
	@lon float = null,
	@fpPlugin nvarchar(max) = null,
	@fpFonts nvarchar(max) = null,
	@fpOs nvarchar(50) = null,
	@fpOsVersion nvarchar(50) = null,
	@fpBrowser nvarchar(50) = null,
	@fpBrowserVersion nvarchar(50) = null,
	@fpMobile bit = null,
	@fpCookies bit = null,
	@fpResolutionX int = null,
	@fpResolutionY int = null,
	@fpCanvas nvarchar(max) = null,
	@fpCanvasHash nvarchar(max) = null,
	@fpAccept nvarchar(50) = null,
	@fpEncoding nvarchar(50) = null,
	@fpLanguage nvarchar(50) = null,

	@ipFraudScore int = null,
	@ipConnectionType nvarchar(1) = null,
	@ipProxy bit = null,
	@ipVpn bit = null,
	@ipActiveVpn bit = null,
	@ipTor bit = null,
	@ipActiveTor bit = null,
	@ipRecentAbuse bit = null,
	@ipBot bit = null,
	@ipAbuseVelocity tinyint = null,

	@authorizedDevice bit = null,
	@lastLoginDt datetime = null,
	@lastUserId int = null
as

declare @id int, @status int =0, @attempts int = 0, @recentAttempts int = 0, @deviceStatus int=0, @deviceInvalidateDate datetime, 
	@alertMobile nvarchar(100), @alertEmail nvarchar(100), @emailCode nvarchar(100),
	@blockLevel tinyint = 0, @newBlockLevel tinyint = 0, @lastVerification datetime,
	@distanceStatus int = 0, @locationStatus int = 0, @locationDistance int = 0, @timeStatus int = 0, @vpnStatus int = 0, @torStatus int = 0,
	@verificationAttempts int = 0, @securityChanges int = 0, @notificationsChanges int = 0


select @id = id, 
	@blockLevel = isnull(blockLevel,0), 
	@lastVerification = isnull(lastContactVerificationDate,'1/1/2000'),
	@emailCode = emailSecurityCode  
from users u where username = @username

if @id is null
	set @status = 1  --invalid username
else if @blockLevel > 0
	set @status = 2  --invalid credentials
else if (select count(1) from users where username = @username and password = @password and deleteDate is null) = 0
	set @status = 2  --invalid credentials
else if (select count(1) from ipControl where userid= @id) > 0 and (select count(1) from ipControl where userid= @id and ipAddress = @ipAddress and whiteList = 1)  = 0
	set @status = 3 --bad IP


--------------------------
--breach preparation start

if @status = 1
	select @attempts = isnull(
			(select count(*) 
			from userLoginLog 
			where invalidLogin = @status and ipAddress = @ipAddress and dateadd(hour,4,loginDate) > getdate())
			,0)
else if @status in (2,3)
	select @attempts = isnull(
			(select count(*) 
			from userLoginLog 
			where invalidLogin = @status and username = @username and dateadd(hour,4,loginDate) > getdate() and loginDate > @lastVerification)
			,0)
else
	select @recentAttempts = isnull(
			(select count(*) 
			from userLoginLog 
			where invalidLogin > 0 and ipAddress = @ipAddress and dateadd(hour,4,loginDate) > getdate())
			,0)

if @status in (2,3) and @attempts >=5 and isnull(@blockLevel,0) < 2 
begin
	if @authorizedDevice = 1 or @lastUserId = @id  --someone trying to hack into account from owner's device
	begin		
		select @newBlockLevel = case when @attempts < 7 then 1 else 2 end

		update users set 
			blockLevel = @newBlockLevel,
			blockReason = 'excessive logins',
			blockDate = getdate()
		where id = @id

		insert into globalStaffingAudit.dbo.eventLog (dt,typeid,createdBy,customerID,userID,details)
		select getdate(), 5, @id, null,@id, 'blocked'
	end
	else
		select @newBlockLevel = isnull(@blockLevel,0)
end

if @status in (2,3) and @attempts >=5
begin
	update userDevice set invalidateDate = getdate() where userid = @id
end

if @status > 0
	select @alertMobile = case when phoneMobileVerified = 1 then phoneMobileCountryCode + phoneMobile else '' end,
		@alertEmail = case when emailAddressVerified = 1 then emailAddress else '' end
	from users where username = @username and deleteDate is null


--breach preparation end
------------------------

if @status = 0 and @inviteID > 0
begin
	declare @customerID int
	select @customerID = i.customerID 
		from users u inner join userInvite i on  u.emailAddress = i.emailAddress 
	where i.id = @inviteID 
	and u.id = @id

	if @customerID > 0 and not exists(select 1 from userCustomer where userid=@id and customerID = @customerID) 
	begin
		insert into userCustomer 
				(userID
				,customerID 	 
			   ,[allowTransfer]
			   ,[allowProfiles]
			   ,[allowRecipient]
			   ,[allowInvoices]
			   ,[allowUsers]
			   ,[allowDepositSchedule]
			   ,[allowInternalInvoices]
			   ,[allowNftAssets]
			   ,[allowNftAssetsEdit] 
			   ,[allowReportPL]
	           ,[allowReportTransactions]
				)
		select 
			@id,
			customerID,
			allowTransfer,
			allowProfiles,
			allowRecipient,
			allowInvoices,
			allowUsers,
			allowDepositSchedule,
			allowInternalInvoices,
			allowNftAssets,
			allowNftAssetsEdit,
			allowReportPL,
			allowReportTransactions
		from userInvite 
		where id = @inviteID 
	end		
end


declare @deviceID int, @similarDevice int, @locationID int

if @status = 0
begin
	select @deviceID = id, @deviceInvalidateDate = invalidateDate 
	from userDevice 
	where invalidateDate is null
	and userID= @id
	and fpMobile = @fpMobile
	and fpCookies = @fpCookies
	and fpOs = @fpOs 
	and fpOsVersion = @fpOsVersion 
	and fpBrowser = @fpBrowser 
	and fpAccept = @fpAccept 
	and fpLanguage = @fpLanguage 
	and fpEncoding = @fpEncoding 
	and fpCanvasHash = @fpCanvasHash --nvarchar(max)
	and fpPlugin = @fpPlugin --nvarchar(max)
	and fpFonts = @fpFonts --nvarchar(max)
	and fpResolutionX = @fpResolutionX 
	and fpResolutionY = @fpResolutionY 
	and fpBrowserVersion = @fpBrowserVersion 

	if @deviceID is null
	begin
		select top 1 @similarDevice = id from userDevice where invalidateDate is null and userID= @id
			and fpMobile = @fpMobile
			and fpCookies = @fpCookies
			and fpOs = @fpOs 
			and fpOsVersion = @fpOsVersion 
			and fpBrowser = @fpBrowser 
			and fpAccept = @fpAccept 
			and fpLanguage = @fpLanguage 
			and fpEncoding = @fpEncoding 
			and fpCanvasHash = @fpCanvasHash --nvarchar(max)
			and fpPlugin = @fpPlugin --nvarchar(max)
			and fpFonts = @fpFonts

		if @similarDevice is not null
		begin
			select @deviceStatus = 1 --concider as similar device as before as resolution and browser version might of changed
		end
		else
		begin
			select @deviceStatus = 2 --new device
		end

		INSERT INTO [dbo].[userDevice]
				   ([userID]
				   ,[createDate]
				   ,[fpPlugin]
				   ,[fpFonts]
				   ,[fpOs]
				   ,[fpOsVersion]
				   ,[fpBrowser]
				   ,[fpBrowserVersion]
				   ,[fpMobile]
				   ,[fpCookies]
				   ,[fpCanvas]
				   ,[fpCanvasHash]
				   ,[fpAccept]
				   ,[fpEncoding]
				   ,[fpLanguage]
				   ,[fpResolutionX]
				   ,[fpResolutionY])
		Select @id, GETDATE(),
			@fpPlugin, @fpFonts,@fpOs,@fpOsVersion,@fpBrowser,@fpBrowserVersion,@fpMobile,@fpCookies,@fpCanvas,@fpCanvasHash,@fpAccept,@fpEncoding,@fpLanguage,@fpResolutionX,@fpResolutionY

		select @deviceID = SCOPE_IDENTITY()
	end


	if @deviceStatus = 0 --existing device
	begin
		select @locationID = max(id)
		from userDeviceLocation
		where deviceID = @deviceID 
		and ipAddress = @ipAddress 
		and postalCode = @postalCode 
	end
	else if @deviceStatus = 1 --similar to existing device
	begin
		select @locationID = max(id)
		from userDeviceLocation
		where deviceID = @similarDevice  
		and ipAddress = @ipAddress 
		and postalCode = @postalCode 

		set @locationStatus = 1
	end
		
	if @locationID is null
	begin
		declare @originLat float = 40.9002, @originLon float = -73.7815 -- staten island, ny 10306
		select @locationDistance = dbo.CalculateDistance(@originLon,@originLat,@lon,@lat) 
		insert into userDeviceLocation 
			(userID,deviceID,createDate,postalCode,ipAddress,country,region, lat, lon, distance )
		select @id,@deviceID,GETDATE(),@postalCode,@ipAddress,@country,@region, @lat, @lon, @locationDistance  

		select @locationID = SCOPE_IDENTITY()

		set @locationStatus = 2
	end

	insert into userLoginLog (userID, loginDate, invalidLogin,username,password, deviceID, locationID, themeID,
			ipFraudScore, ipConnectionType, ipProxy, ipVpn, ipActiveVpn, ipTor, ipActiveTor, ipRecentAbuse, ipBot, ipAbuseVelocity)
	select @id, getdate(),0,'','',@deviceID,@locationID,@themeID,
		@ipFraudScore, @ipConnectionType, @ipProxy, @ipVpn, @ipActiveVpn, @ipTor, @ipActiveTor, @ipRecentAbuse, @ipBot, @ipAbuseVelocity 
end
else
begin
	insert into userLoginLog (userID, loginDate, ipAddress,invalidLogin,username,password, themeID,
		country, region, postalCode, fpPlugin, fpFonts, fpOs, fpOsVersion, fpBrowser, fpBrowserVersion, fpMobile, fpCookies,fpResolutionX, fpResolutionY, fpCanvas, fpCanvasHash, fpAccept, fpEncoding, fpLanguage,
		ipFraudScore, ipConnectionType, ipProxy, ipVpn, ipActiveVpn, ipTor, ipActiveTor, ipRecentAbuse, ipBot, ipAbuseVelocity)
	select isnull(@id,0),getdate(),@ipAddress, @status, @username, case when @status != 2 then '' else @clearPass + '~' + @password end, @themeID,
		@country, @region, @postalCode, @fpPlugin, @fpFonts, @fpOs, @fpOsVersion, @fpBrowser, @fpBrowserVersion, @fpMobile, @fpCookies, @fpResolutionX, @fpResolutionY, @fpCanvas, @fpCanvasHash, @fpAccept, @fpEncoding,@fpLanguage,
		@ipFraudScore, @ipConnectionType, @ipProxy, @ipVpn, @ipActiveVpn, @ipTor, @ipActiveTor, @ipRecentAbuse, @ipBot, @ipAbuseVelocity
end

-- fraud score start
if @status = 0
begin
	if @locationStatus = 2
	begin
		declare @avgDistance float
		select @avgDistance = avg(d.distance) 
		from userDeviceLocation d
		where id in (
				select top (10) percent d.id
				from userDeviceLocation d inner join userLoginLog l on l.deviceID = d.id 
				where l.userid = @id
					and d.userID = @id
					and l.invalidLogin = 0
					and l.loginDate > dateadd(month,-1,getdate())
				group by d.id
				having count(*) > 5
				order by count(*) desc
			)

		if @avgDistance is null 
			set @distanceStatus = 1
		else if @locationDistance + 10 > @avgDistance or @locationDistance -10 < @avgDistance 
			set @distanceStatus = 2
		else if @locationDistance + 25 > @avgDistance or @locationDistance -25 < @avgDistance 
			set @distanceStatus = 3
	end

	if not exists(select 1
					from (
							select top (80) percent datepart(hour,logindate) 'hr'
							from userLoginLog
							where userid = @id
							and invalidLogin = 0
							and loginDate > dateadd(day,-15,getdate())
							group by datepart(hour,logindate)
							having count(*) >= 2
						 ) as agData
					where hr = datepart(hour,getdate())
			)
	begin
		if exists(select 1
					from (
							select top (90) percent datepart(hour,logindate) 'hr'
							from userLoginLog
							where userid = @id
							and invalidLogin = 0
							and loginDate > dateadd(day,-15,getdate())
							group by datepart(hour,logindate)
							having count(*) >= 2
						 ) as agData
					where hr = datepart(hour,getdate())
				)
			select @timeStatus = 1
		else
		begin
			if exists(select 1 'id'
						from userLoginLog
						where userid = @id
						and invalidLogin = 0
						and loginDate > dateadd(day,-15,getdate())
						group by datepart(hour,logindate)
						having count(*) >= 2
						 ) 
				select @timeStatus = 2
		end
	end

	if @ipvpn = 1 and not exists(select 1  
				from userLoginLog 
				where userid = @id
				and invalidLogin = 0
				and loginDate > dateadd(month,-1,getdate())
				and ipVpn = 1
				group by deviceID, ipAddress  
				having count(*) > 5)
		select @vpnStatus = 1

	if @ipTor = 1 and not exists(select 1  
				from userLoginLog 
				where userid = @id
				and invalidLogin = 0
				and loginDate > dateadd(month,-1,getdate())
				and ipTor = 1
				group by deviceID, ipAddress  
				having count(*) > 5)
		select @ipTor = 1

	select @verificationAttempts = count(1) 
	from globalStaffingAudit.dbo.eventLog 
	where createdBy = @id
	and typeID = 12
	and isnull(flag,0) > 0
	and dt > dateadd(day,-1,getdate())

	select @securityChanges = count(1)
	from globalStaffingAudit.dbo.eventLog 
	where createdBy = @id
	and typeID = 12
	and isnull(flag,0) = 0
	and details in ('ResetPassword','ResetPin','Reset2fa')
	and dt > dateadd(day,-1,getdate())

	select @notificationsChanges = count(*)
	from globalStaffingAudit.dbo.eventLog 
	where createdBy = @id
	and typeID = 12
	and isnull(flag,0) = 0
	and details = 'SaveNotifications'
	and dt > dateadd(day,-1,getdate())
end
-- fraud score end

select @status 'status', @blockLevel 'blockLevel', @newBlockLevel 'newBlockLevel', @attempts 'attempts', @recentAttempts 'recentAttempts', 
		@deviceStatus 'deviceStatus', @deviceInvalidateDate 'invalidateDate',
		@locationStatus 'locationStatus', @timeStatus 'timeStatus', @distanceStatus 'distanceStatus', @vpnStatus 'vpnStatus', @torStatus 'torStatus',
		isnull(@alertMobile,'') 'alertMobile', isnull(@alertEmail,'') 'alertEmail', isnull(@emailCode,'') 'emailSecurityCode', 
		@verificationAttempts 'verificationAttempts', @securityChanges 'securityChanges', @notificationsChanges 'notificationsChanges'

select c.*,
	th.url 'themeURL',
	--b.tempWalletLastBlock,
	--b.refundWalletLastBlock,
	preferedCustomer,
	allowTransfer,
	allowProfiles,
	allowRecipient,
	allowInvoices,
	allowInternalInvoices,
	allowUsers,
	allowDepositSchedule,
	allowNftAssets,
	allowNftAssetsEdit,
	allowReportPL,
	allowReportTransactions,
	'timeStamp' = isnull(convert(bigInt,c.versionStamp),-1),
	'exchangeApiKey' = binanceApps.apiKey,
	'exchangeSecretKeyID' = binanceApps.secretKeyID,
	'exchangeProxy' = binanceApps.proxy,
	'exchangeApiKeyA' = binanceAppsA.apiKey,
	'exchangeSecretKeyIDA' = binanceAppsA.secretKeyID,
	'exchangeProxyA' = binanceAppsA.proxy,
	'secretKeyID' = coinbaseApps.secretKeyID,
	'apiKey' = coinbaseApps.apiKey,
	'proxy' = coinbaseApps.proxy,
	'kycApprove' = kyc.approveDate,
	'kycID' = kyc.id,
	'kycMasterUserBlock' = masterU.kycBlockLevel,
	'masterUserBlock' = masterU.blockLevel,
	'masterCustomerID' = config.masterCustomerID,
	'newProfiles' = profiles.ct,
	'avgPayment' = avgPayment.amount,
	'giftCards' = giftCards.ct 
from customer c 
	inner join theme th on th.id = c.themeID 
	inner join userCustomer uc on c.id = uc.customerID 
	--inner join walletBlocks b on c.id = b.customerID and blockchain ='ETH'
	inner join users masterU on masterU.id =  c.masterUserID 
	left join (select customerID,apiKey,secretKeyID,zi.proxy 
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 1 and locked = 1 and lockedType = 1 and deleteDate is null group by customerID)) as binanceApps on c.id = binanceApps.customerID 
	left join (select customerID,apiKey,secretKeyID,zi.proxy 
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 1 and locked = 1 and lockedType = 2 and deleteDate is null group by customerID)) as binanceAppsA on c.id = binanceAppsA.customerID 
	left join (select customerID,apiKey,secretKeyID,zi.proxy 
					from customerApp 
						left join proxyZoneItem zi on customerApp.proxyID = zi.id 
					where customerApp.id in (select min(id) id from customerApp where exchangeID = 2 and deleteDate is null group by customerID)) as coinbaseApps on c.id = coinbaseApps.customerID 
	left join (select customerID, count(*) 'ct'
					from destinationProfile 
					where createBy = @id 
					and createDate > dateadd(day,-1,getdate())
					group by customerID) as profiles on c.id = profiles.customerID 
	left join (select customerID, avg(fromAmountFiat) 'amount'
					from transactions 
					where createBy = @id
					and createDate > dateadd(month,-1,getdate())
					and type in (5,6)
					group by customerID) as avgPayment on c.id = avgPayment.customerID 
	left join (select t.customerID, count(*) 'ct'
					from destinationProfile p inner join transactions t on p.id = t.destinationProfileID 
					where t.createBy = @id
					and t.createDate > dateadd(day,-1,getdate())
					and p.name like 'Gift Card %'
					group by t.customerID) as giftCards on c.id = giftCards.customerID  
	left join kycField kyc on c.id = kyc.customerID
	left join config on c.id = config.masterCustomerID 
where @status=0 and uc.userID = @id
order by c.name 

select distinct cc.*, et.decimals ,et.contractAddress,  uc.customerID, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID 
from customerCoinCode cc 
	inner join userCustomer uc on cc.customerID = uc.customerID and uc.userID = @id
	left outer join etherToken et on cc.coinCode = et.coinCode and et.network = cc.network 
where @status=0 and userID = @id


select 
	w.[id]
	,w.[customerID]
	,w.[typeID]
	,w.[name]
	,w.[investAPR]
	,w.[autoInvest]
	,w.[autoInvestStartDate]
	,b.storageLastBlock lastBlock
	,w.[deleteDate]
	,w.[updateBy]
	,w.[updateDate]
	,w.[favorite]
	,w.appGroupID
	,'appID' = app.id
	,'plaidID' = app.[plaidID]
	,app.exchangeID 
	,w.[checkBalance]
	,w.[balanceLastCheckDt]
	,'balanceLastError' = case when w.[balanceLastError] is not null and zi.status = 3 then 'Invalid Proxy' else w.[balanceLastError] end
	,'address' = app.bankID
	,'privateKeyID' = app.secretKeyID
	,'signerKeyID' = app.signerKeyID 
	,'coinCode' = isnull(app.bankName,'USDC')
	,'network' = isnull(app.network,'ETH')
	,app.apiKey 
	,w.displayOrder
	,app.bbWallet
	,app.bbSecretKeyID
	,app.bbCoinCode
	,app.secretKeyExposedDate
	,app.investTypeID  
	,app.lockedType
	,app.isCredit
	,app.providerId
from customerAccount w 
	inner join walletBlocks b on w.customerID = b.customerID and blockchain ='ETH'
	inner join userCustomer uc on w.customerID = uc.customerID and uc.userID = @id
	inner join vCustomerApp app on app.groupID = w.appGroupID 
	left join proxyZoneitem zi on app.proxyID = zi.id 
where @status = 0 and userID = @id
and w.deletedate is null
and typeID != 7 --internal use

select u.* 
	,'kycApprove' = kyc.approveDate 
	,'kycID' = kyc.id 
	,'lastCustomerID' = (select top 1 case when details in ('session expired') then customerID else null end
						from globalStaffingAudit.dbo.eventLog 
						where createdBy = @id
						and typeID = 9
						order by dt desc)
from users u left join kycField kyc on u.id = kyc.userID and kyc.customerID is null
where @status=0 and u.id = @id

select n.*
from userCustomerNotification n 
where @status=0 and userid = @id

select * 
from userDestinationProfile 
where @status=0 and userid = @id
GO

ALTER proc [dbo].[spGetIntermediateProfile]
	@id int
as
	if @id > 0
		select p.*, t.url 'themeURL'  
		from intermediateProfile p inner join theme t on t.id = p.themeid 
		where p.id=@id
	else
		select p.id, p.entryWallet, p.privateKeyID, entryWalletBTC, privateKeyIDBTC, 'lastTransaction' = max(t.dt), tt.url 'themeURL'
		from intermediateProfile p 
			inner join theme tt on tt.id = p.themeid 
			left join intermediateTransaction t on p.id = t.intermediateProfileID 
			left join intermediateBalance b on p.id =  b.profileID 
		where (entryWallet is not null or entryWalletBTC is not null)
	--	and p.id = 22357
		group by p.id, p.entryWallet, p.privateKeyID, entryWalletBTC, privateKeyIDBTC, tt.url
		having 	dateadd(day,2,isnull(max(t.dt), getdate())) < getdate()
			and dateadd(day,5,isnull(max(t.dt), '1/1/2000')) > getdate()
			and dateadd(day,1,isnull(max(b.lastCheckDate), max(t.dt))) < getdate() 
GO

ALTER proc [dbo].[spGetCommission]
@customerID int = null,
@fromDt datetime = null,
@toDt datetime = null,
@forPayout bit = null,
@forDashboard bit = null,
@sourceWallet nvarchar(500) = null
as

if @forPayout = 1
begin
	select com.customerID, 
			round(sum(com.amount),2) 'amount', 
			STRING_AGG(com.id, ',') AS ids, 
			app.bankID, 
			app.bbWallet, 
			th.url 'themeURL',
			min(payoutTransactionID) 'payoutTransactionID', 
			min(p.id) 'incomeProfileID',
			min(p3.addressID) 'incomeAddessID',
			min(p3.publicAddressID) 'incomePublicAddressID',
			th.masterCustomerID,
			pMaster.id 'masterProfileID'
	from commission com
		inner join customer c on c.id = com.customerID 
		inner join theme th on th.id = c.themeID 
		inner join destinationProfile pMaster on pMaster.customerID = th.masterCustomerID and pMaster.incomingTransfer = 1 and pMaster.deleteDate is null
		inner join customerAccount w on com.customerID = w.customerID and w.typeID = 1
		inner join vCustomerApp app on w.appGroupID = app.groupID 
		left join (select min(id) 'id',customerID from destinationProfile where incomingWallet = @sourceWallet and deleteDate is null group by customerID) as p on com.customerID = p.customerID 
		left join (select min(id) 'id',customerID from destinationProfile where incomingTransfer = 1 and deleteDate is null group by customerID) as p2 on com.customerID = p2.customerID 
		left join destinationProfile p3 on p2.id = p3.id
	where status = 1
	group by com.customerID, app.bankID,app.bbWallet, th.url,th.masterCustomerID,pMaster.id
	having sum(com.amount) > 500

	select id from destinationProfile where customerid = (select masterCustomerID from config) and incomingTransfer = 1
end
else if @forDashboard = 1
begin
	select 'pending' = isnull((select sum(amount)
						from commission
						where status = 1
						and customerid = @customerID),0),
		   'lifetime' = isnull((select sum(amount)
						from commission
						where status = 2
						and customerid = @customerID),0),
		   'referral' = isnull((select count(*)
						from customer 
						where activeStatus = 1
						and referredby = @customerID),0)
						+
						isnull((select count(*)
						from customer c inner join theme t on t.id = c.themeID
						where t.profitShareCustomerID = @customerID 
						and c.activeStatus = 1),0)
end
else
begin
	select c1.id, c1.name, c1.tag,
		'paid' = sum(case when com.status=2 then com.amount else 0 end),
		'pending' = sum(case when com.status=1 then com.amount else 0 end),
		'transactions' = count(com.id)
	from commission com inner join customer c1 on c1.id = com.customerID 
	where (@customerID is null or c1.id = @customerID)
	and (@fromDt is null or com.createDate >= @fromDt)
	and (@toDt is null or com.createDate <= @toDt)  
	group by c1.id, c1.name, c1.tag
	order by sum(com.amount) desc

	select com.id,com.createDate, com.customerID, com.transactionAmount, com.amount, c.name, com.status
	from commission com left join customer c on c.id = com.transactionCustomerID 
	where (@customerID is null or com.customerID = @customerID)
	and (@fromDt is null or com.createDate >= @fromDt)
	and (@toDt is null or com.createDate <= @toDt)  
	order by com.createDate desc
end
GO

ALTER proc [dbo].[spGetAvailable]
@customerID int,
@walletAddress nvarchar(500),
@coinCode nvarchar(50) = ''
as


select 'availableFiat' = avail.amountFiat,
	'availableCoin' = avail.amountCoin,
	'waitingTransaction' =  avail.amountFiatPending,
	'amountFiatTotal' = avail.amountFiatTotal,
	'interestFiatPending' = avail.interestFiatPending,
	'dt' = avail.dt,
	'amountEarned' = avail.amountEarned
from dbo.ftAvailableBalanaceV2(@customerID, @walletAddress, 0, @coinCode) as avail
GO

ALTER proc [dbo].[spGetGasCollection]
@gasPrice money
as
select info.customerID,
	'amount' = info.amount * -1,
	info.dt,
	'walletAddress' = app.bankID,
	'coinCode' = isnull(app.bankName,'USDC'),
	'network' = isnull(app.network,'ETH'),
	c.feeServiceWallet,
	ab.amountCoin ,
	'flag' = case 
				when daysWait = 0 then 0
				when dateadd(day,daysWait,info.dt) < getdate() then 1
				when dateadd(day,1,info.dt) < getdate() then 2
			end

from (
		select f.customerID, 'amount' = sum(amount), 'dt' = max(trans.createDate )
		from transactionFees f 
			inner join (select customerID, max(createDate) 'createDate' 
						from transactions 
						where type != 1 and confirmStatus !=3 
						group by customerid) as trans on f.customerID = trans.customerID 
			left join (select distinct customerID 
						from transactions 
						where type = 10 and confirmStatus in (1,4,5,6,7,8)) as sTrans on f.customerID = sTrans.customerID 
		where sTrans.customerID is null
		group by f.customerid
		having sum(amount) < 0
	) as info
	inner join customer c on c.id = info.customerID 
	inner join customerAccount w on c.id = w.customerID and w.typeID = 1
	inner join vCustomerApp app on w.appGroupID = app.groupID 
	cross apply gasStationSetting
	cross apply dbo.ftAvailableBalanaceV2(c.id,app.bankID,0,app.bankName) as ab
where 
	(
	(dateadd(day,daysWait,info.dt) < getdate() and amount < 0 )
	OR
	(dateadd(day,1,info.dt) < getdate() and amount < minAmount)
	)
	and (maxGasCost > @gasPrice or app.bbWallet is not null)
	and (amount * -1) > @gasPrice * 2
GO

ALTER proc [dbo].[spGetNFTforFee]
as
	declare @nfts table (nftID int, customerID int, totalCoin decimal(38, 18), totalFiat money, 
						lastServiceBillDate datetime, lastVendorBillDate datetime, lastDepositID int, extServiceFeeID int, extHostingFeeID int, extHostingFeeMinCoin nvarchar(6), extHostingFeeMaxCoin nvarchar(6),
						prefFromWallet nvarchar(50), prefFromWalletBB nvarchar(50), prefFromCoinCode nvarchar(20), prefFromNetwork nvarchar(20), prefFromAccounID int )

	insert into @nfts (nftID,customerID,totalCoin,totalFiat,lastServiceBillDate,lastVendorBillDate,lastDepositID,extServiceFeeID,extHostingFeeID)
	select 'nftID' = i.tokenId, tC.customerID,
		'totalCoin'=sum(d.amountCoin), 'totalFiat'=sum(d.amountFiat),
		'lastServiceBillDate' = isnull(
								(select max(f.createDate) from nftIncomeDistributionFees f inner join transactions t on f.feeTransactionID = t.id and t.confirmStatus != 3 and t.customerID = tc.customerID where f.nftID =i.tokenId and f.feeTypeID=1), --new way
								(select max(createDate) from transactions where type = 6 and confirmStatus != 3 and notes = 'service' and customerid = tC.customerID) --old way
								),
		'lastVendorBillDate' =  isnull(
								(select max(f.createDate) from nftIncomeDistributionFees f inner join transactions t on f.feeTransactionID = t.id and t.confirmStatus != 3 and t.customerID = tc.customerID where f.nftID =i.tokenId and f.feeTypeID=2), --new way
								(select max(createDate) from transactions where type = 6 and confirmStatus != 3 and notes = 'hosting' and customerid = tC.customerID) --old way
								),
		'lastDepositID' = max(tc.ID),
		'extServiceFeeID' = case when max(tc.ID) > max(tService.id) then null else max(tService.id) end,
		'extHostingFeeID' = case when max(tc.ID) > max(tHosting.id) then null else max(tHosting.id) end
	from nftIncomeDistribution d 
		inner join nftIncome i on i.id = d.nftIncomeId 
		inner join transactions tD on d.transactionId = tD.id
		inner join transactions tC on tD.txIDBB = tC.txIDBB and tC.type=1 and tC.confirmStatus != 3
		left join transactions tHosting on tHosting.parentTransactionID = tC.id and tHosting.notes = 'hosting' and tHosting.confirmStatus != 3 and tHosting.id > d.transactionId 
		left join transactions tService on tService.parentTransactionID = tC.id and tService.notes = 'service' and tService.confirmStatus != 3 and tService.id > d.transactionId 
	where feeIssued is null
	and d.status = 100
	group by i.tokenId, tC.customerID

	update @nfts set
		prefFromAccounID = app.preferredFeeAccountID,
		prefFromWallet = payApp.bankID, 
		prefFromWalletBB = payApp.bbWallet, 
		prefFromCoinCode = payApp.bankName, 
		prefFromNetwork = payApp.network
	from @nfts as ids inner join customerAppNft app on app.customerID = ids.customerID and app.nftID = ids.nftID 
		left join customerAccount acc on acc.id = app.preferredFeeAccountID 
		left join vCustomerApp payApp on payApp.customerID = acc.customerID and payApp.groupID = acc.appGroupID 

	update @nfts set
		extHostingFeeMinCoin = c1,
		extHostingFeeMaxCoin = c2
	from 
		(select t.parentTransactionID, min(t.fromCoinCode) c1 , max(t.fromCoinCode ) c2
		from transactions t inner join @nfts nfts on t.parentTransactionID = nfts.lastDepositID and t.notes = 'hosting' and t.confirmStatus != 3 and t.type = 6
		group by t.parentTransactionID) data 
		inner join @nfts nfts on nfts.lastDepositID =  data.parentTransactionID 

	select ids.customerID, u.fname, u.lname, u.emailAddress, u.phoneMobileCountryCode, u.phoneMobile, t.id, t.url      
	from (select distinct customerid from @nfts) ids 
		inner join customer c on c.id = ids.customerID 
		inner join users u on u.id = c.masterUserID 
		inner join theme t on t.id = c.themeID 

	select distinct cc.*, et.contractAddress, et.decimals, et.bbCoinCode, et.bbContractAddress, et.isCredit, et.creditCustomerID 
	from dbo.customerCoinCode cc inner join @nfts nfts on cc.customerID = nfts.customerID 
	inner join etherToken et on cc.coinCode = et.coinCode and cc.network = et.network  

	select n.id, n.serviceFee, n.serviceAppID, 'serviceWallet' = sapp.bankID, 'serviceWalletBB' = sapp.bbWallet, 'serviceCoinCode' = sApp.bankName, 'serviceNetwork' = sApp.network,
			n.vendorFees,n.vendorAppID, 'vendorWallet' = vapp.bankID, 'vendorWalletBB' =vapp.bbWallet, 'vendorCoinCode' = vApp.bankName, 'vendorNetwork' = vApp.network,
			'lastServiceBillDate' = isnull(case when n.startDate > lastServiceBillDate then n.startDate else lastServiceBillDate end ,isnull(n.startDate,n.createDate)),
			'lastVendorBillDate' = isnull(case when n.startDate > lastVendorBillDate then n.startDate else lastVendorBillDate end,isnull(n.startDate,n.createDate)),
			'startDate' = isnull(n.startDate,n.createDate),
			extServiceFeeID,extHostingFeeID,extHostingFeeMinCoin,extHostingFeeMaxCoin,
			nfts.customerID, totalCoin, totalFiat,
			c.fiatCode,
			locationCost,
			prefFromAccounID,
			prefFromWallet,
			prefFromWalletBB,
			prefFromCoinCode,
			prefFromNetwork,
			'vendorWalletCredit' = cAppCredit.bankID,
			'baseCost' = case when loc.basePriceMarketPairID is null then 0 else isnull(
																				(select avg([close]) 
																					from marketCandle 
																					where pairID = loc.basePriceMarketPairID 
																					and [date] >=  isnull(case when n.startDate > lastVendorBillDate then n.startDate else lastVendorBillDate end,isnull(n.startDate,n.createDate))
																				),-1) end			
	from customerNft n inner join @nfts nfts on n.id = nfts.nftID
		inner join customerNftLocation loc on loc.id = n.locationID 
		inner join customer c on c.id = nfts.customerID 
		left join customerApp sApp on sApp.id = n.serviceAppID 
		left join customerApp vApp on vApp.id = n.vendorAppID 
		left join (select distinct customerid, bankID from vCustomerApp where isCredit=1) as cAppCredit on n.customerID = cAppCredit.customerID 

	select nfts.nftID, t.createDate,  t.id, t.fromWallet,t.fromWalletBB,t.fromNetwork,t.fromCoinCode,t.toCoinCode,t.toWallet,t.toWalletBB,t.network,t.toGroupID     
	from transactions t inner join @nfts nfts on t.id = nfts.lastDepositID 

	select s.nftID, s.stamp, 'dt'=convert(datetime,Convert(date, s.stamp )), 'hr' = datepart(HOUR,s.stamp), 'active'=activeMiners, 'total'=totalMiners, 'inactive' = s.inactiveWorkers, 'registredWorkers' = w.total, 'hashrate' = isnull(s.hashrate,-1), 'rejectrate' = isnull(s.rejectRate,0)
	from nftMiningStats s inner join @nfts nfts on s.nftID = nfts.nftID 
		inner join (select max(id) 'id'
					from nftMiningStats ss inner join @nfts nfts on ss.nftID = nfts.nftID 
					where createDate >= isnull(dateadd(day,-1,lastVendorBillDate),dateadd(month,-6,getdate()))
					group by ss.nftID, ss.stamp) as ids on s.id = ids.id 
		left join (select nftID,stamp,count(*) 'total' 
					from nftMininStatsWorkers 
					where hourHashrate > 0 
					group by nftID,stamp) as w on w.nftID = s.nftID and w.stamp = s.stamp 
	order by s.nftID, s.stamp



	select 'nftID' = i.tokenId, d.id 
	from nftIncomeDistribution d 
		inner join nftIncome i on i.id = d.nftIncomeId 
		inner join @nfts nfts on i.tokenId = nfts.nftID 
	where feeIssued is null
	--and d.createDate < Convert(date, getdate() )

	SELECT [id]
		  ,a.[nftID]
		  ,[createDate]
		  ,[name]
		  ,[serialNumber]
		  ,[internalName] 'minerName'
		  ,[description]
		  ,[power] 'minerpower'
		  ,[output] 'outputTH'
		  ,[psuSerialNumber]
		  ,[ipAddress]
		  ,[macAddress]
		  ,[address]
		  ,[brand]
	from customerNftAsset a
		inner join @nfts as ids on a.nftID = ids.nftID
	where a.deleteDate is null

	select app.customerID, app.bankID, app.bankName, app.groupID
		,'balance' = b.amountCoin 
	from customerapp app inner join customer c on c.id = app.customerID
		inner join @nfts as ids on ids.customerID = c.id 
		inner join etherToken t on t.coinCode = app.bankName and t.isCredit = 1
		cross apply dbo.ftAvailableBalanaceV2(app.customerID,app.bankID,0,app.bankName) b
GO

ALTER proc [dbo].[spGetReport]
@type int 
as

if @type = 1 --ledger vs blockchain
begin
	select a.id 'aid', c.id 'cid', c.name 'Customer', cast(cast(a.balanceLastCheckDt as date) as varchar(30)) 'check date', a.balanceLastError 'mismatch' 
	from customerAccount a inner join customer c on c.id = a.customerID 
	where a.typeid=1 and a.balanceLastError != ''
end
else if @type = 2 --gas station balance
begin
	select c.id 'cid', c.name 'Customer', sum(amount) 'balance', cast(cast(max(case when spent < 0 then createDate else null end) as date) as varchar(30)) 'last transaction'
	from transactionFees f inner join customer c on c.id = f.customerID 
	group by c.id, c.name
	order by sum(amount)
end
else if @type = 3 --NFT Distribution
begin
	select --nft.id, inc.amountCoin 'incomeCoin', tInc.id 'incTid', dist.amountCoin 'distCoin',dist.transactionId 'distTid',tHosting.fromAmount 'hostingCoin',tService.fromAmount 'serviceCoin',
		nft.name 'nft', c.name,  cast(cast(inc.createDate as date) as varchar(30)) 'createDate', inc.amountFiat 'incomeFiat',
		dist.amountFiat 'distFiat', 
		 tHosting.fromAmountFiat 'hostingFiat',
		 tService.fromAmountFiat 'serviceFiat'
	from customerNft nft inner join nftIncome inc on nft.id = inc.tokenId 
		inner join nftIncomeDistribution dist on inc.id = dist.nftIncomeId 
		inner join customerApp app on app.id = dist.customerAppID 
		inner join customer c on c.id = app.customerID 
		left join transactions tDist on tDist.id = dist.transactionId 
		left join transactions tInc on tInc.type = 1 and tDist.txIDBB = tInc.txIDBB 
		left join transactions tHosting on tHosting.parentTransactionID = tInc.id and tHosting.notes = 'hosting' and tHosting.confirmStatus != 3
		left join transactions tService on tService.parentTransactionID = tInc.id and tService.notes = 'service' and tService.confirmStatus != 3
	where dist.createDate >= dateadd(month,-2,getdate())
	order by inc.createDate 
end
else if @type = 4 --running totals
begin
	declare @fromDt datetime = dateadd(month,-2,getdate()),
			@toDt datetime = getdate()

	select countryCode, count(userid) 'users' 
	from kycField 
	where approveDate is not null and approveDate >= '4/11/2022'
	group by countryCode
	order by 1

	select countryCode
		,DATEADD(dd, 7-(DATEPART(dw, convert(date,approveDate))), convert(date,approveDate)) 'weekEnd'
		, count(userid)
			+ (select count(userid) from kycField where countryCode = k.countryCode and convert(date,approveDate) <= DATEADD(dd, 7-(DATEPART(dw, convert(date,k.approveDate))), convert(date,k.approveDate)))  'users' 
	from kycField k
	where approveDate is not null 
	group by countryCode, DATEADD(dd, 7-(DATEPART(dw, convert(date,approveDate))), convert(date,approveDate))
	order by 1,2

	select kyc.countryCode,
		'in-EUR' = sum(case when t.customerid != 33 and type in (1) then toAmountFiat else 0 end),
		'out-EUR' = sum(case when t.customerid != 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end),
		'cochainIn-EUR' = sum(case when t.customerid = 33 and type in (1) then toAmountFiat else 0 end),
		'cochainOut-EUR' = sum(case when t.customerid = 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end)
	From transactions t 
		inner join customer c on c.id = t.customerID 
		inner join kycField kyc on kyc.userID = c.masterUserID 
	where t.createDate >= '4/11/2022'
	and confirmStatus=2 and type not in (8)
	and (kyc.approveDate is not null or c.id = 33)
	group by kyc.countryCode 
	order by 1

	select kyc.countryCode,
		'weekStart' = DATEADD(dd, -(DATEPART(dw, convert(date,t.createDate))-1), convert(date,t.createDate)),
		'weekEnd' = DATEADD(dd, 7-(DATEPART(dw, convert(date,t.createDate))), convert(date,t.createDate)),
		'in-EUR' = sum(case when t.customerid != 33 and type in (1) then toAmountFiat else 0 end),
		'out-EUR' = sum(case when t.customerid != 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end),
		'cochainIn-EUR' = sum(case when t.customerid = 33 and type in (1) then toAmountFiat else 0 end),
		'cochainOut-EUR' = sum(case when t.customerid = 33 and type in (2,3,5,6,10) then fromAmountFiat else 0 end)
	From transactions t 
		inner join customer c on c.id = t.customerID 
		inner join kycField kyc on kyc.userID = c.masterUserID 
	where t.createDate >= @fromDt and t.createDate < @toDt 
	and confirmStatus=2 and type not in (8)
	and (kyc.approveDate is not null or c.id = 33)
	group by kyc.countryCode ,
		DATEADD(dd, -(DATEPART(dw, convert(date,t.createDate))-1), convert(date,t.createDate)),
		DATEADD(dd, 7-(DATEPART(dw, convert(date,t.createDate))), convert(date,t.createDate))
	order by 1,2

	select sum(avail.amountCoin) 'coin', bankName 
	from customerapp app
		cross apply dbo.ftAvailableBalanaceV2(app.customerID,app.bankID,0,app.bankName) avail
	where customerId in (select id from customer where id !=33 and  masterUserID in (select userid from kycField where approveDate is not null))
	and deleteDate is null
	and exchangeID is null
	and plaidID is null
	and investTypeID is null
	and secretKeyID is not null
	and bankName != ''
	group by bankName 
	order by 1
end
GO
