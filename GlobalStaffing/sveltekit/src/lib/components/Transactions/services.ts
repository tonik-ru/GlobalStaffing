import { eAccountType, eSearchStatus } from '$lib/services/misc/types';
import { writable, get } from 'svelte/store';
import fetch from '$lib/services/utilities/fetch';
import { MultiUpdateStore, UpdateStore, accountsIncludingSub, storeUpdate, route, accountInformation } from '$lib/services/utilities/stores';
import { round } from '$lib/services/utilities/format';
import { ModalCreate } from '../modals/modalHandler';
import { bbaLoaderComponent } from '$lib/components/loaders/BBALoader.svelte';
import _ from '$lib/services/utilities/languages';
import { AccountsInterface, Transactions as DashboardTransactions, getAccounts } from '../Dashboard/services';
import { page } from '$app/stores';
import { gotoAdvanced } from '$lib/services/utilities/urls';
import { recipientsGet } from '../AddressBook/services';

import { Reports, ReportsInterface } from '../Reports/services';
import { URLParams } from '$lib/services/utilities/urls';
import { RecurringModals } from '../modals/recurringModals';
import { calculateOriginalNumber } from '$lib/services/utilities/math';
import { Approvals } from '$lib/components/Header/services';
import { MPCSystemInterface, MPCSystemInterfaceReset } from '$lib/components/MPC/services';
import { ErrorModal, ErrorModalAdd } from '$components/elements/services';

const updateStore = new UpdateStore();
const multiUpdateStore = new MultiUpdateStore();
const modal = new ModalCreate();
const recurringModals = new RecurringModals();

export const getTransactionDetails = async (
	id: number,
	config: Fetch.Cache & { approval?: ServerAPI.Transactions.processTransactionSignatureResponse; transaction?: Transactions.iTransactionView1 }
): Promise<Transactions.iGetTransactionsResult | undefined> => {
	const _config = { cache: true, cacheMaxAgeSeconds: 20, forceNewCache: false, ...config, errorHandler: { customErrorHandler: true } };
	const { approval, transaction } = config;
	const _accountInformation = get(accountInformation);
	let r: Transactions.iGetTransactionsResult = {} as Transactions.iGetTransactionsResult;
	if (id) {
		let crossCustomer = false;
		let approvalCustomerID: number | undefined = undefined;
		if (approval || transaction?.customerID) {
			approvalCustomerID = approval?.customerID || transaction?.customerID;
			crossCustomer = approvalCustomerID && approvalCustomerID !== _accountInformation.cid ? true : false;
		}
		const request = await fetch.POSTJSONSILENT(
			'GetTransactions',
			{ id: id, qboSyncStatus: -1, customerID: crossCustomer ? approvalCustomerID : undefined } as Transactions.GetTransactionsInput,
			_config
		);
		if (request?.ok) {
			r = await request.json();
			if (Array.isArray(r.transactions) && r.transactions.length) {
				const tx = r.transactions[0];
				await storeUpdate(TransactionDetailsInterface, { transaction: tx }, { replace: false });
				// if (tx.id) {
				// 	const _AccountsInterface = get(AccountsInterface);
				// 	if (Array.isArray(_AccountsInterface?.objects?.transactions?.transactions)) {
				// 		let matchTX = _AccountsInterface?.objects?.transactions?.transactions?.find((i) => i.id === tx.id);
				// 		if (matchTX) {
				// 			matchTX = tx
				// 			await storeUpdate(AccountsInterface, { 'objects.transactions': _AccountsInterface.objects.transactions }, { replace: false });
				// 		}
				// 	}
				// 	//await storeUpdate(AccountsInterface, { 'objects.transactions': transactions }, { replace: false });
				// }
			}
		} else {
			try {
				r = await request.json();
				let errorMessage = 'There was an error loading the transaction details. Please try again later.';
				if (Array.isArray(r) && r.length) {
					errorMessage = r[0].Value;
				}
				await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Transaction Details Error', message: errorMessage });
				return undefined;
			} catch (error) {
				await recurringModals.hellobar_error({ open: true, type: 'error', title: 'Transaction Details Error', message: JSON.stringify(error) });
				return undefined;
			}
		}
	}
	return r;
};

export const activityDetailsRefresh = async (id: number, transaction: Transactions.iTransactionView1) => {
	const transactions = await getTransactionDetails(id, { cache: true, cacheMaxAgeSeconds: 5, forceNewCache: true, transaction: transaction });
	if (!transactions) {
		return;
	}
	// const r = transactions?.transactions?.[0] ?? ({} as Transactions.iTransactionView1);
	const r = transactions.transactions.find((i) => i.id === id) ?? ({} as Transactions.iTransactionView1);
	if (r) {
		await storeUpdate(TransactionDetailsInterface, { transaction: r } as TransactionDetails);
		await storeUpdate(TransactionDetailsInterfaceUpdater, new Date());
	}
	return r;
};

