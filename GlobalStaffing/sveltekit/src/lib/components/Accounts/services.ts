import { eStatus, eExchangeTypes, eProxyStateTypes, eAccountType, eWalletType, eAppLockType } from '$lib/services/misc/types';
/* eslint-disable @typescript-eslint/no-unused-vars */
import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import clone from 'just-clone';
import { permissions } from '$lib/services/utilities/permissions';
import { UpdateStore, MultiUpdateStore, accounts, accountsIncludingSub, accountInformation, apps, storeUpdate } from '$lib/services/utilities/stores';
import { loadScript, sleep } from '$lib/services/utilities/general';
import { getAccounts, ForwardToGroupName, AccountsInterface as AccountsInterfaceDashboard, DashboardGroups } from '../Dashboard/services';
import { LOCATION_API, URLParams } from '$lib/services/utilities/urls';
import { ModalCreate } from '../modals/modalHandler';
import { RecurringModals } from '../modals/recurringModals';
import {
	MPCWalletCreateInterface,
	MPCGenerate,
	MPCSystemInterface,
	MPCSystemInterfaceReset,
	MPCWalletCreateInterfaceReset,
	MPCSignProgressUI,
	MPCSignProgressUIInsertSteps
} from '$lib/components/MPC/services';
import * as bigintConversion from 'bigint-conversion';
import { isProduction } from '$lib/services/utilities/general';
import { generateAndDownloadTXT } from '$lib/services/utilities/general';
import { bbaLoaderComponent } from '$lib/components/loaders/BBALoader.svelte';
import { MPCOperationalStepsInterface } from '$lib/components/MPC/services';
import { headerInterface, headerInterfaceWizardClose } from '$lib/components/Header/services';
import { ApprovalRequestNote } from '$lib/components/Settings/Security/services';
import { TransactionDetailsInterface } from '../Transactions/services';
import { ErrorModalAdd } from '$lib/components/elements/services';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const recurringModals = new RecurringModals();

// GLOBAL GET APPS
export const getApps = async (forcePull = false) => {
	const _apps = get(apps);
	if (_apps.length && !forcePull) {
		return _apps;
	}
	const responseApps = await fetch.POSTJSONSILENT('getApps', {}, { cache: true, cacheMaxAgeSeconds: 3600, forceNewCache: forcePull });
	let res: AddressBook.app[] = [];
	if (responseApps.ok) {
		res = await responseApps.json();
	}
	if (res.length) {
		apps.update((value) => (value = res));
	}
	return res;
};

export const getApp = async (appID: number, forcePull = false) => {
	const apps = await getApps(forcePull);
	const app: AddressBook.app | undefined = apps.find((e: AddressBook.app) => e.id === appID);
	return app;
};

export function paddedBigintToHex(value: bigint): string {
	// Convert to hex and remove '0x' prefix if present
	if (!value) {
		throw Error('Signature failed because of an unknown issue or unstable internet connection');
	}
	let hex = value.toString(16).replace(/^0x/, '');

	// Pad to 64 characters if shorter
	return hex.padStart(64, '0');
}

export const MPCTransactionSign = async (TransactionId: number, keyID: string, recoveryKey?: string, keyPair?: { name: string; key: string }) => {
	try {
		const _MPCSystemInterface = get(MPCSystemInterface);
		const _accountInformation = get(accountInformation);
		_MPCSystemInterface.signature.signingInProgress = true;
		_MPCSystemInterface.signature.signingSuccess = false;
		_MPCSystemInterface.signature.signingRequestedByUser = true;
		_MPCSystemInterface.signature.transactionID = TransactionId;
		_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = true;

		let crossCustomerSigning = false;
		if (_MPCSystemInterface.signature.approvalObject) {
			const _accountInformation = get(accountInformation);
			const _accountInformationCID = _accountInformation.cid;
			crossCustomerSigning = _MPCSystemInterface.signature.approvalObject?.customerID && _MPCSystemInterface.signature.approvalObject?.customerID !== _accountInformationCID ? true : false;
		}
		// UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS
		const _MPCOperationalStepsInterface = get(MPCOperationalStepsInterface);
		_MPCOperationalStepsInterface.prepareStepsActive = 1;
		_MPCOperationalStepsInterface.prepareStepsTotal = 2;
		_MPCOperationalStepsInterface.mpcSpecificActiveStepText = 'Preparing Transaction';
		await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
		// END UI STEPS PURPOSE - NOT RELATED TO MPC CALCULATIONS

		_MPCSystemInterface.signature.signingInProgress = true;
		_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = false;
		await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });

		// await sleep(2000);
		//mpcTestGetTransactionSigningDetails
		if (!_MPCSystemInterface.signature.txDetails) {
			MPCSignProgressUI({ txID: TransactionId });
			MPCSignProgressUIInsertSteps(undefined, undefined);
			const mpcStartSign = await fetch.POSTJSONSILENT(isProduction ? 'mpcGetTransactionSigningDetails' : 'mpcTestGetTransactionSigningDetails', {
				TransactionId: TransactionId,
				customerID: crossCustomerSigning ? _MPCSystemInterface.signature.approvalObject?.customerID : undefined
			});
			if (mpcStartSign.ok) {
				const res: ServerAPI.MPC.TransactionSigningDetailsResponseDto = await mpcStartSign.json();
				_MPCSystemInterface.signature.txDetails = res;
				MPCSignProgressUIInsertSteps(res.TxKey, res, false, TransactionId);
			}
		}
		await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
		if (_MPCSystemInterface.signature.txDetails !== undefined && _MPCSystemInterface.signature.txDetails.IsTxDetailsReady) {
			const startTransactionSigning = await fetch.POSTJSONSILENT(
				isProduction ? 'mpcStartTransactionSigning' : 'mpcTestStartTransactionSigning',
				{
					TransactionId: TransactionId,
					SessionUuid: _MPCSystemInterface.signature.txDetails?.SessionUuid,
					customerID: _MPCSystemInterface.signature.approvalObject?.customerID ?? _accountInformation.cid
				},
				{ errorHandler: { customErrorHandler: true } }
			);
			let process = false;
			if (startTransactionSigning.ok) {
				process = true;
			} else {
				const res = await startTransactionSigning.json();
				if (Array.isArray(res) && res?.length && res[0]?.ID?.toLowerCase() === 'critical' && res?.[0]?.Value?.toLowerCase() === 'invalid sessionuuid') {
					process = true;
				} else {
					process = false;
				}
			}
			if (process) {
				const module = await import('$lib/services/mpcWallet/services');
				const mpcWallet = new module.MpcWallet();
				const p: MpcWallet.Model.GenerateKeyParams = {
					shareCount: 3,
					threshold: 1,
					uuid: _MPCSystemInterface.signature.txDetails?.SessionUuid ?? ''
				};

				const mpc = await mpcWallet.sign(p, _MPCSystemInterface.signature.txDetails as ServerAPI.MPC.TransactionSigningDetailsResponseDto, keyID, recoveryKey, keyPair);
				if (mpc instanceof Response && mpc.status === 408) {
					return mpc;
				}
				if (_MPCSystemInterface.signature.txDetails?.ExpectedTransactionsCount === 0 || _MPCSystemInterface.signature.txDetails?.ExpectedTransactionsCount === undefined) {
					_MPCSystemInterface.signature.signingInProgress = false;
					await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
				}

				let r = false;
				if (Array.isArray(mpc) && mpc.length && !(mpc[0] instanceof Response)) {
					let extSignatures: string[] = [];
					for (let i = 0; i < mpc.length; i++) {
						const sig = mpc[i] ?? undefined;
						if (sig) {
							const prepSignature = `${paddedBigintToHex(sig.r)}${paddedBigintToHex(sig.s)}0${sig.recid}`;
							extSignatures.push(prepSignature);
						}
					}
					if (extSignatures.length) {
						const finish = await fetch.POSTJSONSILENT(
							isProduction ? 'mpcFinishTransactionSigning' : 'mpcTestFinishTransactionSigning',
							{
								TransactionId: TransactionId,
								SessionUuid: _MPCSystemInterface.signature.txDetails?.SessionUuid ?? '',
								ExtSignatures: extSignatures,
								customerID: _MPCSystemInterface.signature.approvalObject?.customerID ?? _accountInformation.cid
							},
							{ errorHandler: { customErrorHandler: true } }
						);
						if (finish.ok) {
							r = true;
							_MPCSystemInterface.signature.signingSuccess = true;
						} else {
							try {
								const res: iDataItem = await finish.json();
								if (Array.isArray(res) && res?.length && res[0]?.ID?.toLowerCase() === 'critical' && res?.[0]?.Value?.toLowerCase() === 'invalid sessionuuid') {
									r = true;
									_MPCSystemInterface.signature.signingSuccess = true;
								}
							} catch (error) {
								throw error;
							}
						}
					}
				}
				return r;
			} else {
				_MPCSystemInterface.signature.signingInProgress = false;
				_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = false;
				await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
				throw Error('Failed to start transaction signing');
			}
			// if (_MPCSystemInterface.signature.txDetails?.IsTxDetailsReady) {
			// } else {
			// 	await sleep(2000);
			// 	// check if transaction is still OK, no severe errors
			// 	const _AccountsInterfaceDashboard = get(AccountsInterfaceDashboard);
			// 	let txDetails = { id: -1, lastError: '', lastErrorSeverity: 0 };
			// 	let tx1 = _AccountsInterfaceDashboard.objects.transactions.transactions.find((i) => i.id === TransactionId);
			// 	if (tx1) {
			// 		txDetails = { id: tx1.id, lastError: tx1.lastError, lastErrorSeverity: tx1.lastErrorSeverity };
			// 	} else {
			// 		const _TransactionDetailsInterface = get(TransactionDetailsInterface);
			// 		let tx2 = _TransactionDetailsInterface.transaction.id === TransactionId ? _TransactionDetailsInterface.transaction : undefined;
			// 		if (tx2) {
			// 			txDetails = { id: tx2.id, lastError: tx2.lastError, lastErrorSeverity: tx2.lastErrorSeverity };
			// 		}
			// 	}
			// 	if (txDetails?.id === TransactionId) {
			// 		if (txDetails.lastError && txDetails.lastErrorSeverity > 1) {
			// 			throw Error(`Failed Preparing Transaction "${txDetails.lastError}"`);
			// 		}
			// 	}
			// 	return await MPCTransactionSign(TransactionId, keyID, recoveryKey, keyPair);
			// }
		} else {
			_MPCSystemInterface.signature.signingInProgress = false;
			_MPCSystemInterface.signature.signingStartedWaitingTransactionDetails = false;
			await storeUpdate(MPCSystemInterface, _MPCSystemInterface, { replace: true });
			throw Error('Failed fetching transaction details');
		}
	} catch (error) {
		throw error;
	}
};

