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
	@vol30 decimal(18, 0) = NULL
as
begin
	if @id<=0 and exists(select * from investOffer where poolKey=@poolKey)
		select @id = id from investOffer where poolKey=@poolKey
	if @id<=0
	begin
		insert investOffer(providerID,poolKey,name,network,protocol,feeTier,tvl,apy,rewardAPY,vol1,vol30,createDate)
		select @providerID,@poolKey,@name,@network,@protocol,@feeTier,@tvl,@apy,@rewardAPY,@vol1,@vol30,getdate()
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
				createDate=getdate()
			where id=@id
			select * from investOffer where id=@id
		end
	end
end
go