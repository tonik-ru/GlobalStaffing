create or alter function dbo.fGetKDAChain
(
	@txID nvarchar(300)
)
returns nvarchar(10)
as
begin
	declare @ind int = charindex(':',@txID)
	if @ind=0 return NULL
	return substring(@txID,@ind+1,LEN(@txID)-@ind)
end
GO

create or alter proc spGetKDAChains
as
	select distinct dbo.fGetKDAChain(txID) from (
		select txID, createDate dt, toCoinCode code,type from transactions
		union all
		select txID, confirmDate dt, coinCode code, 1 type from reserveTransactions) t
		where type=1 and code = 'KDA' and dt > DATEADD(w,-2,GETDATE()) and dbo.fGetKDAChain(txID) is not null
GO