class AccountsMethods {
	permissions = get(permissions);
	ui = {
		createType: this.permissions?.settingsData?.customer?.allowHotWallet ? eWalletType.DEFAULT_WALLET : eWalletType.COLD_WALLET, // used on UI to determine what account type is being created
		wizardTitle: 'New Hot Wallet',
		newMultiCoinWallet: false,
		apiConnectors: [
			{ text: 'Binance', value: eExchangeTypes.Binance },
			{ text: 'Coinbase', value: eExchangeTypes.Coinbase },
			{ text: 'Wyre', value: eExchangeTypes.SendWyre },
			{ text: 'Bitpay Card', value: eExchangeTypes.BitPay, disabled: true }
		]
	};

	account = {
		type: 1,
		bankID: '', // wallet address or < NEW > if new wallet
		name: '', // app name
		// bankName: '', // coinCode
		coins: [] as iAccountCoinBase[],
		wyreUserID: 0,
		exchangeID: 0,
		id: -1,
		apiKey: '', //
		secretKey: '', //
		appID: '', //
		proxyID: 0, //
		proxy: '', //
		tag: '', //
		lockedType: 0, // coin exchange dropdown
		status: 2,
		favorite: true,
		recreateInterval: 0,
		autoReplenish: false,
		useIntermediate: false,
		threatMonitor: false,
		clearGas: 2, // 2 is NO
		forwardToGroupID: 0,
		forceOriginalBlockchain: false,
		coldStorageID: '',
		mpcRecovery: {} as AddressBook.mpcRecoveryInfo
	} as AddressBook.AccountMethods_CreateAccount;

	objects = {
		bankAccounts: [] as tLookupItems,
		coinExchanges: [
			{ text: 'Not Used', value: 0 },
			{ text: 'Coin Exchange', value: 1 },
			{ text: 'Anonymous Exchange', value: 2 }
		],
		// monitorWallet: {
		// 	coinCode: '',
		// 	network: '',
		// 	availableNetworks: []
		// },
		forwardToWallets: [] as iAccountView3[],
		proxyList: [] as iProxy[],
		plaid: {
			plaidMeta: '',
			plaidToken: '',
			plaidLoaded: false,
			plaidError: ''
		},
		modal: {
			open: false,
			title: '',
			text: '',
			kind: 'success' as 'success' | 'error'
		},

		authentication_atempt: 0,
		authentication: {} as iUserAuthenticationInput,
		wallet_id: 0,

		editItem: {},
		editType: undefined
	};
}
export const VisibleAccountsCount = writable(0);
export const AccountsInterface = writable(new AccountsMethods());

class AccountCreateMPCRecoveryWarning {
	open: boolean = false;
}
export const AccountInterfaceMPCRecoveryWarning = writable(new AccountCreateMPCRecoveryWarning());

class AccountsManagePage {
	ui = {
		// w_count: 0,
		// a_count: 0,
		// c_count: 0,
		// b_count: 0,
		// ref: {
		// 	wallets: [] as Array<HTMLElement>,
		// 	apps: [] as Array<HTMLElement>,
		// 	cards: [] as Array<HTMLElement>,
		// 	banks: [] as Array<HTMLElement>
		// },
		showWizard: false
	};
	accounts: Array<AddressBook.account & { _type: string }> = [];
	// accounts = {
	// 	accounts: [] as AddressBook.account[],
	// 	wallets: [] as AddressBook.account[],
	// 	apps: [] as AddressBook.account[],
	// 	cards: [] as AddressBook.account[],
	// 	banks: [] as AddressBook.account[],
	// 	plaids: [] as iPlaid[]
	// };

