if not exists(select top 1 1 from sys.tables where name = 'controlCommands')
	create table controlCommands(
		id int  IDENTITY(1,1) NOT NULL,
		command nvarchar(300) not null
		)
GO
create or alter procedure spGetCommands
as
begin
	declare @maxID int
	select @maxID = max(id) from controlCommands
	if @maxID is not null
		select * from controlCommands where id<=@maxID
		delete from controlCommands where id<=@maxID
end
GO
