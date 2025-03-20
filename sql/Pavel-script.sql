create or alter proc spUpdateRolledBackTransactions
	@blockHash nvarchar(300)
as
begin
	if len(@blockHash)=0
	begin
		RAISERROR ('Error: Block hash is empty', 16, 1)
		return -1
	end
	delete from transferEvents where blockHash = @blockHash
	if exists(select * from transactions where confirmStatus=2 and type=1 and blockHash=@blockHash)
		update transactions set confirmStatus = 10 where confirmStatus=2 and type=1 and blockHash=@blockHash
end
GO
