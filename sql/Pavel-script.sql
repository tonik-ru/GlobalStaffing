create or ALTER proc [dbo].[spGetAppBalanceForCheck]
	@appGroupID int=0
as

drop table if exists #t

declare @tCheck table(id int, customerID int, groupID int, bankID nvarchar(200),  
					doGoodnessCheck int, coinCode nvarchar(100), network nvarchar(20), bbWallet nvarchar(200), 
					bbCoinCode nvarchar(100), lastTxID int)


select groupID, 0 doGoodnessCheck 
into #t
from
	(select fromGroupID groupID, count(*) cnt from transactions with(nolock)
	where
		(type in (5,6) and confirmStatus in (4,5,6,7,9))
		or (type in (9) and confirmStatus in (4,5,6,7,8,9))
	group by fromGroupID 
	union all
	select toGroupID groupID, count(*) cnt from transactions with(nolock)
	where
		(type in (5,6) and confirmStatus in (4,5,6,7,9))
		or (type in (9) and confirmStatus in (4,5,6,7,8,9))
	group by toGroupID ) tt where groupID is not null group by groupID 


insert into @tCheck(id,customerID,groupID,bankID,doGoodnessCheck,coinCode,network,bbWallet,bbCoinCode,lastTxID)
select a.id, a.customerID, a.groupID, a.bankID, 
ISNULL((select doGoodnessCheck from #t t where a.groupID =t.groupID ), 1) doGoodnessCheck,
a.bankName as coinCode, a.network, a.bbWallet, tok.bbCoinCode
	,case when tF.lastTxID > tT.lastTxID then tF.lastTxID when tF.lastTxID < tT.lastTxID then tT.lastTxID end lastTxID
from customerApp a with (nolock)
	inner join customer c with(nolock) on a.customerID =c.id and c.deleteDate is null
	left join etherToken tok on a.bankName = tok.coinCode and a.network=tok.network and isnull(a.bbWallet,'') !=''
	left join (SELECT fromGroupID, isnull(max(id),0) lastTxID FROM transactions with (nolock) group by fromGroupID) as tF on tF.fromGroupID = a.groupID 
	left join (SELECT toGroupID, isnull(max(id),0) lastTxID FROM transactions with (nolock) group by toGroupID) as tT on tT.toGroupID = a.groupID 
where (@appGroupID=0 or @appGroupID=a.groupID)
	and a.deleteDate is null
	and a.archiveDate is null
	and apiKey is null
	and plaidID is null
	and (secretKeyID is not null or bbWallet is not null)
	and investTypeID is null
	and bankName != ''
	and a.network != ''
	and exchangeID is null
	and cardExternalID is null

select app.id appID,
    max(app.customerID) customerID,
	app.bankID,
	app.coinCode,
	app.network,
	app.bbWallet,
	app.bbCoinCode,
	'proceed'= min(doGoodnessCheck),
	'amountCoin' = sum(amountCoin),
	'amountCoinPending' = sum(amountCoinPending),
	'toAmountCoinPending' = sum(toAmountCoinPending)
	,max(lastTxID) lastTxID
from @tCheck app
cross apply dbo.ftAvailableBalanaceV2(app.customerID,app.bankID,app.coinCode,1) b
group by app.id, app.bankID,app.coinCode,app.network,app.bbWallet,app.bbCoinCode
GO