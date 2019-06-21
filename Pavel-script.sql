if not exists(select top 1 1 from sys.Columns where object_id = object_id('customer') and name='lastBlock')
	ALTER TABLE customer ADD lastBlock bigint NULL
GO
if exists(select top 1 1  from sys.procedures where name='spUpdateCustomerLastBlock')
	drop proc spUpdateCustomerLastBlock
GO
create proc spUpdateCustomerLastBlock
@id int,
@lastBlock bigint = null
as
UPDATE [dbo].[customer]
   SET lastBlock =@lastBlock 
 WHERE id = @id
GO