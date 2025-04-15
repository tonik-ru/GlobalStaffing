create or ALTER proc [dbo].[spSaveMpcSignTransactionStatus]
@transationID int,
@status int  -- 0:cancel /  1:approve
as

if @status = 0 or exists(select 1 from transactionDetails where transactionID = @transationID and status != 1 and signStatus = 1 and dt < dateadd(minute,-10,getdate()))
begin
	if exists(select 1 from transactionDetails where transactionID = @transationID and signStatus >= 10 and isGas=0 and status<>1)
		THROW 50000,'UVE:Signature process already started. Reset not allowed',1

	update transactionDetails set status=1 where transactionID = @transationID and status != 1 and signStatus = 1
	update transactions set confirmStatus = -2, exchangeState = 201, lastError = null, lastErrorDate = null where id = @transationID 

	if @status = 1
		THROW 50000,'UVE:Signature process expired.  Need to restart',1
end
else
begin
	if exists(select 1 from transactions where id = @transationID and confirmStatus > 1)
		THROW 50000,'UVE:Cannot change the status. Transaction in progress',1

	update transactions set confirmStatus = 1, exchangeState = 202 where id = @transationID 
end
go
