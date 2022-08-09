<script lang="ts">
	import { Tabs, Boundary } from '../../services/elements';
	import Notification from './Notification.svelte';
	import Security from './Security.svelte';
	import CustomerInfo from './CustomerInfo.svelte';
	import QuickBooks from './QuickBooks.svelte';
	import Users from './Users.svelte';
	import Billing from './Billing.svelte';
	import Gateway from './Gateway.svelte';
	import AddressBook from './AddressBook.svelte';
	import { device } from '../../services/utilities/general';
	import Storage from '../../services/utilities/storage';
	import { menus } from '../../services/utilities/stores';
	import Data from '../../services/utilities/data';
	import { onDestroy, onMount } from 'svelte';
	import { Settings } from './services';
	import { accountInformation } from '../../services/utilities/stores';
	import { URLParams } from '../../services/utilities/general';

	let tab,
		_URLParams = new URLParams();

	const coreSettings = new Settings(),
		data = new Data(),
		storage = new Storage();

	let activeComponent: any = '',
		subDesktopActiveComponent = '',
		subNonDesktopActiveComponent = '',
		mounted = false;

	onMount(async () => {
		await coreSettings.getSettingsData();
		activeComponent = storage.getCookie('settingsActiveTab') != null ? storage.getCookie('settingsActiveTab') : 'Security';

		let param = _URLParams.getParam('st');
		if (param) {
			if (['access', 'verification', 'devices', 'activity', 'approval', 'history', 'details', 'billing', 'quickbooks', 'activity', 'settings', 'fee settings'].includes(param.toLowerCase())) {
				tab = param;
			} else {
				tab = 'Access';
			}
		} else {
			tab = 'Access';
		}
		mounted = true;
	});

	onDestroy(async () => {
		storage.deleteCookie('settingsActiveTab');
	});

	const setParam = async () => {
		_URLParams.deleteAll();
		_URLParams.set('st', tab);
		_URLParams.push();
	};

	$: if (tab) setParam();

	// function adjustTabs() {
	// 	if (
	// 		$device.desktop &&
	// 		((activeComponent == 'Security' && subNonDesktopActiveComponent && subNonDesktopActiveComponent != 'Access') ||
	// 			(activeComponent == 'CustomerInfo' && subNonDesktopActiveComponent && subNonDesktopActiveComponent != 'CustomerSettings') ||
	// 			(activeComponent == 'Billing' && subNonDesktopActiveComponent && subNonDesktopActiveComponent != 'History') ||
	// 			(activeComponent == 'QuickBooks' && subNonDesktopActiveComponent && subNonDesktopActiveComponent != 'Billing') ||
	// 			(activeComponent == 'Gateway' && subNonDesktopActiveComponent && subNonDesktopActiveComponent != 'Activity'))
	// 	) {
	// 		subDesktopActiveComponent = subNonDesktopActiveComponent;
	// 	}
	// 	if (
	// 		$device.tablet &&
	// 		((activeComponent == 'Security' && subDesktopActiveComponent && subDesktopActiveComponent != 'Access') ||
	// 			(activeComponent == 'CustomerInfo' && subDesktopActiveComponent && subDesktopActiveComponent != 'CustomerSettings') ||
	// 			(activeComponent == 'Billing' && subDesktopActiveComponent && subDesktopActiveComponent != 'History') ||
	// 			(activeComponent == 'QuickBooks' && subDesktopActiveComponent && subDesktopActiveComponent != 'Billing') ||
	// 			(activeComponent == 'Gateway' && subDesktopActiveComponent && subDesktopActiveComponent != 'Activity'))
	// 	) {
	// 		subNonDesktopActiveComponent = subDesktopActiveComponent;
	// 	}
	// }

	$: {
		if (storage.getCookie('settingsActiveTab') != activeComponent && activeComponent != '') {
			storage.setCookie('settingsActiveTab', activeComponent, 0.5);
		}
	}

	// $: $device, adjustTabs();
</script>

<div class="row g-1">
	{#if mounted}
		<div class={$device.desktop ? 'col-3' : ''}>
			<Tabs
				side
				mobileTabStyle="accordion"
				tabs={[
					{ group: 'Account Settings' },
					{ title: 'Security', name: 'Security', icon: 'shield' },
					// {name: 'Users', icon: 'payees', url: '/Users'},
					//   {title: 'Customer Information', name: 'CustomerInfo', icon: 'customer', visibility: $accountInformation.isSuperUser },
					{ title: 'Users', name: 'Users', icon: 'payees', visibility: $menus && $menus['Users'] != undefined },
					{ title: 'Notifications', name: 'Notifications', icon: 'commenting-o' },
					// {name: 'Gas Account', icon: 'invest', url: '/Billing'},
					{ title: 'Gas Account', name: 'Billing', icon: 'invest' },
					{ group: 'Address Book' },
					{ title: 'Recipients', url: '/recipient', visibility: $menus && $menus['Recipients'] != undefined, icon: 'payees' },
					{ title: 'Destinations', url: '/Profile/Vendor', visibility: $menus && $menus['Pay Bills'] != undefined, icon: 'arrow-point-right' },
					// { title: 'Address Book', name: 'AddressBook', icon: 'shield' },
					{ group: 'Accounting' },
					{ title: 'QuickBooks', name: 'QuickBooks', icon: 'table' },
					{ group: 'Advanced' },
					{
						title: 'Processing Gateway',
						name: 'Gateway',
						icon: 'cart',
						visibility: $accountInformation.isSuperUser,
					},
				]}
				bind:activeComponent>
				<Boundary onError={console.error}>
					{#if activeComponent == 'Security'}
						<Security bind:activeComponent={subNonDesktopActiveComponent} />
					{/if}
					{#if activeComponent == 'CustomerInfo'}
						<CustomerInfo bind:activeComponent={subNonDesktopActiveComponent} />
					{/if}
					{#if activeComponent == 'Users'}
						<Users />
					{/if}

					{#if activeComponent == 'Notifications'}
						<Notification />
					{/if}

					{#if activeComponent == 'AddressBook'}
						<AddressBook />
					{/if}

					{#if activeComponent == 'Billing'}
						<Billing permissions={$menus} bind:activeComponent={subNonDesktopActiveComponent} />
					{/if}
					{#if activeComponent == 'QuickBooks'}
						<QuickBooks bind:activeComponent={subNonDesktopActiveComponent} />
					{/if}
					{#if activeComponent == 'Gateway'}
						<Gateway bind:activeComponent={subNonDesktopActiveComponent} />
					{/if}
				</Boundary>
			</Tabs>
		</div>
		{#if $device.desktop}
			<div class="col-9">
				<Boundary onError={console.error}>
					{#if activeComponent == 'Security'}
						<Security on:select={setParam} bind:activeComponent={tab} />
					{/if}
					{#if activeComponent == 'CustomerInfo'}
						<CustomerInfo bind:activeComponent={tab} />
					{/if}
					{#if activeComponent == 'Users'}
						<Users />
					{/if}

					{#if activeComponent == 'Notifications'}
						<Notification />
					{/if}

					{#if activeComponent == 'AddressBook'}
						<AddressBook />
					{/if}

					{#if activeComponent == 'Billing'}
						<Billing on:select={setParam} permissions={$menus} bind:activeComponent={tab} />
					{/if}
					{#if activeComponent == 'QuickBooks'}
						<QuickBooks on:select={setParam} bind:activeComponent={tab} />
					{/if}
					{#if activeComponent == 'Gateway'}
						<Gateway on:select={setParam} bind:activeComponent={tab} />
					{/if}
				</Boundary>
			</div>
		{/if}
	{/if}
</div>