// export const SERVER_TRANSACTIONS: any[] = []; // TODO: ADD REAL SERVER OBJECT TYPE

class TransactionMethods {
	ui = {
		id: '',
		cboType: '',
		txtID: '',
		cboProfile: '',
		cboStatus: eSearchStatus.None,
		cboInvoice: '',
		minTxtDebitDate: '01/01/2018',
		maxTxtDebitDate: new Date(),
		minFiatAmount: undefined,
		maxFiatAmount: undefined,
		minTxtScheduleDate: '',
		maxTxtScheduleDate: '',
		choScheduleProfile: '',
		cboQBStatus: 0,
		txtIDMobile: '',
		receipientID: '',
		walletAddresses: [] as string[],
		accountID: '',
		accountType: 1,
		resultsLoading: false,
		activeComponent: ''
	};

	hasAid = false;
	profiles: tProfiles = [];
	recipients: iAddress[] = [];

	scheduled = {
		searched: false,
		totalTransactions: 0,
		totalMoney: 0
	};
	scheduledTransactions: any[] = [];

	debit = {
		searched: false,
		searchSource: '',
		headerRules: {
			showPO: false,
			showInvoice: false,
			showNote: false
		},
		gridByAccountType: 1,

		pendingRefund: 0,
		totalTransactions: 0,
		totalCredits: 0,
		totalDebits: 0
	};
	debitGridHeaders: iDataGridDynamicHeader[] = [];
	debitTransactions: Transactions.iTransactionView1[] = [];

	quickBooks = {
		searched: false,
		requestQboStatus: 0,
		sortColumn: 0,
		sortDecending: true
	};
	quickBooksTransactions: any[] = [];
	quickBooksCheckedRows: any[] = [];

	modal = {
		notes: '',
		transactionID: -1,
		open: false
	};
}

// export const TransactionsInterface = writable(clone(TransactionsMethods));
export const TransactionsInterface = writable(new TransactionMethods());

export class Transactions {
	getURL = async () => {
		const _TransactionsInterface = get(TransactionsInterface);
		type ui_property = { [propKey: string]: any };
		const _ui: ui_property = _TransactionsInterface.ui;

		const _URLParams = new URLParams();
		const params = _URLParams.entries();
		// for (let param of params) {
		for (const param of params) {
			const key = Object.keys(param)[0];
			if (param && typeof _ui[key] !== 'undefined') {
				let filters = _ui[key];
				let parameters = Array.isArray(param) ? (param.length == 1 && param[0].indexOf(',') > -1 ? param[0].split(',') : param) : typeof param === 'object' ? param[Object.keys(param)[0]] : param;
				if (typeof parameters === 'string' && parameters.indexOf(',') > -1) parameters = parameters.split(','); // converts array's or objects value with commas into array
				if (Array.isArray(filters)) {
					if (filters.length) {
						filters.push(parameters);
					} else {
						filters = Array.isArray(parameters) ? parameters : [parameters];
					}
				} else if ((typeof filters == 'string' || typeof filters == 'number') && typeof parameters === 'string') {
					filters = parameters;
				}
				_ui[Object.keys(param)[0]] = filters;
			}
		}

		_ui.txtID = _ui.txtID !== '' ? _ui.txtID?.replace(/\D/g, '') : '';
		multiUpdateStore.store = TransactionsInterface;
		multiUpdateStore.set = [{ object: 'ui', value: _ui }];
		await multiUpdateStore.update();
	};

	setURL = async () => {
		const _TransactionsInterface = get(TransactionsInterface);

		// Only include non-empty parameters
		const params: Record<string, string> = {};
		if (_TransactionsInterface.ui.id) params.id = _TransactionsInterface.ui.id;
		if (_TransactionsInterface.ui.txtID) params.txtID = _TransactionsInterface.ui.txtID;

		// Use replaceParams to ensure old parameters are removed
		gotoAdvanced('/activity', params, { replaceParams: true });
	};

	initData = async () => {
		const _TransactionsInterface = get(TransactionsInterface);
		const query = window ? window.location.search : undefined;
		if (query) {
			const params = new URLSearchParams(query);
			// if (query.indexOf('aid') !== -1) {
			//     _TransactionsInterface.data.hasAid = true;
			// }

			let id: string | null = '';
			if (query.indexOf('id') !== -1) {
				id = params.get('id');
			}
			await this.getURL();

			if (id) {
				const _accountsIncludingSub: any = get(accountsIncludingSub);
				if (id.length > 20) {
					let findAccount = _accountsIncludingSub.filter((i: any) => i.address == id);
					if (findAccount.length) {
						if (findAccount.length > 1) {
							findAccount = findAccount.filter((i: any) => i.isPaymentAllowed || i.isTransferAllowed);
						}
						if (findAccount.length) {
							_TransactionsInterface.ui.accountID = findAccount[0].id;
							_TransactionsInterface.ui.walletAddresses = [findAccount[0].address];
							_TransactionsInterface.ui.accountType = findAccount[0].type;
						}
					}
				} else if (id === 'all') {
					_TransactionsInterface.ui.accountID = 'all';
					_TransactionsInterface.ui.walletAddresses = [];
					_TransactionsInterface.ui.accountType = 0;
				} else {
					const findAccount = _accountsIncludingSub.filter((i: any) => i.id == id);
					if (findAccount.length) {
						_TransactionsInterface.ui.accountID = findAccount[0].id;
						_TransactionsInterface.ui.walletAddresses = [findAccount[0].address];
						_TransactionsInterface.ui.accountType = findAccount[0].type;
					}
				}
				this.search(2);
			}
		}

		updateStore.store = TransactionsInterface;
		updateStore.value = _TransactionsInterface;
		await updateStore.update();
	};

