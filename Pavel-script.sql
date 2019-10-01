ALTER proc [dbo].[spAccountingReport]
@fromDt datetime,
@toDt datetime 
as
declare @gsID int = 3
declare @customers table (id int)
insert into @customers select 2

select t.createDate,
	 'type' = tt.name,
	 t.invoice,
	 'client' = c.name,
	 t.fromWallet,    
	 t.toWallet,
	 'receipient' = r.company ,
	 'profile' = p.name,
	 'fromAmount' = case when t.type in (1,2,3) then t.fromAmount else t.fromAmount * -1 end ,
	 'toAmount' = case when t.type in (1,2,3) then t.toAmount else t.toAmount * -1 end,
	 'fees' = t.fromAmount - t.toAmount,
	 t.notes,
	 t.txID,
	 'agreement' = at.name, 
	 a.filename 
from transactions t inner join transactionType tt on t.type = tt.id 
	inner join customer c on c.id = t.customerID 
	left join @customers ids on ids.id = c.id 
	inner join destinationProfile p on t.destinationProfileID = p.id 
	inner join customerAddress r on r.id = p.addressID
	left join agreement a on t.agreementID = a.id 
	left join agreementTrigger at on at.id = a.triggerID 
where t.createDate between @fromDt and @toDt 
and (ids.id is not null or (c.id = @gsID and t.type != 1)) 

select c.id, c.entryWallet from customer c inner join @customers ids on ids.id = c.id 

select cc.*, et.contractAddress, et.decimals 
	from dbo.customerCoinCode cc
	inner join @customers s on cc.customerID = s.id
	left outer join etherToken et on cc.coinCode = et.coinCode 
GO