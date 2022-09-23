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

create or alter proc [dbo].[spGetReportCredits]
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