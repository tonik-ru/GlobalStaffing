if not exists(select top 1 1 from sys.columns where object_id=object_id('transferEvents') and name = 'customerID')
	ALTER TABLE transferEvents ADD customerID int null
GO
create or alter proc spSaveTransferEvent
	@id bigint=-1,
	@amount decimal(38,0)=null,
    @blockDate datetime=null,
    @blockNum bigint=null,
    @coinCode nvarchar(20)=null,
    @network nvarchar(10)=null,
    @fromAddress nvarchar(50)=null,
    @gasLimit bigint=null,
    @gasPrice bigint=null,
    @nonce bigint=null,
    @rawTx nvarchar(max)=null,
    @toAddress nvarchar(max)=null,
	@logIndex int=0,
    @txID nvarchar(300),
	@customerID int=null
as
	if @id<=0
	begin
		if not exists(select * from transferEvents where txID=@txID and toAddress=@toAddress and logIndex=@logindex)
		begin
			insert transferEvents(amount,blockDate,blockNum,coinCode,network,fromAddress,gasLimit,gasPrice,nonce,rawTx,toAddress,txID,logIndex,customerID)
			select 	@amount,@blockDate,@blockNum,@coinCode,@network,@fromAddress,@gasLimit,@gasPrice,@nonce,@rawTx,@toAddress,@txID,@logIndex,@customerID

			select SCOPE_IDENTITY() id 
		end
		else select id from transferEvents where txID=@txID
	end
	else
	begin
		if @txID is null
		begin
			delete from transferEvents where id=@id
			select @id id
		end
	end
GO