	getRecipients = async () => {
		const recipients = await recipientsGet();
		const _TransactionsInterface = get(TransactionsInterface);
		if (recipients && recipients.recipients && recipients.recipients.length) {
			_TransactionsInterface.recipients = recipients.recipients;
		}
		await storeUpdate(TransactionsInterface, { recipients: _TransactionsInterface.recipients }, { replace: false });
	};

	// getProfiles = async () => {
	// 	const response = await fetch.POSTJSONSILENT('getProfiles', {}, { cache: true, cacheMaxAgeSeconds: 30 });
	// 	if (response.ok) {
	// 		const data = await response.json();
	// 		updateStore.store = TransactionsInterface;
	// 		updateStore.object = 'profiles';
	// 		updateStore.value = data.profiles;
	// 		updateStore.update();
	// 	}
	// };

	search = async (type: number) => {
		const _TransactionsInterface = get(TransactionsInterface);
		const sendObj: any = {};
		let source: any = undefined;
		sendObj['qboSyncStatus'] = -1; // always null unless type 3
		sendObj['accountID'] = _TransactionsInterface.ui.accountID && _TransactionsInterface.ui.accountID !== 'all' ? _TransactionsInterface.ui.accountID : '';
		if (type === 1) {
			// _TransactionsInterface.scheduled.searched = false;
			// _TransactionsInterface.scheduledTransactions = [];
			// _TransactionsInterface.scheduled.totalTransactions = 0;
			// _TransactionsInterface.scheduled.totalMoney = 0;
			// sendObj['scheduleOnly'] = true;
			// sendObj['fromDate'] = _TransactionsInterface.ui.minTxtScheduleDate;
			// sendObj['toDate'] = _TransactionsInterface.ui.maxTxtScheduleDate;
			// sendObj['profileID'] = _TransactionsInterface.ui.choScheduleProfile;
		} else if (type === 2) {
			// credits/debits activity
			_TransactionsInterface.debit.searched = false;
			_TransactionsInterface.debitTransactions = [];
			_TransactionsInterface.debit.pendingRefund = 0;
			_TransactionsInterface.debit.totalTransactions = 0;
			_TransactionsInterface.debit.totalCredits = 0;
			_TransactionsInterface.debit.totalDebits = 0;
			sendObj['status'] = _TransactionsInterface.ui.cboStatus || undefined;
			sendObj['id'] = _TransactionsInterface.ui.txtID;
			sendObj['fromDate'] = _TransactionsInterface.ui.minTxtDebitDate;
			sendObj['toDate'] = _TransactionsInterface.ui.maxTxtDebitDate;
			sendObj['minFiatAmount'] = _TransactionsInterface.ui.minFiatAmount;
			sendObj['maxFiatAmount'] = _TransactionsInterface.ui.maxFiatAmount;
			sendObj['recipientID'] = _TransactionsInterface.ui.receipientID;
			if (_TransactionsInterface.ui.txtID) {
				// search by ID should check all dates
				sendObj['fromDate'] = '1/1/2018';
				sendObj['toDate'] = '';
			}
			sendObj['type'] = _TransactionsInterface.ui.cboType;
			// sendObj['profileID'] = _TransactionsInterface.ui.cboProfile;
			// sendObj['status'] = _TransactionsInterface.ui.cboStatus;
			sendObj['invoice'] = _TransactionsInterface.ui.cboInvoice;

			if (Array.isArray(_TransactionsInterface.ui.walletAddresses) && _TransactionsInterface.ui.walletAddresses.length) {
				sendObj['walletAddresses'] = _TransactionsInterface.ui.walletAddresses;
				source = _TransactionsInterface.ui.walletAddresses;
			} else if (_TransactionsInterface.ui.accountID === 'all') {
				sendObj['walletAddress'] = 'all';
				source = 'all';
			} else {
				sendObj['accountID'] = _TransactionsInterface.ui.accountID;
				source = _TransactionsInterface.ui.accountID;
			}
			_TransactionsInterface.debit.searchSource = source;
		} else if (type === 3) {
			// _TransactionsInterface.quickBooks.searched = false;
			// _TransactionsInterface.quickBooksTransactions = [];
			// _TransactionsInterface.quickBooksCheckedRows = [];
			// _TransactionsInterface.quickBooks.requestQboStatus = _TransactionsInterface.ui.cboQBStatus;
			// sendObj['qboSyncStatus'] = _TransactionsInterface.ui.cboQBStatus;
		}

		_TransactionsInterface.ui.resultsLoading = true;

		updateStore.store = TransactionsInterface;
		updateStore.value = _TransactionsInterface;
		await updateStore.update();
		const response = await fetch.POSTJSONSILENT('GetTransactions', sendObj);
		if (response.ok) {
			const data = await response.json();
			const pendingRefund = (data && data.pendingRefund) || 0;
			let headerRulesPO = false;
			let headerRulesInvoice = false;
			let headerRulesNote = false;

			let transactions: Transactions.iTransactionView1[] = [];
			if (Array.isArray(data)) {
				transactions = data;
			} else if (data.transactions && data.transactions.length) {
				transactions = data.transactions;
			}

			// transactions[0].lastErrorSeverity = 3;
			// transactions[0].lastError = 'Test error longer error message that should be truncated';

			if (type == 1) {
				let totalTransactions = 0,
					totalMoney = 0;
				if (transactions && transactions.length > 0) {
					transactions.forEach((item: any) => {
						if (item.confirmStatus === 2) {
							totalTransactions++;
							totalMoney += Number(item.amount || 0);
						}
						item.profile = _TransactionsInterface.profiles.find((profile: any) => profile.id === item.destinationProfileID);
					});
				}
				_TransactionsInterface.scheduledTransactions = transactions;
				_TransactionsInterface.scheduled.totalTransactions = totalTransactions;
				_TransactionsInterface.scheduled.totalMoney = totalMoney;
			} else if (type == 2) {
				let totalTransactions = 0,
					totalCredits = 0,
					totalDebits = 0;
				if (transactions && transactions.length > 0) {
					transactions = transactions.filter((item: any) => item.type !== 9 || _TransactionsInterface.ui.txtID !== '' || item.fromAmountFiat !== 0);
					transactions.forEach((item: any) => {
						if (!headerRulesPO && item.po) {
							headerRulesPO = true;
						}
						if (!headerRulesPO && item.invoice) {
							headerRulesInvoice = true;
						}
						if (!headerRulesPO && item.notes) {
							headerRulesNote = true;
						}
						if (Array.isArray(data)) {
							totalTransactions++;
							totalCredits += Number(item.type == 'Credit' ? item.amount : 0);
							totalDebits += Number(item.type == 'Debit' ? item.amount : 0);
						} else {
							if (item.confirmStatus === 2) {
								totalTransactions++;
								if (item.debit || (item.fromWalletBB && item.fromWalletBB === item.toWalletBB)) {
									totalDebits += item.fromAmountFiat;
								}
								if (!item.debit || (item.fromWalletBB && item.fromWalletBB === item.toWalletBB)) {
									totalCredits += item.toAmountFiat;
								}
								// NOTE: item.fromWalletBB && item.fromWalletBB === item.toWalletBB IS A SPECIAL CASE WHEN FUNDS ARE TRANSFERRED WITHIN A MULTIWALLET AND IT SHOULD COUNT AS IN AND OUT
							}
						}
					});
				}
				_TransactionsInterface.debitTransactions = transactions;
				_TransactionsInterface.debit.pendingRefund = round(pendingRefund, 2);
				_TransactionsInterface.debit.totalTransactions = totalTransactions;
				_TransactionsInterface.debit.totalCredits = round(totalCredits, 2);
				_TransactionsInterface.debit.totalDebits = round(totalDebits, 2);

				_TransactionsInterface.debit.headerRules.showPO = headerRulesPO;
				_TransactionsInterface.debit.headerRules.showInvoice = headerRulesInvoice;
				_TransactionsInterface.debit.headerRules.showNote = headerRulesNote;
			} else if (type == 3) {
				_TransactionsInterface.quickBooksTransactions = transactions;
				_TransactionsInterface.quickBooksCheckedRows = transactions.map((item: any) => Object.assign({ id: item['id'], checked: false, lock: item['lock'] }));
			}
		}

		if (type === 1) {
			_TransactionsInterface.scheduled.searched = true;
		} else if (type === 2) {
			_TransactionsInterface.debit.searched = true;
		} else if (type === 3) {
			_TransactionsInterface.quickBooks.searched = true;
		}
		_TransactionsInterface.ui.resultsLoading = false;
		updateStore.store = TransactionsInterface;
		updateStore.value = _TransactionsInterface;
		await updateStore.update();

		if (type === 2) {
			await this.switchAccount();
		}
	};

