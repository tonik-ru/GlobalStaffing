import { eApprovalType } from '$services/misc/types';
import { get, writable } from 'svelte/store';
import { Approvals } from '$components/Header/services';
import { storeUpdate } from '$services/utilities/stores';
import { getAccounts } from '$components/Dashboard/services';
import { page } from '$app/stores';
import { RecurringModals } from '$components/modals/recurringModals';
import { MPCBulkInterface, MPCOperationalStepsInterface, MPCSystemInterfaceReset } from '$components/MPC/services';

const _RecurringModals = new RecurringModals();

export class PendingApprovals {
	key = 0;
	pendingApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & { _checked?: boolean })[];
	pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & { _checked?: boolean })[];
	checked_pendingTransactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & { _checked?: boolean })[];

	bulkSigningInProgress = false;

	headers = {
		transactions: [] as iDataGridDynamicHeader[],
		recovery: [] as iDataGridDynamicHeader[],
		others: [] as iDataGridDynamicHeader[]
	};

	filters: Record<string, { text: string; value: string }[]> = {};
	selectedFilters: Record<string, string> = {};

	init = async () => {
		const _approvals = new Approvals();
		const pendingApprovals = await _approvals.getApprovals(true);
		this.pendingApprovals = pendingApprovals;
		this.pendingTransactionApprovals = await this.prepareApprovalItems(pendingApprovals);
		this.headers = this.constructHeaders();
		this.filters = this.collectFilters(this.pendingTransactionApprovals, this.headers.transactions);
		this.key += 1;
		await storeUpdate(pendingApprovalsInterface, this, { replace: true });
	};

	reinit = async () => {
		const _approvals = new Approvals();
		const pendingApprovals = await _approvals.getApprovals(true);
		const _pendingApprovalsInterface = get(pendingApprovalsInterface);
		_pendingApprovalsInterface.pendingApprovals = pendingApprovals;
		_pendingApprovalsInterface.pendingTransactionApprovals = await this.prepareApprovalItems(pendingApprovals);
		_pendingApprovalsInterface.headers = this.constructHeaders();
		_pendingApprovalsInterface.filters = this.collectFilters(_pendingApprovalsInterface.pendingTransactionApprovals, _pendingApprovalsInterface.headers.transactions);
		_pendingApprovalsInterface.key += 1;
		const _itemsOrder = get(itemsOrder);
		const currentState = structuredClone({
			headers: JSON.parse(JSON.stringify(_pendingApprovalsInterface.headers)),
			pendingItems: [..._pendingApprovalsInterface.pendingTransactionApprovals],
			checkedItems: [..._pendingApprovalsInterface.checked_pendingTransactionApprovals],
			pendingItemsOrder: [..._itemsOrder]
		});

		_pendingApprovalsInterface.headers = currentState.headers;
		if (currentState.pendingItemsOrder.length > 0) {
			const idOrderMap = new Map();
			currentState.pendingItemsOrder.forEach((item, index) => {
				idOrderMap.set(item, index);
			});

			_pendingApprovalsInterface.pendingTransactionApprovals.sort((a, b) => {
				const aPos = idOrderMap.has(a.id) ? idOrderMap.get(a.id) : 999999;
				const bPos = idOrderMap.has(b.id) ? idOrderMap.get(b.id) : 999999;
				return aPos - bPos;
			});
		}

		if (currentState.checkedItems.length > 0) {
			const checkedIds = currentState.checkedItems.map((item) => item.id);

			_pendingApprovalsInterface.checked_pendingTransactionApprovals = _pendingApprovalsInterface.pendingTransactionApprovals.filter((item) => checkedIds.includes(item.id));

			const checkedOrderMap = new Map();
			currentState.checkedItems.forEach((item, index) => {
				checkedOrderMap.set(item.id, index);
			});

			_pendingApprovalsInterface.checked_pendingTransactionApprovals.sort((a, b) => {
				const aPos = checkedOrderMap.has(a.id) ? checkedOrderMap.get(a.id) : 999999;
				const bPos = checkedOrderMap.has(b.id) ? checkedOrderMap.get(b.id) : 999999;
				return aPos - bPos;
			});
		}
		await storeUpdate(pendingApprovalsInterface, _pendingApprovalsInterface, { replace: true });

		return { state: _pendingApprovalsInterface };
	};

	approve = async (e: boolean, item: ServerAPI.Transactions.processTransactionSignatureResponse) => {
		const _approvals = new Approvals();
		await _approvals.approve({ approve: e, transactionID: item.transactionID, approveID: item.id, action: item.action, userTriggered: true, approveObject: item });
		await this.reinit();
	};

	approveBulkInit = async () => {
		const _approvals = new Approvals();
		const _pendingApprovalsInterface = get(pendingApprovalsInterface);
		const checkedItems = _pendingApprovalsInterface.checked_pendingTransactionApprovals;
		const itemsRequiringMPC = checkedItems.filter((item) => item.coldWallet);
		const allKeysAvailable = itemsRequiringMPC.every((item) => item._coldKeyAvailable);
		const requiresDifferentMPCKeys = new Set(itemsRequiringMPC.map((i) => i.coldStorageID)).size > 1;
		debugger;
		const requestsByWalletID = itemsRequiringMPC.reduce(
			(acc, item) => {
				acc[item.coldStorageID] = acc[item.coldStorageID] ?? [];
				acc[item.coldStorageID].push(item);
				return acc;
			},
			{} as Record<string, ServerAPI.Transactions.processTransactionSignatureResponse[]>
		);
		if (itemsRequiringMPC.length > 0 && !allKeysAvailable) {
			const _MPCBulkInterface = get(MPCBulkInterface);
			_MPCBulkInterface.signature.transactionID = itemsRequiringMPC[0].transactionID;
			_MPCBulkInterface.signature.signingItem = itemsRequiringMPC.length === 1 ? itemsRequiringMPC[0] : undefined;
			_MPCBulkInterface.signature.importSeekKey = itemsRequiringMPC.length === 1 ? itemsRequiringMPC[0].coldStorageID : '';
			_MPCBulkInterface.signature.signingItems = itemsRequiringMPC;
			_MPCBulkInterface.signature.requiresDifferentMPCKeys = requiresDifferentMPCKeys;
			_MPCBulkInterface.signature.requestsByWalletID = requestsByWalletID;
			_MPCBulkInterface.signature.open = true;
			await storeUpdate(MPCBulkInterface, _MPCBulkInterface, { replace: true });
		} else {
			await this.approveBulk(true);
		}
	};

	approveBulk = async (e: boolean, imported?: { imported: boolean; keyPair: { name: string; key: string; cid?: string } }) => {
		const _approvals = new Approvals();
		const _MPCOperationalStepsInterface = get(MPCOperationalStepsInterface);
		let _pendingApprovalsInterface = get(pendingApprovalsInterface);
		const _MPCBulkInterface = get(MPCBulkInterface);
		const checkedItems = _pendingApprovalsInterface.checked_pendingTransactionApprovals;
		if (e) {
			try {
				for (const [index, item] of checkedItems.entries()) {
					_pendingApprovalsInterface.bulkSigningInProgress = true;
					await storeUpdate(pendingApprovalsInterface, _pendingApprovalsInterface, { replace: true });
					_MPCOperationalStepsInterface.mpcBulkSigningSteps = checkedItems.length;
					_MPCOperationalStepsInterface.mpcBulkSigningActiveStepText = `Signing Transaction ${index + 1} of ${checkedItems.length}`;
					_MPCOperationalStepsInterface.mpcBulkSigningActiveStep++;
					await storeUpdate(MPCOperationalStepsInterface, _MPCOperationalStepsInterface, { replace: true });
					let keyPair = imported?.keyPair;
					let sign = true;
					if (_MPCBulkInterface.signature.requiresDifferentMPCKeys && !item._coldKeyAvailable) {
						keyPair = _MPCBulkInterface.signature.bulkKeys.find((k) => String(k.name.replace(/partyKeys-\d+-/, '')) === item.coldStorageID) ?? undefined;
						sign = keyPair ? true : false;
					} else if (item._coldKeyAvailable) {
						sign = true;
					}
					if (sign) {
						let r = await _approvals.approve({
							approve: e,
							transactionID: item.transactionID,
							approveID: item.id,
							action: item.action,
							userTriggered: true,
							trustDevice: false,
							keyPair: keyPair ?? undefined,
							approveObject: item
						});
					}
				}
				const { state } = await this.reinit();
				_pendingApprovalsInterface = state;
				_pendingApprovalsInterface.bulkSigningInProgress = false;
				await storeUpdate(pendingApprovalsInterface, _pendingApprovalsInterface, { replace: true });
				await MPCSystemInterfaceReset();
			} catch (error) {
				await this.reinit();
				await MPCSystemInterfaceReset();
				throw error;
			}
		} else {
			for (const [index, item] of checkedItems.entries()) {
				await _approvals.approve({ approve: e, transactionID: item.transactionID, approveID: item.id, action: item.action, userTriggered: true, approveObject: item });
			}
			await this.reinit();
		}
	};

	appendFreshApprovals = async (res: ServerAPI.Transactions.processTransactionSignatureResponse[]) => {
		const _pendingApprovalsInterface = get(pendingApprovalsInterface);
		const resIds = res.map((r) => r.transactionID);
		_pendingApprovalsInterface.pendingApprovals = res;
		_pendingApprovalsInterface.pendingTransactionApprovals = _pendingApprovalsInterface.pendingTransactionApprovals.filter((item) => resIds.includes(item.transactionID));
		// also replace pendingtransactionapproval item if id is found but the action key is different
		_pendingApprovalsInterface.pendingTransactionApprovals.forEach((item) => {
			const resItem = res.find((r) => r.transactionID === item.transactionID);
			if (resItem && resItem.action !== item.action) {
				item.action = resItem.action;
			}
		});
		await storeUpdate(
			pendingApprovalsInterface,
			{ pendingApprovals: _pendingApprovalsInterface.pendingApprovals, pendingTransactionApprovals: _pendingApprovalsInterface.pendingTransactionApprovals },
			{ replace: false }
		);
	};

	prepareApprovalItems = async (pendingApprovals: (ServerAPI.Transactions.processTransactionSignatureResponse & { _checked?: boolean })[]) => {
		const transactionApprovals = [] as (ServerAPI.Transactions.processTransactionSignatureResponse & { _checked?: boolean })[];
		for (const approval of pendingApprovals) {
			if (approval.action === eApprovalType.Admin || approval.action === eApprovalType.MPCSign) {
				approval._checked = approval._checked ?? false;
				transactionApprovals.push(approval);
			}
		}
		return transactionApprovals;
	};

	constructHeaders = () => {
		this.headers.transactions = [
			{
				text: 'Date',
				id: 'createDate',
				visible: true,
				dataType: 'datetime',
				pin: false,
				width: 110,
				sortable: true
			},
			{
				text: 'Transaction',
				id: 'transactionID',
				visible: true,
				width: 100,
				pin: false,
				sortable: true
			},
			{
				text: 'Amount',
				id: 'amountFiat',
				visible: true,
				dataType: 'currency',
				sortable: true,
				width: 140
			},
			{
				text: 'From',
				id: 'source',
				visible: true,
				sortable: true,
				width: 190,
				customCellID: 'from'
			},
			{
				text: 'To',
				id: 'destination',
				visible: true,
				sortable: true,
				width: 170
			},
			{
				text: 'Customer',
				id: 'customer',
				visible: true,
				sortable: true,
				width: 130
			},
			{
				text: 'Trigger By',
				id: 'triggerBy',
				visible: true,
				sortable: true,
				width: 120
			},
			// {
			// 	text: 'Details',
			// 	id: 'detail',
			// 	visible: true,
			// 	sortable: true
			// },
			{
				text: 'Classification',
				id: 'classification',
				visible: true,
				sortable: true,
				width: 120
			}
			// {
			// 	text: 'Note',
			// 	id: 'type',
			// 	visible: true,
			// 	sortable: true,
			// 	width: 120
			// }
		];
		return this.headers;
	};

	collectFilters = (items: ServerAPI.Transactions.processTransactionSignatureResponse[], headers: iDataGridDynamicHeader[]) => {
		const skipTypes = ['datetime', 'date', 'currency'];
		const skipIds = ['transactionID', 'id'];
		const filterableHeaders = headers.filter((h) => h.id && !skipTypes.includes(h.dataType ?? '') && !skipIds.includes(String(h.id)));

		const filters: Record<string, { text: string; value: string }[]> = {};
		for (const header of filterableHeaders) {
			if (!header.id) continue;
			const uniqueValues = [...new Set(items.map((item) => item[header.id as keyof typeof item]).filter(Boolean))];
			filters[header.id] = [{ text: 'All', value: '' }, ...uniqueValues.map((v) => ({ text: String(v), value: String(v) }))];
		}
		return filters;
	};

	applyFilters = () => {
		const _pendingApprovalsInterface = get(pendingApprovalsInterface);
		let filtered = [..._pendingApprovalsInterface.pendingTransactionApprovals];
		for (const [key, value] of Object.entries(_pendingApprovalsInterface.selectedFilters)) {
			if (value) {
				filtered = filtered.filter((item) => String(item[key as keyof typeof item]) === value);
			}
		}
		return filtered;
	};
}

export const pendingApprovalsInterface = writable(new PendingApprovals());
export const itemsOrder = writable([]); // should be kept separate to avoid re-rendering the component when the order changes

export const pendingApprovalDetails = async (item: ServerAPI.Transactions.processTransactionSignatureResponse) => {
	const _pendingApprovalDetailsInterface = get(pendingApprovalDetailsInterface);
	_pendingApprovalDetailsInterface.open = true;
	_pendingApprovalDetailsInterface.item = item;
	await storeUpdate(pendingApprovalDetailsInterface, _pendingApprovalDetailsInterface, { replace: true });
};
export class PendingApprovalDetails {
	open = false;
	item: ServerAPI.Transactions.processTransactionSignatureResponse | undefined = undefined;
}
export const pendingApprovalDetailsInterface = writable(new PendingApprovalDetails());
