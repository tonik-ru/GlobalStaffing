if not exists(select top 1 1 from sys.columns where object_id=object_id('investOffer') and name = 'coinCode1')
	ALTER TABLE investOffer ADD coinCode1 nvarchar(10) null, coinCode2 nvarchar(10) null
go
create or alter proc spSaveInvestOffer
	@id int,
	@providerID int, -- set this to 0 to mark deleted
	@poolKey nvarchar(100), -- set this to empty string to mark deleted
	@name nvarchar(20) = NULL,
	@network nvarchar(20) = NULL,
	@protocol nvarchar(20) = NULL,
	@feeTier decimal(8, 3) = NULL,
	@tvl decimal(18, 0) = NULL,
	@apy decimal(8, 3) = NULL,
	@rewardAPY decimal(8, 3) = NULL,
	@vol1 decimal(18, 0) = NULL,
	@vol30 decimal(18, 0) = NULL,
	@coinCode1 nvarchar(10) = NULL,
	@coinCode2 nvarchar(10) = NULL
as
begin
	if @id<=0 and exists(select * from investOffer where poolKey=@poolKey)
		select @id = id from investOffer where poolKey=@poolKey
	if @id<=0
	begin
		insert investOffer(providerID,poolKey,name,network,protocol,feeTier,tvl,apy,rewardAPY,vol1,vol30,createDate,coinCode1,coinCode2)
		select @providerID,@poolKey,@name,@network,@protocol,@feeTier,@tvl,@apy,@rewardAPY,@vol1,@vol30,getdate(),@coinCode1,@coinCode2
		select SCOPE_IDENTITY() id
	end
	else
	begin
		if @providerID=0 and datalength(@poolKey)=0
		begin
			update investOffer
			set deleteDate = getdate()
			where id=@id
			select * from investOffer where id=@id
		end
		else
		begin
			update investOffer
			set name=isnull(@name,name),
				network=isnull(@network,network),
				protocol=isnull(@protocol,protocol),
				feeTier=isnull(@feeTier,feeTier),
				tvl=isnull(@tvl,tvl),
				apy=isnull(@apy,apy),
				rewardAPY=isnull(@rewardAPY,rewardAPY),
				vol1=isnull(@vol1,vol1),
				vol30=isnull(@vol30,vol30),
				deleteDate = null,
				createDate=getdate(),
				coinCode1=isnull(@coinCode1,coinCode1),
				coinCode2=isnull(@coinCode2,coinCode2)
			where id=@id
			select * from investOffer where id=@id
		end
	end
end
go
create or alter proc spGetInvestment
	@customerID int = 0,
	@investID int = 0,
	@includeCompleted bit = 0
as
begin
	declare @ids as table(id int)

	insert @ids(id) select id from invest
	where (@customerID = 0 or customerID=@customerID) and
		(@investID = 0 or id=@investID) and
		(@includeCompleted = 1 or status not in(2,3));

	select i.*
	from invest i
	inner join @ids as ids on i.id = ids.id;

	if @customerID = 0 and @investID = 0 and @includeCompleted = 0
	begin
		select p.*
		from investPosition p
		inner join @ids as ids on p.investID = ids.id;

		select b.*
		from investBalance b
		inner join (
			select investID, max(createDate) dt
			from investBalance b1
			inner join @ids as ids on b1.investID = ids.id
			group by investID) a on b.investID = a.investID and b.createDate=a.dt;
	end
end
go