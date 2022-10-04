CREATE OR ALTER  proc [dbo].[spGetTransactionsForAgreement]
as

insert transactionAgreements(dt,agreementID,transactionID,amount)
select t.createDate,tap.agreementID,t.id,-t.fromAmountFiat from transactions t 
inner join transactions tp on t.parentTransactionID =tp.id 
left outer join (select distinct transactionid,agreementid from transactionAgreements) as ta on t.id=ta.transactionID
left outer join (select transactionid,max(agreementid) 'agreementid' from transactionAgreements group by transactionID) as  tap on tp.id=tap.transactionID
where t.type=8 and ta.agreementID is null and t.parentTransactionID >0 and tap.agreementID >0 and t.destinationProfileID>0

/*
select 'createDate' =  convert(date,t.createDate)
	,ca.triggerID 
	,'company' = tr.signerName  --min(ca.company)
	,'emailAddress' = min(ca.emailAddress)
	,'amount' = sum(fromAmountFiat)
	,tr.url
	,tr.rightSignatureAPI 
	,tr.ratio
from transactions t inner join destinationProfile p on t.destinationProfileID = p.id
	inner join customerAddress ca on p.addressID = ca.id 
	inner join agreementTrigger tr on tr.id = ca.triggerID 
	left join agreement a on t.agreementID = a.id 
where t.type in (5,6,7)
	and ca.triggerID is not null
	and a.id is null
	and t.createDate < convert(date,getdate())
	and ca.emailAddress != ''
	and ca.company != ''
	and t.destinationProfileID >0
group by convert(date,t.createDate), ca.triggerID , tr.url, tr.rightSignatureAPI, tr.signerName, tr.ratio   
*/

select t.*, ca.triggerID, ca.emailAddress, tr.url, tr.rightSignatureAPI, tr.signerName, isnull(ta.agreementAmount,0) agreementAmount,tr.ratio 
	,'additionalReserve' = 0
	,'feeStatus' = 0
	,'gasStatus' = 0
	,c.themeID
from transactions t
	inner join destinationProfile p on t.destinationProfileID = p.id
	inner join customerAddress ca on p.addressID = ca.id 
	inner join agreementTrigger tr on tr.id = ca.triggerID 
	left outer join (select transactionID, sum(amount) agreementAmount from transactionAgreements group by transactionID ) ta on t.id = ta.transactionID 
	LEFT JOIN dbo.customer c ON c.id = t.customerID
where t.type in (5,6,7) 
	and t.createDate < convert(date,getdate())
	and t.fromAmountFiat <> isnull(ta.agreementAmount,0)
	and t.createDate >= isnull(tr.startDate, '1/1/2000') 
	and confirmStatus not in (1,3)

select a.triggerID, agreementID, sum(ta.amount) s, min(a.amount) a
from transactionAgreements ta
left outer join agreement a on ta.agreementID = a.id 
group by a.triggerID, ta.agreementID 
having sum(ta.amount) <> min(a.amount)


select 'dt' = min(t.createDate)
	,a.id 
	,a.counterID 
	,a.amount
	,a.triggerID   
	,tr.ratio 
	,tr.rightSignatureAPI 
	,tr.url 
	,tr.signerName
	,'email' = min(ca.emailAddress)
from agreement a inner join agreementTrigger tr on tr.id = a.triggerID 
	inner join transactionAgreements ta on a.id = ta.agreementID 
	inner join transactions t on t.id = ta.transactionID 
	inner join destinationProfile p on t.destinationProfileID = p.id
	inner join customerAddress ca on p.addressID = ca.id 
where a.documentID is null and a.status is null and a.lastError like 'retry%'
group by a.id 
	,a.counterID 
	,a.amount
	,a.triggerID   
	,tr.ratio 
	,tr.rightSignatureAPI 
	,tr.url 
	,tr.signerName

GO

