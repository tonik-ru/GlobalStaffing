create or ALTER   proc [dbo].[spGetAppBalanceForCheck]
	@appGroupID int=0
as

declare @tCheck table(id int, customerID int, groupID int, bankID nvarchar(200),  doGoodnessCheck int, coinCode nvarchar(100), network nvarchar(20), bbWallet nvarchar(200), bbCoinCode nvarchar(100), lastTxID int)

insert into @tCheck(id,customerID,groupID,bankID,doGoodnessCheck,coinCode,network,bbWallet,bbCoinCode,lastTxID)
select a.id, a.customerID, a.groupID, a.bankID, isnull(t.doGoodnessCheck,1) doGoodnessCheck, a.bankName, a.network, a.bbWallet, tok.bbCoinCode
	,case when tF.lastTxID > tT.lastTxID then tF.lastTxID when tF.lastTxID < tT.lastTxID then tT.lastTxID end 
	from customerApp a with (nolock)
	inner join customer c with(nolock) on a.customerID =c.id and c.deleteDate is null
	left join etherToken tok on a.bankName = tok.coinCode and a.network=tok.network and isnull(a.bbWallet,'') !=''
	left outer join (
		select groupID, 0 doGoodnessCheck from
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
		) t on a.groupID =t.groupID 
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
create or alter proc spSaveBalanceTrackingV2
@data nvarchar(max) = null
as

declare @newIds table (id int) 

declare @input table (id int, 
		appID int, 
		customerID int, 
		accountID int null, 
		blockchainBalance decimal(38,18) null,
		dbBalance decimal(38,18) null,
		dbPending decimal(38,18) null,
		lastTxID int null,
		lastBlockNumber bigint null,
		doGoognessCheck tinyint null,
	
		internalID int identity(1,1),
		isGood bit null)


insert into @input (id, appID, customerID, accountID, blockchainBalance, dbBalance, dbPending, lastTxID, lastBlockNumber, doGoognessCheck)
select * 
FROM OPENJSON(@data)
	WITH
		(id int, 
		appID int, 
		customerID int, 
		accountID int, 
		blockchainBalance decimal(38,18),
		dbBalance decimal(38,18),
		dbPending decimal(38,18),
		lastTxID int,
		lastBlockNumber bigint,
		doGoognessCheck tinyint)

update @input set
	isGood = 1
where isnull(blockchainBalance,0) = isnull(dbBalance,0) or isnull(blockchainBalance,0) = (isnull(dbBalance,0)+isnull(dbPending,0))

update @input set 
	accountID = acc.id
from @input i
	inner join customerApp app on i.appID =app.id 
	left outer join customerAccount acc on app.groupID = acc.appGroupID 

--force new record if isGood changed
update @input set
	id = case when c.isGood<>isnull(i.isGood,c.isGood) then 0 when isnull(i.id,0)=0 then c.id else i.id end
from @input as i inner join
	(
		select * 
		from customerWalletBalanceTracking 
		where id in (
					select 'maxID' = max(id)

					from customerWalletBalanceTracking
					group by appID)
	) as c on i.appID = c.appID 

update @input set 
	isGood = 1
where doGoognessCheck = 0


update customerWalletBalanceTracking
set blockchainBalance = isnull(i.blockchainBalance,t.blockchainBalance),
	dbBalance = i.dbBalance,
	dbPending = i.dbPending,
	lastTxID = case when isnull(i.isGood,t.isGood)=1 then isnull(i.lastTxID,t.lastTxID) else t.lastTxID end, -- don't change in update if bad to see very first fail
	lastBlockNumber = case when isnull(i.isGood,t.isGood)=1 then isnull(i.lastBlockNumber,t.lastBlockNumber) else t.lastBlockNumber end, -- don't change in update if bad to see very first fail
	updateDate =  case when isnull(i.isGood,t.isGood)=1 then getdate() else updateDate end
from customerWalletBalanceTracking t inner join @input i on t.id = i.id 
where i.id > 0


insert customerWalletBalanceTracking(appID,accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,updatedate)
output inserted.id INTO @newIds (id)

select appID,accountID,blockchainBalance,dbBalance,dbPending,lastTxID,lastBlockNumber,isGood,getdate()
from @input 
where isnull(id,0) <= 0


select t.id, 
	'isGood' = isnull(i.isGood,t.isGood),
	'changed' = 0,
	a.customerID,
	t.appID,
	t.accountID,
	'address' = a.bankID,
	'coinCode' = a.bankName,
	t.blockchainBalance 
from customerWalletBalanceTracking t inner join @input i on t.id = i.id 
	inner join vCustomerApp a on t.appID = a.id  
where t.id= i.id
UNION
select t.id, 
	'isGood' = t.isGood,
	'changed' = 1,
	a.customerID,
	t.appID,
	t.accountID,
	'address' = a.bankID,
	'coinCode' = a.bankName,
	t.blockchainBalance 
from customerWalletBalanceTracking t inner join @newIds i on t.id = i.id 
	inner join vCustomerApp a on t.appID = a.id  
where t.id= i.id
GO