	accountEditInterface: iAccountEditMethods = {
		open: false,
		data: {
			id: 0,
			name: '',
			secretKey: '',
			type: -1,
			appID: -1,
			favorite: false,
			bankName: '',
			typeAccount: '',
			blockchainInternalURL: '',
			isBB: false,
			isCreditAccount: false,
			blockchainExternalURL: '',
			bankID: '',
			forceOriginalBlockchain: false,
			coins: [],
			plaidID: -1,
			lockedType: '',
			tag: '',
			isSecretKeyExists: false,
			subAccounts: [],
			autoReplenish: false,
			coldStorageApproveBy: 0,
			coldStorageID: ''
		},
		app: {} as AddressBook.app
	};

	states = {
		isLoad: false,
		isLoadApps: false,
		isLoadWallets: false,
		isLoadCards: false,
		isLoadBanks: false,
		authOpen: false,
		appAdd: false,
		cardAdd: false,
		proxyState: eProxyStateTypes.initial,
		appState: eProxyStateTypes.initial,
		showEdit: false,
		showWallets: true,
		showApps: true,
		showBanks: true,
		showCards: true,
		showEmpty: false
	};
}

export const AccountsManagePageInterface = writable(new AccountsManagePage());

class AppSettingsMethod {
	app = {} as AddressBook.app;
	ui = {
		open: false,
		message: ''
	};
}
export const AppSettingsInterface = writable(new AppSettingsMethod());

const modal = new ModalCreate();
let handleAPIInput_tmr: NodeJS.Timeout;

class createAccountParams {
	mpc = {
		term_skip_recovery_feature: false,
		mpc_signed: false
	};
}
export class Accounts {
	init = async () => {
		await getForwardToAccounts();
	};

	create = async (advancedMode = false, params: createAccountParams = new createAccountParams()) => {
		let _AccountsInterface = get(AccountsInterface);
		const passObj: AddressBook.AccountMethods_CreateAccount = { ..._AccountsInterface.account };
		// WALLET
		if (passObj.type == eAccountType.IncomeWallet) {
			if (_AccountsInterface.ui.createType == eWalletType.DEFAULT_WALLET || _AccountsInterface.ui.createType == eWalletType.COLD_WALLET) {
				passObj.bankID = '< NEW >';
			} else if (_AccountsInterface.ui.createType == eWalletType.IMPORT_WALLET) {
				const getWallet = await fetch.POSTJSONSILENT('getWallet', { key: passObj.secretKey });
				if (getWallet.ok) {
					const gwRes = await getWallet.json();
					passObj.bankID = gwRes;
				} else {
					return;
				}
			}
		}

		// BANK
		if (passObj.type == eAccountType.Bank) {
			if (!_AccountsInterface.objects.plaid.plaidMeta) {
				_AccountsInterface.objects.plaid.plaidError = 'Plaid bank connection missing. Please connect your Plaid before saving a bank connector.';
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
				return false;
			}

			if (_AccountsInterface.account.type == eAccountType.Bank && _AccountsInterface.objects.plaid.plaidMeta) {
				const meta = _AccountsInterface.objects.plaid.plaidMeta;
				const _accountInformation = get(accountInformation);
				const passObj = {
					public_token: _AccountsInterface.objects.plaid.plaidToken,
					institution_id: meta['institution'].institution_id,
					institution_name: meta['institution'].name,
					accounts: meta['accounts'],
					userID: _accountInformation?.uid,
					customerID: _accountInformation?.cid,
					replaceID: undefined,
					name: _AccountsInterface.account.name
				};
				const retrieveToken = await fetch.fetch(`${LOCATION_API}/api/PlaidToken/RetrieveToken`, {
					method: 'POST',
					headers: {
						'Content-Type': 'application/json'
					},
					body: JSON.stringify(passObj)
				});

				if (retrieveToken.ok) {
					_AccountsInterface.objects.modal.kind = 'success';
					_AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
					_AccountsInterface.objects.modal.text = '';
				} else {
					_AccountsInterface.objects.modal.kind = 'error';
					_AccountsInterface.objects.modal.title = `Plaid Error`;
					_AccountsInterface.objects.modal.text = `A problem occured during retrieving a Plaid token. Please try again or contact our support team for assistance.`;
				}
				_AccountsInterface.objects.modal.open = true;

				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();

				return false; // STOPS THE CODE BECUASE WITH BANK SAVEAPP AND SAVEACCOUNT SHOULDN'T BE CREATED
			}
		}

		let createAccount = {};
		if (passObj.type == eAccountType.IncomeWallet && _AccountsInterface.ui.createType == eWalletType.DEFAULT_WALLET) {
			createAccount = { createAccount: eAccountType.StorageWallet };
		}

		// COLD WALLET
		let generateColdWallet:
			| {
					r: ServerAPI.MPC.CreateWalletResponseDto | undefined;
					mpc: Storage.LocalStorage[];
			  }
			| undefined
			| Response = undefined;
		if (_AccountsInterface.ui.createType === eWalletType.COLD_WALLET) {
			try {
				if (!params.mpc.term_skip_recovery_feature) {
					const _AccountInterfaceMPCRecoveryWarning = get(AccountInterfaceMPCRecoveryWarning);
					if (!_AccountsInterface.account.mpcRecovery.available) {
						_AccountInterfaceMPCRecoveryWarning.open = true;
						await storeUpdate(AccountInterfaceMPCRecoveryWarning, _AccountInterfaceMPCRecoveryWarning, { replace: true });
						return;
					}
				}

				generateColdWallet = await this.createColdWallet('ETH', passObj);
				if (generateColdWallet instanceof Response) {
					// await recurringModals.hellobar_success({ open: true, type: 'error', title: 'Error', message: 'Problem generating MPC wallet. Please try again or contact support.' });
					ErrorModalAdd({
						id: 'mpc-wallet-creation-error',
						title: 'Problem generating MPC wallet. Please try again or contact support.',
						message: 'Service accounts - L450',
						critical: false
					});
					await this.resetWizard();
					await headerInterfaceWizardClose();
					await MPCSystemInterfaceReset();
					await MPCWalletCreateInterfaceReset();
					return generateColdWallet;
				}
				if (generateColdWallet !== undefined) {
					const sess = generateColdWallet.r;
					if (generateColdWallet && sess) {
						passObj.coldStorageID = sess.SessionUuid;
						// passObj.mpcSessionID = generateColdWallet.SessionUuid;
						passObj.forceOriginalBlockchain = true;
					}
				}

				const _MPCWalletCreateInterface = new MPCGenerate();
				await storeUpdate(MPCWalletCreateInterface, _MPCWalletCreateInterface);
			} catch (error) {
				const errorMessage = error instanceof Error ? error.message : String(error);
				let errorDetails = '';
				if (error instanceof Error) {
					errorDetails = {
						message: error.message,
						name: error.name,
						stack: error.stack, // This contains the full stack trace!
						// Custom properties if it's a custom error
						...(error as any)
					};
					errorDetails = JSON.stringify(errorDetails);
				}
				ErrorModalAdd({
					id: 'mpc-wallet-creation-error',
					title: 'Problem generating MPC wallet. Please try again or contact support.',
					message: `${errorMessage}.`,
					details: errorDetails,
					trace: 'Service accounts - L474',
					critical: false
				});
				throw Error('Error generating cold wallet');
			}
		}

		await bbaLoaderComponent({ open: true, identifier: 'createAccount' });

		try {
			const response = await fetch.POSTJSON('saveApp', { data: passObj, ...createAccount });
			if (response.ok) {
				const appResponse: iSaveAppResult = await response.json();

				// IF NOT WALLET ACCOUNT (WALLETS ACCOUNT DON'T NEED RUNNING saveAccount SEPARATLY, SERVER DOES IT AUTOMATICALLY BASED ON API FLAG )
				if (passObj.type != eAccountType.IncomeWallet || (passObj.type == eAccountType.IncomeWallet && _AccountsInterface.ui.createType != 1)) {
					// NOT NEW WALLET (ALL OTHERS AND IMPORT/MONITOR WALLET)

					// CREATE ACCOUNT FOR JUST CREATED APP
					const accountObj: iSaveAccountRequestDataObject = {
						id: -1,
						type: _AccountsInterface.account.type == eAccountType.IncomeWallet ? 2 : _AccountsInterface.account.type,
						appID: appResponse.app.id,
						name: appResponse.app.name,
						favorite: _AccountsInterface.account.favorite,
						exchangeID: appResponse.app.exchangeID,
						status: 2
					};

					const accountRes = await fetch.POSTJSON('saveAccount', { data: accountObj });

					if (accountRes.ok && _AccountsInterface.objects.modal) {
						const accountResponse: ServerAPI.Accounts.SaveAccount = await accountRes.json();
						if (_AccountsInterface.ui.createType == eWalletType.COLD_WALLET && generateColdWallet) {
							const _accountInformation = get(accountInformation);
							// DOWNLOAD COLDSTORAGE WALLET KEYS
							for (let finalKey of generateColdWallet?.mpc) {
								//keyString += `${key.key}~~!!!!~~${valueDecrypted}~~????~~`;
								let keyString = `${finalKey.key}~~!ii!~~${_accountInformation.cid}~~!!!!~~${finalKey.value}~~????~~`;
								let keyName = finalKey.key.split(/partyKeys-\d+-/)[1];
								let fileName = `${accountResponse.account?.id}-${accountResponse.account?.name}`;
								// await this.downloadMPCKey(fileName, keyString);
								const _downloadMPCKeyInterface = get(DownloadMPCKeyInterface);
								_downloadMPCKeyInterface.open = true;
								_downloadMPCKeyInterface.fileName = fileName;
								_downloadMPCKeyInterface.keyName = keyName;
								_downloadMPCKeyInterface.keyString = keyString;
								_downloadMPCKeyInterface.account = accountResponse;
								await storeUpdate(DownloadMPCKeyInterface, _downloadMPCKeyInterface, { replace: true });
								const _MPCSystemInterface = get(MPCSystemInterface);
								_MPCSystemInterface.signature.signingItem._accountID = accountResponse.account?.id ?? 0;
								_MPCSystemInterface.signature.signingItem._accountName = accountResponse.account?.name ?? '';
								await storeUpdate(MPCSystemInterface, _MPCSystemInterface);
							}
							_AccountsInterface = await this.resetWizard();
							await storeUpdate(headerInterface, { ui: { openWizard: false } });
						} else {
							// await recurringModals.hellobar_success({open:true, type:'success', title:`${_AccountsInterface.ui.wizardTitle} Created`});
							// _AccountsInterface.objects.modal.open = true;
							// _AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
						}
					}
				} else {
					// await recurringModals.hellobar_success({open:true, type:'success', title:`${_AccountsInterface.ui.wizardTitle} Created`});
					// _AccountsInterface.objects.modal.open = true;
					// _AccountsInterface.objects.modal.title = `${_AccountsInterface.ui.wizardTitle} Created`;
				}

				// check for $headerInterface.ui.openWizard OR $AccountsManagePageInterface.ui.showWizard
				// then close whichever is open
				if (_AccountsInterface.ui.createType !== eWalletType.COLD_WALLET) {
					await recurringModals.hellobar_success({ open: true, type: 'success', title: `Wallet "${_AccountsInterface.ui.wizardTitle}" Created Successfully` });
				} else {
				}

				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				await updateStore.update();

				if (appResponse.app?.approveID && String(appResponse.app.approveDate ?? '').startsWith('000')) {
					const _ApprovalRequestNote = new ApprovalRequestNote();
					await _ApprovalRequestNote.initRequest(appResponse.app.approveID);
				}

				if (advancedMode) {
					await this.initManagePage(true);
				}

				const _headerInterface = get(headerInterface);
				const _AccountsManagePageInterface = get(AccountsManagePageInterface);
				_headerInterface.ui.openWizard = false;
				_AccountsManagePageInterface.ui.showWizard = false;
				await storeUpdate(headerInterface, { ui: { openWizard: false } }, { replace: false });
				await storeUpdate(AccountsManagePageInterface, { ui: { showWizard: false } }, { replace: false });

				await bbaLoaderComponent({ open: false, identifier: 'createAccount' });

				// await getAccounts({ forceRerender: true, forceNewCache: true });
			}
		} catch (error) {
			await bbaLoaderComponent({ open: false, identifier: 'createAccount' });
			throw Error(`Error creating account: ${error}`);
		}
	};

