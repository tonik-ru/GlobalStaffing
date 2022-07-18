<script lang="ts">
	import { Tabs, Boundary } from '../../services/elements';
	import Notification from './Notification.svelte';
	import Security from './Security.svelte';
	import CustomerInfo from './CustomerInfo.svelte';
	import QuickBooks from './QuickBooks.svelte';
	import Users from './Users.svelte';
	import Billing from './Billing.svelte';
	import Gateway from './Gateway.svelte';
	import { device } from '../../services/utilities/general';
	import Storage from '../../services/utilities/storage';
	import { menus } from '../../services/utilities/stores';
	import Data from '../../services/utilities/data';
	import { onDestroy, onMount } from 'svelte';
	import { Settings } from './services';
	import { accountInformation } from '../../services/utilities/stores';

	const coreSettings = new Settings();
	const data = new Data();
	const storage = new Storage();

	let activeComponent = '';
	let mounted = false;

	onMount(async () => {
		await coreSettings.getSettingsData();
		activeComponent = storage.getCookie('settingsActiveTab') != null ? storage.getCookie('settingsActiveTab') : 'Security';
		mounted = true;
	});

	onDestroy(async () => {
		storage.deleteCookie('settingsActiveTab');
	});

	$: {
		if (storage.getCookie('settingsActiveTab') != activeComponent && activeComponent != '') {
			storage.setCookie('settingsActiveTab', activeComponent, 0.5);
		}
	}
</script>

<div class="row g-1">
	{#if mounted}
		<div class={$device.desktop ? 'col-3' : ''}>
			<Tabs
				side
				mobileTabStyle="accordion"
				tabs={[
					{ title: 'Security', name: 'Security', icon: 'shield' },
					// {name: 'Users', icon: 'payees', url: '/Users'},
					//   {title: 'Customer Information', name: 'CustomerInfo', icon: 'customer', visibility: $accountInformation.isSuperUser },
					{ title: 'Users', name: 'Users', icon: 'payees', visibility: $menus && $menus['Users'] != undefined },
					{ title: 'Notifications', name: 'Notifications', icon: 'commenting-o' },
					// {name: 'Gas Account', icon: 'invest', url: '/Billing'},
					{ title: 'Gas Account', name: 'Billing', icon: 'invest' },
					{ title: 'QuickBooks', name: 'QuickBooks', icon: 'table' },
					{
						title: 'Processing Gateway',
						name: 'Gateway',
						icon: 'cart',
						visibility: $accountInformation.isSuperUser,
					},
				]}
				bind:activeComponent>
				<Boundary onError={console.error}>
					<div class={activeComponent == 'Security' ? '' : 'dn'}>
						<Security />
					</div>
					<div class={activeComponent == 'CustomerInfo' ? '' : 'dn'}>
						<CustomerInfo />
					</div>
					<div class={activeComponent == 'Users' ? '' : 'dn'}>
						<Users />
					</div>
					<div class={activeComponent == 'Notifications' ? '' : 'dn'}>
						<Notification />
					</div>
					<div class={activeComponent == 'Billing' ? '' : 'dn'}>
						<Billing permissions={$menus} />
					</div>
					<div class={activeComponent == 'QuickBooks' ? '' : 'dn'}>
						<QuickBooks />
					</div>
					<div class={activeComponent == 'Gateway' ? '' : 'dn'}>
						<Gateway />
					</div>
				</Boundary>
			</Tabs>
		</div>
		{#if $device.desktop}
			<Boundary onError={console.error}>
				<div class="col-9">
					{#if activeComponent == 'Security'}
						<Security />
					{/if}
					{#if activeComponent == 'CustomerInfo'}
						<CustomerInfo />
					{/if}
					{#if activeComponent == 'Users'}
						<Users />
					{/if}

					{#if activeComponent == 'Notifications'}
						<Notification />
					{/if}
					{#if activeComponent == 'Billing'}
						<Billing permissions={$menus} />
					{/if}
					{#if activeComponent == 'QuickBooks'}
						<QuickBooks />
					{/if}
					{#if activeComponent == 'Gateway'}
						<Gateway />
					{/if}
				</div>
			</Boundary>
		{/if}
	{/if}
</div>
