if not exists(select top 1 1 from sys.tables where name = 'handlerManagement')
	create table handlerManagement(
		handler nvarchar(128) not null primary key,
		isPaused bit not null)
GO
if exists(select top 1 1 from sys.procedures where name='spGetHandlerManagement')
	drop proc spGetHandlerManagement
GO
create proc spGetHandlerManagement
as
	select * from handlerManagement 
GO
if exists(select top 1 1 from sys.procedures where name='spSaveHandlerManagement')
	drop proc spSaveHandlerManagement
GO
create proc spSaveHandlerManagement
	@handler nvarchar(128),
	@isPaused bit=null
as
	if not exists(select top 1 1 from handlerManagement where handler=@handler)
		insert handlerManagement (handler, isPaused) select @handler, isnull(@isPaused, 0) 
	else
		update handlerManagement set isPaused =isnull(@isPaused, 0) where handler=@handler 
GO

