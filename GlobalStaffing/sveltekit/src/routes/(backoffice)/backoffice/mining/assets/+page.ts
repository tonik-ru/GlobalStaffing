import type { PageLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { exportAssetsModal, AssetsManagementInterface, AssetsManagementInterfaceMethods, AssetsManagement  } from '$lib/components/Backoffice/NFT/MinersDashboard/services';
import { page } from '$app/stores';
import { accounts, accountInformation } from '$lib/services/utilities/stores';
import { getAccounts } from '$lib/components/Dashboard/services';

const _RecurringModals = new RecurringModals();

const uploadCSVOpen = () => {
	const _permissions = get(permissions);
	if (_permissions.NFTEdit) {
		let filebox = document.getElementById('w_csvFilelbl');
		if (filebox) {
			filebox.click();
		}
	} else {
		_RecurringModals.noPermissions();
	}
};

const titleComponentCallback = (value: 0 | 1) => {
	const assetsManagement = new AssetsManagement();
	const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
	_AssetsManagementInterface.search.apiParameters.mode = value;
	AssetsManagementInterface.set(_AssetsManagementInterface);
	
	assetsManagement.loadAssets();
};

export const load = (async ({url, parent}) => {
	await parent();
	
	// Double-check accountInformation is available
	let _accountInfo = get(accountInformation);
	while (_accountInfo === undefined) {
		await new Promise(resolve => setTimeout(resolve, 100));
		_accountInfo = get(accountInformation);
	}

	const _AssetsManagementInterface = get(AssetsManagementInterface) as AssetsManagementInterfaceMethods;
	let _accounts = get(accounts);
	if (!_accounts.length) {
		_accounts = await getAccounts({ cache: true });
	}
	const _nftAccount = _accounts.find((account) => account.nftStore);
	const urlParameters = url.searchParams;
	let mode = Number(urlParameters.get('mode')) ?? 0;
	if (_nftAccount) {
		mode = 1;
	}
	const assetsManagement = new AssetsManagement();
	const availableNftView = await assetsManagement.availableNftView();
	let allowToggle = false;
	if (availableNftView.ownerView && availableNftView.managerView) {
		allowToggle = true;
	} else {
		mode = availableNftView.ownerView ? 1 : 0;
	}
	console.log('%csrc\routes\(backoffice)\backoffice\mining\assets\+page.ts:48 availableNftView', 'color: #007acc;', availableNftView);

	_AssetsManagementInterface.search.apiParameters.mode = mode as 0 | 1;

	return {
		title: 'Assets Management',
		titleComponent: allowToggle ? {
			component: 'ToggleButton',
			values: [{ text: 'Manager', value: 0 }, { text: 'Owner', value: 1 }],
			selectedValue: _AssetsManagementInterface.search.apiParameters.mode,
			callback: titleComponentCallback
		} : undefined,
		action: [
			{ text: 'Upload CSV', callback: uploadCSVOpen }, 
			{ text: 'Download CSV', callback: () => exportAssetsModal.set(true) }
		],
		contentPadding: 0
	};
}) satisfies PageLoad;