	download = () => {
		//TODO: Implement download
		alert('Feature not available yet.');
		// const {cboType, minTxtDebitDate, maxTxtDebitDate, txtID, cboProfile, cboStatus, cboInvoice, walletAddress} = get(TransactionsInterface).ui;
		// window.open('/Transactions?action=download&type=' + encodeURI(type)
		//     + '&cboType=' + encodeURI(cboType)
		//     + '&txtFromDate=' + encodeURI(minTxtDebitDate)
		//     + '&txtToDate=' + encodeURI(maxTxtDebitDate)
		//     + '&txtID=' + encodeURI(txtID)
		//     + '&cboProfile=' + encodeURI(cboProfile)
		//     + '&cboStatus=' + encodeURI(cboStatus)
		//     + '&cboInvoice=' + encodeURI(cboInvoice)
		//     + '&w=' + walletAddress
		// );
	};

	dl = async () => {
		const reports = new Reports();
		await reports.init();
		const _ReportsInterface = get(ReportsInterface);
		const _TransactionsInterface = get(TransactionsInterface);
		const index = _ReportsInterface.reports.types.findIndex((e: any) => {
			return e.name == 'Activity';
		});
		updateStore.store = ReportsInterface;
		updateStore.object = 'reports';
		updateStore.key = 'buildType';
		updateStore.value = index;
		await updateStore.update();

		await reports.buildUI();

		const walletIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e: any) => {
			return e.name == 'Wallet';
		});
		_ReportsInterface.reports.buildUI.creterias[walletIndex].value = String(_TransactionsInterface.ui.accountID == 'all' ? 0 : _TransactionsInterface.ui.accountID);

		const fromIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e: any) => {
			return e.name == 'From';
		});
		_ReportsInterface.reports.buildUI.creterias[fromIndex].value =
			_TransactionsInterface.ui.txtID == '' ? this.toCorrectDateFormat(_TransactionsInterface.ui.minTxtDebitDate) : this.toCorrectDateFormat('1/1/2018');

		const toIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e: any) => {
			return e.name == 'To';
		});
		_ReportsInterface.reports.buildUI.creterias[toIndex].value = this.toCorrectDateFormat(_TransactionsInterface.ui.maxTxtDebitDate);

		const typeIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e: any) => {
			return e.name == 'Type';
		});
		_ReportsInterface.reports.buildUI.creterias[typeIndex].value = _TransactionsInterface.ui.cboType == '' ? '0' : String(_TransactionsInterface.ui.cboType);

		const profileIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e: any) => {
			return e.name == 'Profile';
		});
		_ReportsInterface.reports.buildUI.creterias[profileIndex].value = _TransactionsInterface.ui.choScheduleProfile == '' ? '0' : String(_TransactionsInterface.ui.choScheduleProfile);

		const statusIndex = _ReportsInterface.reports.buildUI.creterias.findIndex((e: any) => {
			return e.name == 'Status';
		});
		_ReportsInterface.reports.buildUI.creterias[statusIndex].value = _TransactionsInterface.ui.cboStatus == eSearchStatus.None ? '0' : String(_TransactionsInterface.ui.cboStatus);

		const transactionID = _ReportsInterface.reports.buildUI.creterias.findIndex((e: any) => {
			return e.name == 'Transaction ID';
		});
		_ReportsInterface.reports.buildUI.creterias[transactionID].value = _TransactionsInterface.ui.txtID == '' ? '0' : String(_TransactionsInterface.ui.txtID.replace(/\D/g, ''));

		console.log(_ReportsInterface.reports.buildUI);
		// window.open('/reports');

		// await reports.generate();
		await reports.download();
	};

	toCorrectDateFormat = (e: Date | string) => {
		const dt = new Date(e);

		const date = dt.getDate() <= 9 ? '0' + dt.getDate() : dt.getDate();
		const month = dt.getMonth() + 1 <= 9 ? '0' + (dt.getMonth() + 1) : dt.getMonth() + 1;
		const year = dt.getFullYear();

		return month + '/' + date + '/' + year;
	};
	switchAccount = async () => {
		const _TransactionsInterface = get(TransactionsInterface);
		const id = _TransactionsInterface.ui.accountID;
		const addresses = _TransactionsInterface.ui.walletAddresses;
		const type = _TransactionsInterface.ui.accountType;

		_TransactionsInterface.debit.gridByAccountType = type;
		/* primary, wallet or interest wallet */
		if (
			!_TransactionsInterface.ui.accountType ||
			_TransactionsInterface.ui.accountType == eAccountType.IncomeWallet ||
			_TransactionsInterface.ui.accountType == eAccountType.StorageWallet ||
			_TransactionsInterface.ui.accountType == eAccountType.InterestWalet
		) {
			_TransactionsInterface.debitGridHeaders = [
				{ text: _.GetLabel('Type'), id: 'type', customCellID: 'type', sortable: true, maxWidth: 220 },
				{ text: 'Destination', id: 'destination', customCellID: 'destination', sortable: true },
				{ text: _.GetLabel('Invoice'), id: 'invoice', customCellID: 'invoice', visible: _TransactionsInterface.debit.headerRules.showInvoice, sortable: true },
				{ text: _.GetLabel('PO'), id: 'po', customCellID: 'po', visible: _TransactionsInterface.debit.headerRules.showPO, sortable: true },
				{ text: _.GetLabel('Status'), id: 'status', customCellID: 'status', sortable: true },
				{ text: 'Sent', id: 'sent', customCellID: 'sent', maxWidth: 150, sortable: true },
				{ text: 'Received', id: 'received', customCellID: 'received', maxWidth: 150, sortable: true },
				{ text: _.GetLabel('Balance'), id: 'balance', customCellID: 'balance', maxWidth: 150, sortable: true }
			];
		} else if (_TransactionsInterface.ui.accountType == eAccountType.Bank) {
			// bank
			_TransactionsInterface.debitGridHeaders = [
				{ text: _.GetLabel('Date'), id: 'bankDate', customCellID: 'bankDate', sortable: true },
				{ text: _.GetLabel('Type'), id: 'bankType', customCellID: 'bankType', sortable: true },
				{ text: 'Name', id: 'bankName', customCellID: 'bankName', sortable: true },
				{ text: 'Description', id: 'bankDescription', customCellID: 'bankDescription', sortable: true }
			];
		} else if (_TransactionsInterface.ui.accountType == eAccountType.DebitCard) {
			// DebitCard
			_TransactionsInterface.debitGridHeaders = [
				{ text: _.GetLabel('Date'), id: 'cardDate', customCellID: 'cardDate', sortable: true },
				{ text: _.GetLabel('Type'), id: 'cardType', customCellID: 'cardType', sortable: true },
				{ text: 'Name', id: 'cardName', customCellID: 'cardName', sortable: true },
				{ text: 'Description', id: 'cardDescription', customCellID: 'cardDescription', sortable: true },
				{ text: 'Amount', id: 'cardAmount', customCellID: 'cardAmount', sortable: true }
			];
		}

		let param = '';
		if (addresses && addresses.length === 1) {
			param = addresses[0];
		} else {
			param = '';
		}
		_TransactionsInterface.ui.id = param;
		updateStore.store = TransactionsInterface;
		updateStore.object = 'ui';
		updateStore.value = _TransactionsInterface.ui;
		await updateStore.update();
		await this.setURL();
	};

	editNote = async (id: number, notes: string) => {
		multiUpdateStore.store = TransactionsInterface;
		multiUpdateStore.set = [
			{ object: 'modal.transactionID', value: id },
			{ object: 'modal.notes', value: notes },
			{ object: 'modal.open', value: true }
		];
		await multiUpdateStore.update();
	};

	saveTransaction = async () => {
		this.closeModal();
		// fullPageLoader();
		await bbaLoaderComponent({ open: true, identifier: 'saveTransaction' });
		const _TransactionsInterface = get(TransactionsInterface);
		const { transactionID, notes } = _TransactionsInterface.modal;
		const _TransactionDetailsInterface = get(TransactionDetailsInterface);
		const transaction = _TransactionDetailsInterface.transaction;
		const _accountInformation = get(accountInformation);
		let crossCustomer = false;
		if (transaction?.customerID) {
			crossCustomer = transaction.customerID !== _accountInformation.cid ? true : false;
		}
		const response = await fetch.POSTJSONSILENT('SaveTransaction', {
			ID: transactionID,
			Note: notes,
			ChangeNote: true,
			customerID: crossCustomer ? transaction.customerID : undefined
		} as Transactions.SaveTransactionInput);
		if (response.ok) {
			modal.modalKind = 'success';
			modal.modalTitle = 'Successfully saved!';
			_TransactionsInterface.debitTransactions.forEach((item: any) => {
				if (item.ID === transactionID) {
					item.notes = notes;
				}
			});
			updateStore.store = TransactionsInterface;
			updateStore.value = _TransactionsInterface;
			await updateStore.update();
			modal.modalOpen = true;
			await modal.create();
		}
		await bbaLoaderComponent({ open: false, identifier: 'saveTransaction' });
	};

	saveQBOStatus = async (status: string | number, id = '') => {
		// fullPageLoader();
		await bbaLoaderComponent({ open: true, identifier: 'saveQBOStatus' });
		const _TransactionsInterface = get(TransactionsInterface);
		let selectedIDs;
		if (id != '') {
			selectedIDs = [id];
		} else {
			selectedIDs = Array.from(
				_TransactionsInterface.quickBooksCheckedRows.filter((item: any) => item.checked == true),
				(i: any) => i.id
			);
		}
		const response = await fetch.POSTJSONSILENT('SaveQBOStatus', {
			IDs: selectedIDs.join(','),
			accountingStatus: status
		});
		if (response.ok) {
			selectedIDs.forEach((id) => {
				const index = _TransactionsInterface.quickBooksTransactions.findIndex((e: any) => e.id == id);
				if (index > -1) {
					_TransactionsInterface.quickBooksTransactions.splice(index, 1);
					_TransactionsInterface.quickBooksCheckedRows.splice(index, 1);
				}
			});
			updateStore.store = TransactionsInterface;
			updateStore.value = _TransactionsInterface;
			await updateStore.update();
			modal.modalKind = 'success';
			modal.modalTitle = 'Successfully approved!';
			modal.modalOpen = true;
			await modal.create();
		}
		await bbaLoaderComponent({ open: false, identifier: 'saveQBOStatus' });
	};

	closeModal = async () => {
		updateStore.store = TransactionsInterface;
		updateStore.object = 'modal.open';
		updateStore.value = false;
		await updateStore.update();
	};

	cancelTransaction = async (id: number, search = true) => {
		// fullPageLoader();
		const _TransactionDetailsInterface = get(TransactionDetailsInterface);
		const transaction = _TransactionDetailsInterface.transaction;
		const _accountInformation = get(accountInformation);
		let crossCustomer = false;
		if (transaction?.customerID) {
			crossCustomer = transaction.customerID !== _accountInformation.cid ? true : false;
		}
		await bbaLoaderComponent({ open: true, identifier: 'cancelTransaction' });
		const response = await fetch.POSTJSONSILENT('SaveTransaction', {
			ID: id,
			Cancel: true,
			customerID: crossCustomer ? transaction.customerID : undefined
		} as Transactions.SaveTransactionInput);
		let removedSuccessfully = false;
		if (response.ok) {
			removedSuccessfully = true;
			// modal.modalKind = 'success';
			// modal.modalTitle = 'Successfully cancelled!';
			const _TransactionsInterface = get(TransactionsInterface);
			_TransactionsInterface.scheduledTransactions.forEach((item: any) => {
				if (item.ID === id) {
					item.allowCancel = false;
					item.processState = 100;
					item.processStateText = 'Cancelled';
				}
			});
			updateStore.store = TransactionsInterface;
			updateStore.value = _TransactionsInterface;
			await updateStore.update();

			if (search) {
				this.search(2);
			}

			// modal.modalOpen = true;
			// modal.create();
			await recurringModals.hellobar_success({ open: true, type: 'success', title: 'Transaction Cancelled' });
		}
		await bbaLoaderComponent({ open: false, identifier: 'cancelTransaction' });

		return removedSuccessfully;
	};

	checkAllRows = async (checked: boolean) => {
		const _TransactionsInterface = get(TransactionsInterface);
		_TransactionsInterface.quickBooksCheckedRows.forEach((item: any) => {
			item.checked = checked;
		});
		updateStore.store = TransactionsInterface;
		updateStore.value = _TransactionsInterface;
		await updateStore.update();
	};

	getReceipt = async (id: number, groupItems = true) => {
		const dashboardTransactions = new DashboardTransactions();
		await dashboardTransactions.getReceipt(id, groupItems);
	};

	initChangeSlippage = async () => {
		const _TransactionDetailsInterface = get(TransactionDetailsInterface);
		_TransactionDetailsInterface.changeSlippage.open = true;
		_TransactionDetailsInterface.changeSlippage.newSlippage = _TransactionDetailsInterface.transaction.allowedSlippage;
		_TransactionDetailsInterface.changeSlippage.newSlippageMinAmount = _TransactionDetailsInterface.transaction.estimateCoinAmount;
		if (_TransactionDetailsInterface.transaction.allowedSlippage) {
			_TransactionDetailsInterface.changeSlippage.toAmountWithoutSlippage = calculateOriginalNumber(
				_TransactionDetailsInterface.transaction.estimateCoinAmount,
				_TransactionDetailsInterface.transaction.allowedSlippage
			);
		} else {
			_TransactionDetailsInterface.changeSlippage.toAmountWithoutSlippage = _TransactionDetailsInterface.transaction.estimateCoinAmount;
		}

		await storeUpdate(TransactionDetailsInterface, _TransactionDetailsInterface);
	};

	cseTmr;
	changeSlippageCalcEstimate = async ($TransactionDetailsInterface: TransactionDetails) => {
		clearTimeout(this.cseTmr);
		this.cseTmr = setTimeout(async () => {
			const a = $TransactionDetailsInterface.changeSlippage.toAmountWithoutSlippage;
			const pct = $TransactionDetailsInterface.changeSlippage.newSlippage / 100;
			const b = a - a * pct;
			$TransactionDetailsInterface.changeSlippage.newSlippageMinAmount = b;
			await storeUpdate(TransactionDetailsInterface, $TransactionDetailsInterface);
			return b;
		}, 10);
	};

	changeSlippage = async () => {
		const _TransactionDetailsInterface = get(TransactionDetailsInterface);
		const _accountInformation = get(accountInformation);
		let crossCustomer = false;
		if (_TransactionDetailsInterface?.transaction?.customerID) {
			crossCustomer = _TransactionDetailsInterface.transaction.customerID !== _accountInformation.cid ? true : false;
		}
		const response = await fetch.POSTJSON('SaveTransaction', {
			ID: _TransactionDetailsInterface.transaction.id,
			ChangeSlippage: true,
			NewSlippage: _TransactionDetailsInterface.changeSlippage.newSlippage,
			NewSlippageMinAmount: _TransactionDetailsInterface.changeSlippage.newSlippageMinAmount,
			customerID: crossCustomer ? _TransactionDetailsInterface?.transaction?.customerID : undefined
		} as Transactions.SaveTransactionInput);
		if (response.ok) {
			_TransactionDetailsInterface.changeSlippage = new TransactionDetails().changeSlippage;
			await storeUpdate(TransactionDetailsInterface, _TransactionDetailsInterface);
			recurringModals.hellobar_success({ open: true, type: 'success', title: 'Slippage Changed' });
		}
	};
}