	handleType = async (reset?: boolean) => {
		const _AccountsInterface = get(AccountsInterface);

		if (reset) {
			// reset selected coins
			_AccountsInterface.account.coins = [];
		}

		if (_AccountsInterface.account.type == eAccountType.IncomeWallet) {
			// IF WALLET
			if (_AccountsInterface.ui.createType == eWalletType.DEFAULT_WALLET) {
				_AccountsInterface.ui.wizardTitle = 'New Wallet';
				// if (_AccountsInterface.account?.name == '' || (_AccountsInterface.account?.name?.startsWith('My') && _AccountsInterface.account?.name?.endsWith('Wallet'))) {
				// 	// _AccountsInterface.account.name = `My ${_AccountsInterface.account.bankName} Wallet`;
				// 	if (_AccountsInterface.account.coins.length) {
				// 		if (_AccountsInterface.account.coins.length == 1) {
				// 			_AccountsInterface.account.name = `My ${_AccountsInterface.account.coins[0].coinCode} Wallet`;
				// 		} else if (_AccountsInterface.account.coins.length > 1) {
				// 			_AccountsInterface.account.name = `My Multicoin Wallet`;
				// 			_AccountsInterface.account.forceOriginalBlockchain = false;
				// 		}
				// 	}
				// }
				if (_AccountsInterface.account.coins.length > 1) {
					_AccountsInterface.account.forceOriginalBlockchain = false;
				}
			} else if (_AccountsInterface.ui.createType == eWalletType.IMPORT_WALLET) {
				_AccountsInterface.account.name = '';
				_AccountsInterface.ui.wizardTitle = 'Import Wallet';
			} else if (_AccountsInterface.ui.createType === eWalletType.COLD_WALLET) {
				_AccountsInterface.ui.wizardTitle = 'New Cold Wallet';
			} else {
				_AccountsInterface.account.name = '';
				_AccountsInterface.ui.wizardTitle = 'Monitor Wallet';
			}
		} else if (_AccountsInterface.account.type == eAccountType.Exchange) {
			// IF API CONNECTOR
			_AccountsInterface.ui.wizardTitle = 'New API Connector';
			const selectedAPI = _AccountsInterface.ui.apiConnectors.filter((type) => type.value == _AccountsInterface.account.exchangeID);
			_AccountsInterface.account.apiKey = '';
			_AccountsInterface.account.secretKey = '';
			_AccountsInterface.account.proxyID = 0;
			_AccountsInterface.account.lockedType = 0; // coin exchanges
			_AccountsInterface.account.tag = '';
			if (
				(selectedAPI && selectedAPI.length > 0 && _AccountsInterface.account.name == '') ||
				(_AccountsInterface.account.name.startsWith('My') && _AccountsInterface.account.name.endsWith('Connector'))
			) {
				_AccountsInterface.account.name = `My ${selectedAPI[0].text} Connector`;
			}

			if (_AccountsInterface.objects.proxyList.length == 0) {
				const response = await fetch.POSTJSONSILENT('getProxies', {});
				if (response.ok) {
					_AccountsInterface.objects.proxyList = await response.json();
				}
			}
		} else if (_AccountsInterface.account.type == eAccountType.Bank) {
			// BANK
			this.loadPlaid();
			_AccountsInterface.ui.wizardTitle = 'New Bank Connector';
		}

		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	getWallet = async (key?: string) => {
		let passObj = {};
		if (key) passObj = { key: key };
		const response = await fetch.POSTJSONSILENT('getWallet', passObj);
		let res = undefined;
		if (response.ok) {
			res = await response.json();
		}
		return res;
	};

	resetWizard = async (type?: number) => {
		const _AccountsInterface = get(AccountsInterface);
		const _AccountsMethods = new AccountsMethods();
		const currentType = _AccountsInterface.account.type;

		if (type && type > 0) {
			// tab switch only
			_AccountsMethods.account.type = currentType;
		}

		const linkHandler: any = window['linkHandler'];
		if (linkHandler) {
			linkHandler.destory();
			delete window['linkHandler'];
		}

		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = _AccountsMethods;
		await multiUpdateStore.update();

		if (type && type > 0) {
			// tab switch only
			await this.init();
		}
		return _AccountsMethods;
	};

	createColdWallet = async (network: 'ETH', account: AddressBook.AccountMethods_CreateAccount) => {
		const _accountInformation = get(accountInformation);
		const recoverable = account.mpcRecovery.available ? true : false;
		debugger;
		const mpcStartWalletCreation = await fetch.POSTJSON('mpcStartWalletCreation', { Network: network, EnableRecovery: recoverable });
		await storeUpdate(MPCWalletCreateInterface, { generating: true });
		let r: ServerAPI.MPC.CreateWalletResponseDto | undefined;
		let mpc: Storage.LocalStorage[] | Response = [];
		if (mpcStartWalletCreation.ok) {
			const res: ServerAPI.MPC.CreateWalletResponseDto = await mpcStartWalletCreation.json();
			r = res;
			if (r?.SessionUuid) {
				const p: MpcWallet.Model.GenerateKeyParams = {
					shareCount: r.ShareCount,
					threshold: r.Threshold,
					uuid: r.SessionUuid
				};
				try {
					const module = await import('$lib/services/mpcWallet/services');
					const mpcWallet = new module.MpcWallet();
					mpc = await mpcWallet.createMPCWallet(p);
					if (mpc instanceof Response) {
						return mpc;
					}
					console.log('%csrc\lib\components\Accounts\services.ts:519 mpc', 'color: #007acc;', mpc);
				} catch (error) {
					const errorMessage = error instanceof Error ? error.message : String(error);
					let errorDetails = '';
					if (error instanceof Error) {
						errorDetails = {
							message: error.message,
							name: error.name,
							stack: error.stack, // This contains the full stack trace!
							// Custom properties if it's a custom error
							...(error as any)
						};
						errorDetails = JSON.stringify(errorDetails);
					}
					ErrorModalAdd({
						id: 'mpc-wallet-creation-error',
						title: 'Problem generating MPC wallet. Please try again or contact support.',
						message: `${errorMessage}.`,
						details: errorDetails,
						trace: 'Service accounts - L713',
						critical: false
					});
				}
			}
		}
		let pass: MPCGenerate = {
			generating: false,
			SessionUuid: r?.SessionUuid ?? ''
		};
		await storeUpdate(MPCWalletCreateInterface, pass);
		return { r, mpc: mpc as Storage.LocalStorage[] };
	};

	downloadMPCKey = async (keyName: string, keyString: string) => {
		const _accountInformation = get(accountInformation);
		const file = generateAndDownloadTXT(`${keyName}`, keyString, true);
	};

	handleAPIInput = async () => {
		if (handleAPIInput_tmr) clearTimeout(handleAPIInput_tmr);
		handleAPIInput_tmr = setTimeout(async () => {
			const _AccountsInterface = get(AccountsInterface);

			if (_AccountsInterface.account.apiKey == '' || _AccountsInterface.account.secretKey == '') return false;

			const passObj: { exchangeID: number; apiK: string; secretK: string; appID: string; proxy: string } = {
				exchangeID: _AccountsInterface.account.exchangeID,
				apiK: _AccountsInterface.account.apiKey,
				secretK: _AccountsInterface.account.secretKey,
				appID: _AccountsInterface.account.appID,
				proxy: _AccountsInterface.account.proxy
			};

			const response = await fetch.POSTJSONSILENT('getBankAccount', passObj);
			if (response.ok) {
				const bankResponse = await response.json();
				_AccountsInterface.objects.bankAccounts = bankResponse;
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
			}
		}, 1000);
	};

	extractProxyName = (selectedID: number, list: iProxy[]) => {
		const _AccountsInterface = get(AccountsInterface);
		let proxyString = '';
		if (list.length > 0 && selectedID > 0) {
			const ps = list.filter((proxy) => proxy.id == selectedID);
			proxyString = ps[0].proxy;
		}
		_AccountsInterface.account.proxy = proxyString;
		updateStore.store = AccountsInterface;
		updateStore.value = _AccountsInterface;
		updateStore.update();
	};

	loadPlaid = async () => {
		const _AccountsInterface = get(AccountsInterface);

		if (!window['Plaid']) {
			loadScript('https://cdn.plaid.com/link/v2/stable/link-initialize.js')
				.then((data) => {
					this.initPlaid();
				})
				.catch((err) => {
					_AccountsInterface.objects.plaid.plaidLoaded = true;
					_AccountsInterface.objects.plaid.plaidError = err;
					updateStore.store = AccountsInterface;
					updateStore.value = _AccountsInterface;
					updateStore.update();
				});
		} else {
			this.initPlaid();
		}
	};

	initPlaid = async () => {
		const _AccountsInterface = get(AccountsInterface);

		const fetchLinkToken = async () => {
			// const response = await fetch.fetch(`${LOCATION_API}/api/PlaidToken/CreateLinkToken`, { method: 'POST' });
			const response = await fetch.POSTJSONSILENT(`${LOCATION_API}/api/PlaidToken/CreateLinkToken`, {});
			const responseJSON = await response.json();
			return responseJSON.link_token;
		};

		const configs = {
			// 1. Pass a new link_token to Link.
			token: await fetchLinkToken(),
			onLoad: () => {
				_AccountsInterface.objects.plaid.plaidLoaded = true;
				_AccountsInterface.objects.plaid.plaidError = '';
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
			},
			onSuccess: async function (public_token: string, metadata: any) {
				const _AccountsInterface = get(AccountsInterface);
				_AccountsInterface.objects.plaid.plaidToken = public_token;
				_AccountsInterface.objects.plaid.plaidMeta = metadata;
				_AccountsInterface.account.name = metadata['institution'].name;
				updateStore.store = AccountsInterface;
				updateStore.value = _AccountsInterface;
				updateStore.update();
			},
			onExit: async function () {
				const linkHandler: any = window['linkHandler'];
				if (!linkHandler) return;
				linkHandler.destroy();
				delete window['linkHandler'];
			}
		};

		const plaid: any = window['Plaid'];
		const linkHandler = plaid.create(configs);
		linkHandler.open();
	};

	getBanks = async () => {
		const response = await fetch.POSTJSONSILENT('getPlaids', { id: 0 });
		let res;
		if (response.ok) {
			res = await response.json();
			multiUpdateStore.store = AccountsInterface;
			multiUpdateStore.set = [{ object: 'objects', key: 'plaids', value: res }];
			multiUpdateStore.update();
		}
		return res;
	};

	close = async () => {
		const _AccountsMethods = new AccountsMethods();

		multiUpdateStore.store = AccountsInterface;
		multiUpdateStore.set = [
			{ object: 'objects', value: _AccountsMethods.objects },
			// { object: 'states', value: _AccountsMethods.states },
			{ object: 'account', value: _AccountsMethods.account },
			{ object: 'states', key: 'isLoadBanks', value: true }
		];
	};

	saveAccount = async (e: iAccountEditMethodsData | iAccountView3) => {
		const response = await fetch.POSTJSON('SaveAccount', { data: e });
		if (response.ok) {
			return true;
		}
		return false;
	};

	availableNetworks = async (coinCode: string, defaultOnly = true) => {
		if (!coinCode) return;
		const response = await fetch.POSTJSONSILENT('availableNetworks', { coinCode }, { cache: true, forceNewCache: false, cacheMaxAgeSeconds: 60 * 10 });
		if (response.ok) {
			const res: tNetworks = await response.json(),
				defaultNet = res.filter((i) => i.isDefault);
			return defaultOnly ? defaultNet : res;
		}
		return [];
	};
	getProxies = async () => {
		const response = await fetch.POSTJSONSILENT('getProxies', {});
		if (response.ok) {
			const res = await response.json();

			updateStore.store = AccountsInterface;
			updateStore.object = 'objects';
			updateStore.key = 'proxyList';
			updateStore.value = res;
			updateStore.update();

			return res;
		}
		return [];
	};

	checkProxy = async (e: number | undefined) => {
		const _AccountsManagePageInterface = new AccountsManagePage();
		_AccountsManagePageInterface.states.proxyState = eProxyStateTypes.loading;
		updateStore.store = AccountsManagePageInterface;
		updateStore.value = _AccountsManagePageInterface;
		updateStore.update(); // instant update for loading icon

		const response = await fetch.POSTJSONSILENT('checkProxy?value=' + e, {});
		if (response.ok) {
			const res = await response.text();
			_AccountsManagePageInterface.states.proxyState = res == 'False' ? eProxyStateTypes.fail : eProxyStateTypes.success;
		} else {
			console.log('failed');
			_AccountsManagePageInterface.states.proxyState = eProxyStateTypes.fail;
		}

		updateStore.store = AccountsManagePageInterface;
		updateStore.value = _AccountsManagePageInterface;
		updateStore.update();
	};

	checkApp = async (e: Partial<AddressBook.app>) => {
		const _AccountsManagePageInterface = new AccountsManagePage();
		_AccountsManagePageInterface.states.appState = eProxyStateTypes.loading;
		updateStore.store = AccountsManagePageInterface;
		updateStore.value = _AccountsManagePageInterface;
		updateStore.update(); // instant update for loading icon

		const postData = {
			cboProxy: e.proxyID,
			txtAPIkey: e.apiKey,
			cboExchange: e.exchangeID
		};

		const response = await fetch.POSTJSONSILENT('checkAppAPI?id=app' + e.id, postData);
		if (response.ok) {
			const res = await response.text();
			_AccountsManagePageInterface.states.appState = res == 'False' ? eProxyStateTypes.fail : eProxyStateTypes.success;
		} else {
			_AccountsManagePageInterface.states.appState = eProxyStateTypes.fail;
		}

		updateStore.store = AccountsManagePageInterface;
		updateStore.value = _AccountsManagePageInterface;
		updateStore.update();
	};

	initManagePage = async (forcePull = false) => {
		const _AccountsManagePageInterface = new AccountsManagePage();
		const accounts = await getAccounts({ cache: true, cacheMaxAgeSeconds: 3600, forceNewCache: forcePull });

		let wallets: (AddressBook.account & { _type: string })[] = [];
		let apps: (AddressBook.account & { _type: string })[] = [];
		let cards: (AddressBook.account & { _type: string })[] = [];
		let banks: (AddressBook.app & { _type: string })[] = [];

		wallets = accounts
			?.filter((e: iAccountView3) => {
				return (e.type === eAccountType.IncomeWallet || e.type === eAccountType.StorageWallet || e.type === eAccountType.InterestWalet) && !e.nftStore;
			})
			.map((item) => ({ ...item, _type: 'wallet' })) ?? [{ app: [] as AddressBook.app[], _type: 'wallet' }];
		for (let index = 0; index < wallets.length; index++) {
			wallets[index].showSubAccounts = true;
		}

		let responseApps: (AddressBook.app & { _type: string })[] = (await getApps(forcePull)) as (AddressBook.app & { _type: string })[];
		if (responseApps.length) {
			apps = accounts
				.filter((e: iAccountView3) => {
					return e.type === eAccountType.Exchange;
				})
				.map((item) => ({ ...item, _type: 'exchange' }));
			for (let index = 0; index < apps.length; index++) {
				apps[index].app = responseApps.filter((e) => {
					return e.id == apps[index].appID;
				});
			}

			// Filtering Cards
			cards = accounts
				.filter((e: iAccountView3) => {
					return e.type === eAccountType.DebitCard;
				})
				.map((item) => ({ ...item, _type: 'card' }));

			for (let index = 0; index < cards.length; index++) {
				cards[index].app = responseApps.filter((e: AddressBook.app) => {
					return e.id == cards[index].appID;
				});
			}

			// Filtering Banks
			banks = responseApps.filter((i) => i.withdrawAvailable);
		}

		wallets.forEach((i) => (i._type = 'wallet'));
		apps.forEach((i) => (i._type = 'app'));
		cards.forEach((i) => (i._type = 'card'));
		banks.forEach((i) => (i._type = 'bank'));

		const accs = [...wallets, ...apps, ...cards, ...banks];

		multiUpdateStore.store = AccountsManagePageInterface;
		multiUpdateStore.set = [
			{ object: 'accounts', value: accs },
			{ object: 'states', key: 'isLoad', value: true }
		];
		await multiUpdateStore.update();
	};

	pinChange = async (e: iAccountView3) => {
		e.favorite = !e.favorite;
		e.status = 3;
		await this.saveAccount(e);
		await this.initManagePage(true);
	};

	saveAccountBulk = async (data: iAccountEditMethodsData) => {
		if (data.subAccounts.length) {
			data['subAccounts'].forEach((account) => {
				account.status = 3; // 3 for update status
				account.name = data.name; // data.name which is $AccountsEditInterface.data.name which being edited
			});

			const response = await fetch.POSTJSON('saveAccountBulk', { data: data.subAccounts });
			if (response.ok) {
				return true;
			}
		}
		return false;
	};

	updateAccount = async (fromDashboard = false) => {
		let result;
		let _permissions = get(permissions);
		const _dashboardGroups = new DashboardGroups();

		const _AccountsManagePageInterface = get(AccountsManagePageInterface);
		const app = _AccountsManagePageInterface.accountEditInterface.app.id
			? _AccountsManagePageInterface.accountEditInterface.app
			: await getApp(_AccountsManagePageInterface.accountEditInterface.data.appID);
		if (
			!_AccountsManagePageInterface.accountEditInterface.data['multiCoin'] &&
			(_AccountsManagePageInterface.accountEditInterface.data['type'] === eAccountType.IncomeWallet ||
				_AccountsManagePageInterface.accountEditInterface.data['type'] === eAccountType.StorageWallet ||
				_AccountsManagePageInterface.accountEditInterface.data['type'] === eAccountType.InterestWalet ||
				_AccountsManagePageInterface.accountEditInterface.data['type'] === eAccountType.Bank)
		) {
			_AccountsManagePageInterface.accountEditInterface.data['status'] = 3;
			if (
				_AccountsManagePageInterface.accountEditInterface.data['type'] === eAccountType.IncomeWallet ||
				_AccountsManagePageInterface.accountEditInterface.data['type'] === eAccountType.StorageWallet
			) {
				// const app: AddressBook.app | undefined = _AccountsManagePageInterface.accountEditInterface.app[0] ?? undefined;
				if (app) {
					app.status = 3;
					app.autoReplenish = _permissions.settingsData.customer.allowReserve ? _AccountsManagePageInterface.accountEditInterface.data.autoReplenish : false;
					await saveApp(app);
				}
			}
			result = await this.saveAccount(_AccountsManagePageInterface.accountEditInterface.data);

			// result = await this.saveAccountBulk(_AccountsEditInterface.data);
		} else if (_AccountsManagePageInterface.accountEditInterface.data['multiCoin']) {
			_AccountsManagePageInterface.accountEditInterface.data['status'] = 3;
			result = await this.saveAccountBulk(_AccountsManagePageInterface.accountEditInterface.data);
		}

		// THIS CODE NEEDS TO BE REPLACED COMPLETELY - THERE MUST NEVER BE ANY LOGIC THAT LOOKS FOR HARDCODED CURRENCY SYMBOL! SERVER MUST BRING STRIPPED UNFORMATTED DATA
		if (_AccountsManagePageInterface.accountEditInterface.data['type'] === eAccountType.Exchange || _AccountsManagePageInterface.accountEditInterface.data['type'] == eAccountType.DebitCard) {
			_AccountsManagePageInterface.accountEditInterface.data['status'] = 3;
			let res;
			if (_AccountsManagePageInterface.accountEditInterface.app) {
				_AccountsManagePageInterface.accountEditInterface.app.status = 3;
				res = await saveApp(_AccountsManagePageInterface.accountEditInterface.app);
			}
			if (res) result = await this.saveAccount(_AccountsManagePageInterface.accountEditInterface.data);
		}

		if (result) {
			if (fromDashboard) {
				await getAccounts({ cache: true, forceNewCache: true });

				await _dashboardGroups.initGroups();
			} else {
				await this.initManagePage(true);
			}
			modal.modalKind = 'success';
			modal.modalOpen = true;
			modal.modalTitle = 'Wallet Updated Successfully';
			modal.modalOnClose = async () => {
				await this.closeModal();
			};
			modal.create();
		}
	};

	closeModal = async () => {
		const _AccountsManagePageInterface = new AccountsManagePage();
		await storeUpdate(
			AccountsManagePageInterface,
			{
				accountEditInterface: _AccountsManagePageInterface.accountEditInterface
			},
			{ replace: false }
		);
	};

	afterSearch = () => {
		const _AccountsManagePageInterface = get(AccountsManagePageInterface);

		// if (_AccountsManagePageInterface.accounts.wallets.length > 0) {
		// 	const w_count = Object(_AccountsManagePageInterface.ui.ref.wallets).filter((e: HTMLElement) => {
		// 		return e && e.className && !e.className.includes('dn-i');
		// 	});
		// 	_AccountsManagePageInterface.ui.w_count = w_count.length;
		// 	if (_AccountsManagePageInterface.ui.w_count !== 0) {
		// 		_AccountsManagePageInterface.states.showWallets = true;
		// 	}
		// }

		// if (_AccountsManagePageInterface.accounts.apps.length > 0) {
		// 	const a_count = Object(_AccountsManagePageInterface.ui.ref.apps).filter((e: HTMLElement) => {
		// 		return e && e.className && !e.className.includes('dn-i');
		// 	});
		// 	_AccountsManagePageInterface.ui.a_count = a_count.length;
		// 	if (_AccountsManagePageInterface.ui.a_count !== 0) {
		// 		_AccountsManagePageInterface.states.showApps = true;
		// 	}
		// }
		// if (_AccountsManagePageInterface.accounts.cards.length > 0) {
		// 	const c_count = Object(_AccountsManagePageInterface.ui.ref.cards).filter((e: HTMLElement) => {
		// 		return e && e.className && !e.className.includes('dn-i');
		// 	});
		// 	_AccountsManagePageInterface.ui.c_count = c_count.length;
		// 	if (_AccountsManagePageInterface.ui.c_count !== 0) {
		// 		_AccountsManagePageInterface.states.showCards = true;
		// 	}
		// }
		// if (_AccountsManagePageInterface.accounts.banks.length > 0) {
		// 	const b_count = Object(_AccountsManagePageInterface.ui.ref.banks).filter((e: HTMLElement) => {
		// 		return e && e.className && !e.className.includes('dn-i');
		// 	});
		// 	_AccountsManagePageInterface.ui.b_count = b_count.length;
		// 	if (_AccountsManagePageInterface.ui.b_count !== 0) {
		// 		_AccountsManagePageInterface.states.showBanks = true;
		// 	}
		// }

		// if (!_AccountsManagePageInterface.ui.w_count && !_AccountsManagePageInterface.ui.a_count && !_AccountsManagePageInterface.ui.c_count && !_AccountsManagePageInterface.ui.b_count) {
		// 	_AccountsManagePageInterface.states.showEmpty = true;
		// } else {
		// 	_AccountsManagePageInterface.states.showEmpty = false;
		// }

		// updateStore.store = AccountsManagePageInterface;
		// updateStore.value = _AccountsManagePageInterface;
		// updateStore.update();
	};

	toggleList = (e: string | number | null) => {
		const _AccountsManagePageInterface = get(AccountsManagePageInterface);
		let param = 'all';

		switch (e) {
			case 1: // all
			case 2: // wallets
			case 3: // api
			case 4: // banks
			case 5: // debit cards
				_AccountsManagePageInterface.states.showWallets = true;
				_AccountsManagePageInterface.states.showApps = true;
				_AccountsManagePageInterface.states.showBanks = true;
				_AccountsManagePageInterface.states.showCards = true;

				param = e.toString();
				// eslint-disable-next-line no-case-declarations
				const _URLParams = new URLParams();
				_URLParams.set('type', param);
				_URLParams.push();

				break;
			case 'wallets':
				_AccountsManagePageInterface.states.showWallets = !_AccountsManagePageInterface.states.showWallets;
				break;
			case 'apps':
				_AccountsManagePageInterface.states.showApps = !_AccountsManagePageInterface.states.showApps;
				break;
			case 'banks':
				_AccountsManagePageInterface.states.showBanks = !_AccountsManagePageInterface.states.showBanks;
				break;
			case 'cards':
				_AccountsManagePageInterface.states.showCards = !_AccountsManagePageInterface.states.showCards;
				break;
		}

		updateStore.store = AccountsManagePageInterface;
		updateStore.value = _AccountsManagePageInterface;
		updateStore.update();
	};

	showWizard = (show = true) => {
		const _permissions = get(permissions);
		if (_permissions.wallets) {
			updateStore.store = AccountsManagePageInterface;
			updateStore.object = 'ui';
			updateStore.key = 'showWizard';
			updateStore.value = show;
			updateStore.update();
		} else {
			recurringModals.noPermissions();
		}
	};

	toggleAutoReplanish = (app: Partial<AddressBook.app>) => {
		if (!app.autoReplenish) {
			app.autoReplinishMinTrigger = 0;
			// data.app[0].autoReplinishMinTrigger_ = 0;
			app.autoReplinishAmount = 0;
			// data.app[0].autoReplinishAmount_ = 0;

			updateStore.store = AccountsManagePageInterface;
			updateStore.object = 'accountEditInterface.app';
			updateStore.value = app;
			updateStore.update();
		}
	};

	formatIfDashboard = async () => {
		const _AccountsManagePageInterface = get(AccountsManagePageInterface);
		await getApps();

		const app = get(apps).filter((e: AddressBook.app) => {
			return e.id === _AccountsManagePageInterface.accountEditInterface.data['appID'];
		});

		updateStore.store = AccountsManagePageInterface;
		updateStore.object = 'accountEditInterface.app';
		updateStore.value = app;
		updateStore.update();
	};
}

export const saveApp = async (e: AddressBook.app) => {
	const response = await fetch.POSTJSON('SaveApp', { data: e });
	let res: AddressBook.app | undefined = undefined;
	if (response.ok) {
		res = (await response.json()) as AddressBook.app;
		if (res.errors && res.errors.length) {
			res = undefined;
		}
	}
	return res;
};
export const updateAppFromAccount = async (account: iAccountView3, update: Partial<AddressBook.app>) => {
	const appID = account.appID;
	const app = (await getApp(appID)) ?? undefined;
	if (app) {
		const response = await fetch.POSTJSON('SaveApp', { data: { ...app, ...update, status: eStatus.Updated } });
		let res: AddressBook.app | undefined = undefined;
		if (response.ok) {
			res = (await response.json()) as AddressBook.app;
			if (res.errors && res.errors.length) {
				res = undefined;
			}
		}
		return res;
	} else {
		return undefined;
	}
};

export const deleteApp = async (e: AddressBook.app) => {
	const _appData = e;
	_appData.status = eStatus.Deleted;
	const response = await fetch.POSTJSON('SaveApp', { data: _appData });
	let res: AddressBook.app | undefined = undefined;
	if (response.ok) {
		res = (await response.json()) as AddressBook.app;
	}
	return res;
};

export const getForwardToAccounts = async (idToExclude?: number) => {
	const _AccountsInterface = get(AccountsInterface);
	const _accounts = get(accountsIncludingSub);

	const wallets: iAccountView3[] = [];
	for (const account of _accounts) {
		if ((idToExclude && (account.id === idToExclude || account.appID === idToExclude)) || account.subAccount) continue;
		if (account.type == eAccountType.IncomeWallet || account.type == eAccountType.StorageWallet) wallets.push(account);
	}

	_AccountsInterface.objects.forwardToWallets = wallets;
	updateStore.store = AccountsInterface;
	updateStore.value = _AccountsInterface;
	updateStore.update();
	return wallets;
};

export const accountEdit = async (account: iAccountView3 & { app?: AddressBook.app[] }) => {
	const _permissions = get(permissions);
	if (!_permissions.wallets) {
		recurringModals.noPermissions();
		return;
	}
	const ac = clone(account);
	// const _AccountsManagePageInterface = new AccountsManagePage();
	const app = account.app && account.app[0] ? clone(account.app[0]) : ({} as AddressBook.app);
	multiUpdateStore.store = AccountsManagePageInterface;
	multiUpdateStore.set = [
		{ object: 'accountEditInterface.data', value: ac },
		{ object: 'accountEditInterface.app', value: app },
		{ object: 'accountEditInterface.open', value: true }
	];
	await multiUpdateStore.update();
	return true;
};

export const appSettings = async (appID, lockedType?) => {
	const _permissions = get(permissions);
	if (!_permissions.wallets) {
		recurringModals.noPermissions();
		return;
	}
	// return false; // TEMP
	const _AppSettingsInterface = get(AppSettingsInterface);
	await getForwardToAccounts(appID);
	const app = await getApp(appID);
	if (app) {
		console.log(app);
		_AppSettingsInterface.app = app;
		_AppSettingsInterface.ui.open = true;
		if (lockedType === eAppLockType.NftStorage) {
			// If app is NFT storage than we check for automatic hosting payments setting and warn a user if they have it set to "automatic"
			_AppSettingsInterface.ui.message = 'Please note that when setting up the auto forward feature, any fees associated with transfers and machines will be deducted from the forwarded to wallet.';
		} else {
			_AppSettingsInterface.ui.message = '';
		}
	}

	await storeUpdate(AppSettingsInterface, _AppSettingsInterface);
};

export const appSettingsSave = async () => {
	const _AppSettingsInterface = get(AppSettingsInterface);
	_AppSettingsInterface.app.status = eStatus.Updated;

	await saveApp(_AppSettingsInterface.app);
	await storeUpdate(AppSettingsInterface, _AppSettingsInterface);

	const _accounts = get(accountsIncludingSub);
	const forwardedToAccount = _accounts.find((i) => i.GroupID === _AppSettingsInterface.app.forwardToGroupID);
	await storeUpdate(ForwardToGroupName, forwardedToAccount ? forwardedToAccount.displayNameShort : '');

	recurringModals.success({
		title: 'Wallet Application Saved Successfully',
		onCloseRun: () => appSettingsClose()
	});
};

const appSettingsClose = async () => {
	await storeUpdate(AppSettingsInterface, new AppSettingsMethod());
	await getAccounts({ cache: true, forceNewCache: true });
};

export class DownloadMPCKey {
	open = false;
	fileName = '';
	keyName = '';
	keyString = '';
	account: ServerAPI.Accounts.SaveAccount | undefined = undefined;
}
export const DownloadMPCKeyInterface = writable(new DownloadMPCKey());

/*
Public Enum eAppType
	None = 0
	Wallet = 1
	Bank = 4
	Exchange = 5
	DebitCard = 6
End Enum
*/
