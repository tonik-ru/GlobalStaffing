ALTER   proc [dbo].[spSaveBalanceTrackingV2]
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
	isGood = case when isnull(blockchainBalance,0) = isnull(dbBalance,0) or isnull(blockchainBalance,0) = (isnull(dbBalance,0)+isnull(dbPending,0)) then 1 else 0 end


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