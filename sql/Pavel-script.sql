drop table if exists transferEvents
go
--if not exists(select top 1 1 from sys.tables where name='transferEvents')
	create table transferEvents(
		id bigint identity(1,1) primary key,
		amount decimal(38,0) not null,
        blockDate datetime not null,
        blockNum bigint not null,
        coinCode nvarchar(20) not null,
        network nvarchar(10) not null,
        fromAddress nvarchar(50) not null,
        gasLimit bigint not null,
        gasPrice bigint not null,
        nonce bigint null,
        rawTx nvarchar(max) null,
        toAddress nvarchar(max) not null,
        txID nvarchar(300) not null
	)
go
create or alter proc spSaveTransferEvent
	@id bigint=-1,
	@amount decimal(38,0),
    @blockDate datetime,
    @blockNum bigint,
    @coinCode nvarchar(20),
    @network nvarchar(10),
    @fromAddress nvarchar(50),
    @gasLimit bigint,
    @gasPrice bigint,
    @nonce bigint=null,
    @rawTx nvarchar(max)=null,
    @toAddress nvarchar(max),
    @txID nvarchar(300)
as
	if @id<=0
	begin
		insert transferEvents(amount,blockDate,blockNum,coinCode,network,fromAddress,gasLimit,gasPrice,nonce,rawTx,toAddress,txID)
		select 	@amount,@blockDate,@blockNum,@coinCode,@network,@fromAddress,@gasLimit,@gasPrice,@nonce,@rawTx,@toAddress,@txID

		select SCOPE_IDENTITY() id
	end
	else
	begin
		if @txID is null
		begin
			delete from transferEvents where id=@id
			select @id id
		end
	end
go
create or alter proc spGetTransferEvents
as
	select * from transferEvents
go
if not exists (select top 1 1 from sys.tables where name='blockchainInfo')
	create table blockchainInfo(
		blockchain nvarchar(10),
		variant int null,
		lastBlock bigint not null
	)
go
create or alter proc spGetBlockchainInfo
as
	select * from blockchainInfo
go
create or alter proc spSaveBlockchainInfo
	@blockchain nvarchar(10),
	@variant int=null,
	@lastblock bigint
as
	if exists(select * from blockchainInfo where blockchain=@blockchain and isnull(variant,0) = isnull(@variant,0))
		update blockchainInfo set lastblock=isnull(@lastblock,lastblock) where blockchain=@blockchain and isnull(variant,0) = isnull(@variant,0)
	else
		insert blockchainInfo(blockchain,variant,lastBlock) select @blockchain,@variant,isnull(@lastblock,0)
	select * from blockchainInfo where blockchain=@blockchain and isnull(variant,0) = isnull(@variant,0)
GO