ALTER   VIEW [dbo].[vCustomerApp] WITH SCHEMABINDING
AS 
SELECT a.id, a.customerID, a.name, a.exchangeID, a.apiKey, a.secretKeyID, a.signerKeyID, a.bankID, a.bankName, a.plaidID, a.cardExternalID, a.wyreUserID, a.autoReplinish, a.createDate, a.deleteDate, a.updateDate, a.updateBy, a.locked, a.lockedType, a.investTypeID, a.investAccountID, a.investAccessKey, a.investSecretKeyID, a.investUsername, a.investPassword, a.proxyID, a.groupID, a.archiveDate, 
         a.archiveScanDate, a.archiveLastTransferDate, a.recreateInterval, a.recreateCheckDate, b.storageLastBlock lastBlock, a.autoReplinishMinTrigger, a.autoReplinishAmount, a.multisig, a.useIntermediate, a.clearGas, a.tag, a.network, a.secretKeyExposedDate, a.secretKeyExposedBy, a.forwardToGroupID,
		 bb.storageLastBlock lastBlockBB,
		 a.bbWallet,
		 a.bbSecretKeyID,
		 t.bbCoinCode,
		 t2.isCredit
FROM  dbo.customerApp AS a with (forceseek)
INNER JOIN (SELECT MAX(id) id
            FROM  dbo.customerApp AS aa  with (forceseek)
            WHERE (deleteDate IS NULL)
            GROUP BY groupID) AS data ON data.id = a.id
left join dbo.etherToken t on a.bankName = t.coinCode and a.network = t.network and isnull(bbWallet,'') !=''
left join dbo.etherToken t2 on a.bankName = t2.coinCode and a.network = t2.network
LEFT OUTER JOIN dbo.walletBlocks b ON a.customerID = b.customerID and b.blockchain='ETH'
LEFT OUTER JOIN dbo.walletBlocks bb ON a.customerID = bb.customerID and bb.blockchain='BBETH'

GO