export const cancelTransaction = async (id: number, search: boolean = false) => {
	const _Transactions = new Transactions();
	await _Transactions.cancelTransaction(id, search);
	const dashboardTransactions = new DashboardTransactions();
	await dashboardTransactions.dashboardRecentTransactions({ clearCache: true });
	const approvals = new Approvals();
	await approvals.getApprovals(true);
	await MPCSystemInterfaceReset();
	return true;
};

export const cancelMPCSignature = async (transactionID: number, reload: boolean = true) => {
	const approvals = new Approvals();
	const postData = { transactionID: transactionID, approved: false };
	const response = await fetch.POSTJSON('processTransactionSignature', postData, { errorHandler: { customErrorHandler: true } });
	let errorMSG = '';
	if (!response.ok) {
		try {
			let res = await response.json();
			if (Array.isArray(res) && res.length && res[0].ID.toLowerCase() === 'critical') {
				errorMSG = res[0].Value;
				if (errorMSG.toLowerCase().includes('cannot change the status')) {
					await MPCSystemInterfaceReset();
					if (get(route).isDashboard) {
						await getAccounts({ forceRerender: true, cache: true, forceNewCache: true });
						const dashboardTransactions = new DashboardTransactions();
						await dashboardTransactions.dashboardRecentTransactions({ clearCache: true });
					}
					return;
				}
			} else {
				errorMSG = 'An error occurred while cancelling the transaction. Please try again later.';
			}
		} catch (error) {
			errorMSG = 'An error occurred while cancelling the transaction. Please try again later.';
		}
	}
	if (reload) {
		window.location.reload();
	} else {
		if (errorMSG) {
			ErrorModalAdd({
				id: transactionID,
				title: 'Error',
				message: errorMSG,
				trace: 'TX Service - 753',
				critical: false
			});
		}
		await MPCSystemInterfaceReset();
		await approvals.getApprovals(true);
		if (get(route).isDashboard) {
			await getAccounts({ forceRerender: true, cache: true, forceNewCache: true });
			const dashboardTransactions = new DashboardTransactions();
			await dashboardTransactions.dashboardRecentTransactions({ clearCache: true });
		}
	}
};
class TransactionDetails {
	open: boolean = false;
	loading: boolean = true;
	transaction: Transactions.iTransactionView1 = {} as Transactions.iTransactionView1;
	// timestamp: Date = new Date();

