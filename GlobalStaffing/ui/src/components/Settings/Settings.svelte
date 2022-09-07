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
	import { URLParams } from '../../services/utilities/urls';
	import Storage from '../../services/utilities/storage';
	import { menus, accountInformation } from '../../services/utilities/stores';
	import Data from '../../services/utilities/data';
	import { onDestroy, onMount } from 'svelte';
	import { Settings } from './services';

	let tab,
		tab_tablet,
		_URLParams = new URLParams();

	const coreSettings = new Settings(),
		data = new Data(),
		storage = new Storage();

	let activeComponent: any = '',
		mounted = false;

	onMount(async () => {
		await coreSettings.getSettingsData();
		// activeComponent = storage.getCookie('settingsActiveTab') != null ? storage.getCookie('settingsActiveTab') : 'Security';

		let maintab = _URLParams.getParam('mt'),
			subtab = _URLParams.getParam('st');

		if (subtab) {
			if (['access', 'verification', 'devices', 'activity', 'approval', 'history', 'details', 'billing', 'quickbooks', 'activity', 'settings', 'feesettings'].includes(subtab.toLowerCase())) {
				tab = subtab;
			} else {
				tab = 'Access';
			}
		} else {
			tab = 'Access';
		}
		if (!maintab) maintab = 'Security';

		activeComponent = maintab;
		tab_tablet = tab;
		mounted = true;
	});

	// onDestroy(async () => {
	// 	storage.deleteCookie('settingsActiveTab');
	// });

	const setParam = async () => {
		if ($device.tablet) tab = tab_tablet;

		_URLParams.deleteAll();
		_URLParams.set('mt', activeComponent);
		if (!['Notifications', 'Users'].includes(activeComponent)) {
			_URLParams.set('st', tab);
		}
		_URLParams.push();
	};

	$: if (tab && $device.desktop) setParam();

	function adjustTabs() {
		if ($device.desktop) {
			tab = tab_tablet;
		} else if ($device.tablet) {
			tab_tablet = tab;
		}
	}

	// $: {
	// 	if (storage.getCookie('settingsActiveTab') != activeComponent && activeComponent != '') {
	// 		storage.setCookie('settingsActiveTab', activeComponent, 0.5);
	// 	}
	// }

	$: $device, adjustTabs();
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
					{ title: 'Gas Account', name: 'Billing', icon: 'gas' },
					{ group: 'Address Book' },
					{ title: 'Recipients', url: '/recipient', visibility: $menus && $menus['Recipients'] != undefined, icon: 'payees' },
					{ title: 'Destinations', url: '/Profile/Vendor', visibility: $menus && $menus['Pay Bills'] != undefined, icon: 'arrow-point-right' },
					// { title: 'Address Book', name: 'AddressBook', icon: 'shield' },
					{ group: 'Accounting' },
					{ title: 'Reports', url: $menus['Reports'], icon: 'invest', visibility: $menus && $menus['Reports'] != undefined },
					{ title: 'QuickBooks', name: 'QuickBooks', icon: 'table' },
					{ group: 'Advanced' },
					{ title: 'Manage Wallets/Connectors', url: $menus['Accounts'], icon: 'checking', visibility: $menus && $menus['Accounts'] != undefined },
					{
						title: 'Processing Gateway',
						name: 'Gateway',
						icon: 'cart',
						visibility: $accountInformation.isSuperUser,
					},
				]}
				on:select={setParam}
				bind:activeComponent>
				<Boundary onError={console.error}>
					{#if activeComponent == 'Security'}
						<!-- <Security on:select={setParam} bind:activeComponent={tab_tablet} /> -->
					{/if}
					{#if activeComponent == 'CustomerInfo'}
						<CustomerInfo bind:activeComponent={tab_tablet} />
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
						<Billing on:select={setParam} permissions={$menus} bind:activeComponent={tab_tablet} />
					{/if}
					{#if activeComponent == 'QuickBooks'}
						<QuickBooks on:select={setParam} bind:activeComponent={tab_tablet} />
					{/if}
					{#if activeComponent == 'Gateway'}
						<Gateway on:select={setParam} bind:activeComponent={tab_tablet} />
					{/if}
				</Boundary>
			</Tabs>
		</div>
		{#if $device.desktop}
			<div class="col-9">
				<Boundary onError={console.error}>
					{#if activeComponent == 'Security'}
						<!-- <Security on:select={setParam} bind:activeComponent={tab} /> -->
					{/if}
					{#if activeComponent == 'CustomerInfo'}
						<CustomerInfo on:select={setParam} bind:activeComponent={tab} />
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
