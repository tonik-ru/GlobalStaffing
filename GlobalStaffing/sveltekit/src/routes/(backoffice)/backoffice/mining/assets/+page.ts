import type { PageLoad } from './$types';
import { permissions } from '$lib/services/utilities/permissions';
import { get } from 'svelte/store';
import { RecurringModals } from '$lib/components/modals/recurringModals';
import { exportAssetsModal, AssetsManagementInterface, AssetsManagementInterfaceMethods, AssetsManagement  } from '$lib/components/Backoffice/NFT/MinersDashboard/services';
import { page } from '$app/stores';
import { accounts } from '$lib/services/utilities/stores';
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

export const load = (async ({url}) => {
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
	_AssetsManagementInterface.search.apiParameters.mode = mode as 0 | 1;

	return {
		title: 'Assets Management',
		titleComponent: {
			component: 'ToggleButton',
			values: [{ text: 'Manager', value: 0 }, { text: 'Owner', value: 1 }],
			selectedValue: _AssetsManagementInterface.search.apiParameters.mode,
			callback: titleComponentCallback
		},
		action: [
			{ text: 'Upload CSV', callback: uploadCSVOpen }, 
			{ text: 'Download CSV', callback: () => exportAssetsModal.set(true) }
		],
		contentPadding: 0
	};
}) satisfies PageLoad;
