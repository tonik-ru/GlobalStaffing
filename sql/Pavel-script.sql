ALTER   proc [dbo].[spSaveAuditSQL]
@sql nvarchar(max),
@params nvarchar(max)=null,
@placeTag nvarchar(max)=null
as
insert into globalStaffingAudit.dbo.AuditSQL(sql, params, dt, placeTag) select @sql, @params, getdate(), @placeTag;
go









use globalStaffingAudit
if not exists(select top 1 1 from sys.columns where object_id("AuditSQL")=object_id and name='placeTag')
	ALTER TABLE AuditSQL ADD placeTag nvarchar(max) NULL
go