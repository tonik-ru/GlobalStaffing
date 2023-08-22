if not exists(select top 1 1 from sys.tables where name = 'controlCommands')
	create table controlCommands(
		command nvarchar(300) not null
		)
GO
create or alter procedure spGetCommands
as
begin
	begin transaction
	select * from controlCommands
	delete from controlCommands
	commit transaction
end

