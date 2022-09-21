ALTER       proc [dbo].[spGetInvoiceToSync]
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