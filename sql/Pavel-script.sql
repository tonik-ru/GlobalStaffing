if not exists(select top 1 1 from sys.columns where object_id=object_id('investBalance') and name='depositsFiat')
	ALTER TABLE investBalance ADD depositsFiat money null, withdrawalsFiat money null
GO
create or alter proc spSaveInvestBalance
	@id int,
	@investID int,
	@principalBalanceCoin decimal(38, 18) = NULL,
	@principalBalanceFiat money = NULL,
	@deposits decimal(38, 18) = NULL,
	@depositsFiat money = NULL,
	@withdrawals decimal(38, 18) = NULL,
	@withdrawalsFiat money = NULL,
	@principalRunningBalanceCoin decimal(38, 18) = NULL,
	@principalRunningBalanceFiat money = NULL,
	@earnBalanceCoin decimal(38, 18) = NULL,
	@earnBalanceFiat money = NULL
AS
begin
	if @id<=0
	begin
		insert investBalance(investID,principalBalanceCoin,principalBalanceFiat,deposits,depositsFiat,withdrawals,withdrawalsFiat,
			principalRunningBalanceCoin,principalRunningBalanceFiat,earnBalanceCoin,earnBalanceFiat,createDate)
		select @investID,@principalBalanceCoin,@principalBalanceFiat,@deposits,@depositsFiat,@withdrawals,@withdrawalsFiat,
			@principalRunningBalanceCoin,@principalRunningBalanceFiat,@earnBalanceCoin,@earnBalanceFiat,getdate()
		select SCOPE_IDENTITY() id
	end
	else
	begin
		if @deposits is null
			select @deposits = sum (amount), @depositsFiat = sum (amountFiat) from investbook where investID=@investID and direction=1
		if @withdrawals is null
			select @withdrawals = sum (amount), @withdrawalsFiat = sum (amountFiat) from investbook where investID=@investID and direction=2
			if @principalBalanceCoin is null
			begin
				select @principalBalanceCoin = 0
				declare @dir tinyint, @am decimal(38, 18), @af money
				declare c1 cursor for select direction,amount,amountFiat from investBook where investID=@investID order by createDate
				open c1
				fetch next from c1 into @dir,@am,@af
				while @@fetch_status=0
				begin
					if @dir=1
						select @principalBalanceCoin += @am, @principalBalanceFiat += @af
					else if @dir=2
					begin
						if @principalBalanceCoin >= @am
							select @principalBalanceCoin -= @am
						else
							select @principalBalanceCoin = 0

						if @principalBalanceFiat >= @af
							select @principalBalanceFiat -= @af
						else
							select @principalBalanceFiat = 0
					end
					fetch next from c1 into @dir,@am,@af
				end
				close c1;
				deallocate c1;
			end
		update investBalance
		set principalBalanceCoin=isnull(@principalBalanceCoin,principalBalanceCoin),
			principalBalanceFiat=isnull(@principalBalanceFiat,principalBalanceFiat),
			deposits=@deposits,
			depositsFiat=@depositsFiat,
			withdrawals=@withdrawals,
			withdrawalsFiat=@withdrawalsFiat,
			principalRunningBalanceCoin=isnull(@principalRunningBalanceCoin,principalRunningBalanceCoin),
			principalRunningBalanceFiat=isnull(@principalRunningBalanceFiat,principalRunningBalanceFiat),
			earnBalanceCoin=isnull(@earnBalanceCoin,earnBalanceCoin),
			earnBalanceFiat=isnull(@earnBalanceFiat,earnBalanceFiat),
			createDate = getdate()
		where id=@id
		select * from investBalance where id=@id
	end
end
go


