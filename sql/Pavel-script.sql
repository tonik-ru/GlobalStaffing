create or alter proc spSaveInvestment
	@id int,
	@status int,
	@customerID int = NULL,
	@transactionID int = NULL,
	@appGroupID int = NULL,
	@providerID int = NULL,
	@offerID int = NULL,
	@providerAccountID nvarchar(100) = NULL,
	@createBy int = NULL,
	@expectedTx int = NULL
as
begin
	if @id<=0 and exists(select top 1 1 from invest where transactionID=@transactionID)
		select @id= id from invest where transactionID=@transactionID
	if @id<=0
	begin
		insert invest(customerID,transactionID,appGroupID,providerID,offerID,providerAccountID,createBy,createDate,status,expectedTx)
		select @customerID,@transactionID,@appGroupID,@providerID,@offerID,@providerAccountID,@createBy,getdate(),@status,@expectedTx
		select @id = SCOPE_IDENTITY()
	end
	else
	begin
		update invest
		set status = @status,
			expectedTx = isnull(@expectedTx,expectedTx),
			providerAccountID = isnull(@providerAccountID,providerAccountID)
		where id=@id	
	end
	select * from invest where id=@id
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
		(@includeCompleted = 1 or status <>3);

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
