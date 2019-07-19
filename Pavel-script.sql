if not exists(select top 1 1 from sys.columns where name='exchangeTask' and object_id=object_id('agreement'))
	ALTER TABLE agreement ADD exchangeTask int null
go
ALTER proc [dbo].[spSaveAgreement]
	@id int = null,
	@documentID nvarchar(50) = null,
	@status tinyint = null,
	@filename nvarchar(max) = null,
	@exchangeTask int = null
as

if @id is null and @documentID is null
	RAISERROR ('Invalid Argument', 16, 1)
else if @id is null
	select @id = id from agreement 
	where documentID = @documentID

update agreement set
	documentID = isnull(@documentID,documentID)
	,status = isnull(@status,status)
	,filename = isnull(@filename,filename)
	,exchangeTask = isnull(@exchangeTask,exchangeTask)
where id = @id

select id, documentID, source from agreement 
where id = @id