	changeSlippage = {
		open: false,
		newSlippage: 0,
		newSlippageMinAmount: 0,
		toAmountWithoutSlippage: 0
	};
}
export const transactionDetailsInit = async (id: number, config: { cache?: boolean; cacheMaxAgeSeconds?: number; approval?: ServerAPI.Transactions.processTransactionSignatureResponse } = {}) => {
	const { cache = true, cacheMaxAgeSeconds = 8, approval } = config;
	await storeUpdate(TransactionDetailsInterface, { open: true, loading: true, transaction: { id: id, customerID: approval?.customerID ?? undefined } });
	const getTransaction = await getTransactionDetails(id, { cache, cacheMaxAgeSeconds, approval });
	if (!getTransaction) {
		await storeUpdate(TransactionDetailsInterface, new TransactionDetails(), { replace: true });
		return;
	}
	const transaction = getTransaction?.transactions[0] ?? ({} as Transactions.iTransactionView1);
	const account = transaction.Account;
	if (account?.id) {
		const _accounts = get(accountsIncludingSub);
		const detailedAccount = _accounts.find((i) => i.id === account.id);
		if (detailedAccount?.coldStorageID) {
			transaction.Account.coldStorageID = detailedAccount.coldStorageID;
			const _MPCSystemInterface = get(MPCSystemInterface);
			const mpcAvailableKeys = _MPCSystemInterface.signature.keysAvailable.map((i) => i.split(/partyKeys-\d+-/)[1]);
			transaction.Account._coldKeyAvailable = mpcAvailableKeys.includes(detailedAccount.coldStorageID) ?? false;
		}
	}

	await storeUpdate(TransactionDetailsInterface, { open: true, transaction: transaction, loading: false });
};
export const TransactionDetailsInterface = writable(new TransactionDetails());
export const TransactionDetailsInterfaceUpdater = writable(0);
