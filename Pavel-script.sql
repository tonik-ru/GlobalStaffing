if exists(select top 1 1 from sys.objects where type='TF' and name='Split')
	drop function Split
GO
CREATE FUNCTION Split
    (
       @List       NVARCHAR(MAX),
       @Delimiter  NVARCHAR(3)
    )
    RETURNS @Items TABLE (value NVARCHAR(400))
    WITH SCHEMABINDING
    AS
    BEGIN
       DECLARE @ll INT = LEN(@List) + 1, @ld INT = LEN(replace(@Delimiter,' ',','));
       
       WITH a AS
       (
           SELECT
               [start] = 1,
               [end]   = COALESCE(NULLIF(CHARINDEX(@Delimiter, 
                           @List, @ld), 0), @ll),
               [value] = SUBSTRING(@List, 1, 
                         COALESCE(NULLIF(CHARINDEX(@Delimiter, 
                           @List, @ld), 0), @ll) - 1)
           UNION ALL
           SELECT
               [start] = CONVERT(INT, [end]) + @ld,
               [end]   = COALESCE(NULLIF(CHARINDEX(@Delimiter, 
                           @List, [end] + @ld), 0), @ll),
               [value] = SUBSTRING(@List, [end] + @ld, 
                         COALESCE(NULLIF(CHARINDEX(@Delimiter, 
                           @List, [end] + @ld), 0), @ll)-[end]-@ld)
           FROM a
           WHERE [end] < @ll
       )
       INSERT @Items SELECT left([value],400)
       FROM a
       WHERE LEN([value]) > 0
       OPTION (MAXRECURSION 0);
     
       RETURN;
    END
GO
if exists(select top 1 1 from sys.procedures where name='spUpdateRefundsforDailyAgreement')
	drop proc spUpdateRefundsforDailyAgreement
GO
create proc spUpdateRefundsforDailyAgreement
	@customerID int,
	@agreementID int,
	@IDs nvarchar(max)
as
	update transactions set agreementID = @agreementID where id in (select value from dbo.Split(',',@IDs))
go

if not exists(select top 1 1 from sys.tables where name='transactionAgreements')
	create table transactionAgreements(
		dt datetime,
		agreementID int,
		transactionID int,
		amount money)
go
insert transactionAgreements(dt,agreementID,transactionID,amount) 
select createDate,agreementID,id,case when type=8 then -fromAmountFiat else fromAmountFiat end from transactions
where type in (5,6,7,8) and agreementID >0 and destinationProfileID >0
go
ALTER proc [dbo].[spGetTransactionsForAgreement]
as

insert transactionAgreements(dt,agreementID,transactionID,amount)
select t.createDate,tap.agreementID,t.id,-t.fromAmountFiat from transactions t 
inner join transactions tp on t.parentTransactionID =tp.id 
left outer join (select distinct transactionid,agreementid from transactionAgreements) as ta on t.id=ta.transactionID
left outer join (select transactionid,max(agreementid) 'agreementid' from transactionAgreements group by transactionID) as  tap on tp.id=tap.transactionID
where t.type=8 and ta.agreementID is null and t.parentTransactionID >0 and tap.agreementID >0 and t.destinationProfileID>0

select 'createDate' =  convert(date,t.createDate)
	,ca.triggerID 
	,'company' = tr.signerName  --min(ca.company)
	,'emailAddress' = min(ca.emailAddress)
	,'amount' = sum(fromAmountFiat)
	,t.customerID 
	,tr.url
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
group by convert(date,t.createDate), ca.triggerID , t.customerID,tr.url, tr.signerName, tr.ratio   

select t.*, ca.triggerID, ca.emailAddress, tr.url,tr.signerName, isnull(ta.agreementAmount,0) agreementAmount,tr.ratio from transactions t
	inner join destinationProfile p on t.destinationProfileID = p.id
	inner join customerAddress ca on p.addressID = ca.id 
	inner join agreementTrigger tr on tr.id = ca.triggerID 
	left outer join (select transactionID, sum(amount) agreementAmount from transactionAgreements group by transactionID ) ta on t.id = ta.transactionID 
where t.type in (5,6,7) and t.fromAmountFiat <> isnull(ta.agreementAmount,0)

select a.customerID, agreementID, sum(ta.amount) s, min(a.amount) a
from transactionAgreements ta
left outer join agreement a on ta.agreementID = a.id 
group by a.customerID, ta.agreementID 
having sum(ta.amount) <> min(a.amount)
go
if exists(select top 1 1 from sys.procedures where name='spUpdateTransactionAgreement')
	drop proc spUpdateTransactionAgreement
go
create proc spUpdateTransactionAgreement
	@transactionID int,
	@agreementID int,
	@amount money
as
	if exists(select top 1 1 from transactionAgreements where transactionID = @transactionID and agreementID=@agreementID)
		update transactionAgreements set amount = @amount, dt = getdate()
		where transactionID = @transactionID and agreementID=@agreementID
	else
		insert transactionAgreements (dt,transactionID,agreementID,amount)
		select getdate(),@transactionID,@agreementID,@amount
GO
if not exists(select top 1 1 from sys.columns where object_id=object_id('proxies') and name='coinMarketCapAPIKey')
	ALTER TABLE proxies ADD coinMarketCapAPIKey nvarchar(50) null
GO
	--update proxies set coinMarketCapAPIKey='a422fcb2-b63a-4ec5-822e-76cf4c0de450' where proxy='zproxy.lum-superproxy.io:22225:lum-customer-shoppincartsd-zone-gsproxies-country-us-state-ny-city-newyork-session-ut7drtrw:qehmk8tl1sj6'
GO
if exists(select top 1 1 from sys.procedures where name='spGetProxiesForCoinMarketCap')
	drop proc spGetProxiesForCoinMarketCap
GO
create proc spGetProxiesForCoinMarketCap
as
	select * from proxies where coinMarketCapAPIKey is not null and status=1
GO
ALTER proc [dbo].[spSaveProxy]
@id int,
@proxy nvarchar(500) = null,
@status int = null,
@lastCheckDate datetime =null,
@type tinyint = null,
@supportID int = null,
@CoinMarketCapApiKey nvarchar(50) = null
as

declare @extProxy nvarchar(max) 
select @extProxy = proxy from proxies where id = @id

update proxies set
	proxy = isnull(@proxy,proxy),
	status = isnull(@status,status),
	lastCheckDate = isnull(@lastCheckDate,lastCheckDate),
	coinMarketCapAPIKey = @CoinMarketCapApiKey
where  id = @id

if @type is not null and @proxy is not null
begin
	if @type = 1 --qbo private
		update customer set accountingProxyPrivate = @proxy where accountingProxyPrivate = @extProxy
	else if @type = 2 --qb0 public
		update customer set accountingProxyPublic = @proxy where accountingProxyPublic = @extProxy
	else if @type = 3 --customer exchange
		update customer set proxy = @proxy where proxy = @extProxy
	else if @type = 4 --sales qbo
		update destinationProfile set accountingCompanySaleProxy = @proxy where accountingCompanySaleProxy = @extProxy
	else if @type = 5 --profile withdrawal
		update destinationProfile set withdrawProxy = @proxy where withdrawProxy = @extProxy
		
end