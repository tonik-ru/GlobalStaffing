if not exists(select top 1 1 from sys.tables where name = 'controlCommands')
	create table controlCommands(
		id int  IDENTITY(1,1) NOT NULL,
		command nvarchar(300) not null
		)
GO
create or alter procedure spGetCommands
as
begin
	SET TRANSACTION ISOLATION LEVEL SERIALIZABLE
	begin transaction;
	begin try
		declare @maxID int
		select @maxID = max(id) from controlCommands
		if @maxID is not null
		begin
			select * from controlCommands where id<=@maxID
			delete from controlCommands where id<=@maxID
		end
		else select * from controlCommands
	end try
	begin catch
		if @@trancount>0
			rollback transaction;
	end catch
	if @@trancount>0
		commit transaction;
	SET TRANSACTION ISOLATION LEVEL READ COMMITTED
end
GO
