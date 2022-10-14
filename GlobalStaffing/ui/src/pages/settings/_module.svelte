<script lang="ts">
	import { Tabs } from '../../services/elements';
	import { menus, accountInformation } from '../../services/utilities/stores';
	import { permissions } from '../../services/utilities/permissions';
	import { Settings } from '../../components/Settings/services';
	import { url, goto } from '@roxi/routify';
	import ActivityLoader from '../../components/loaders/ActivityLoader.svelte';
	import { onMount } from 'svelte';
	import { device, isProduction } from '../../services/utilities/general';

	export let context;
	const { node } = context;

	let activeComponent;
	let activePath;
	const coreSettings = new Settings();

	let isMounted = false;
	onMount(async () => {
		await coreSettings.getSettingsData();
		isMounted = true;
	});
	const handleTabNav = () => {
		if (Array.isArray(activePath)) {
			$goto(activePath[0], activePath[1]);
		} else {
			$goto(activePath);
		}
	};
</script>

{#if isMounted}
	<div class="container">
		<div class="row g-1">
			<div class={$device.desktop ? 'col-3' : 'col-12'}>
				<Tabs
					side
					preselect={$device.desktop}
					mobileKind="pages"
					tabs={[
						{ group: 'Account Settings' },
						{ title: 'Personal', name: 'Personal', path: './personal/user', icon: 'user-full', iconSize: 16 },
						{ title: 'Security', name: 'Security', path: './security/approval', icon: 'shield', iconSize: 16 },
						{ title: 'Users Control', name: 'Users', path: './users', icon: 'payees', visibility: Boolean($permissions.users), iconSize: 16 },
						{ title: 'Notifications', path: './notifications', icon: 'commenting-o', iconSize: 16 },
						// {name: 'Gas Account', icon: 'invest', url: '/Billing'},
						{ title: 'Gas Account', name: 'Gas', path: './gas', icon: 'gas', iconSize: 16 },
						{ group: 'Address Book' },
						// { name: 'Recipients', title: 'Recipients', path: './recipients', visibility: Boolean($permissions.recipients), icon: 'payees' },
						{ name: 'Recipients', title: 'Recipients', path: './addressbook', visibility: Boolean($permissions.recipients), icon: 'payees', iconSize: 16 },
						{ name: 'Destinations', title: 'Destinations', path: ['/v0/[any]', { any: 'profiles' }], visibility: Boolean($permissions.pay), icon: 'arrow-point-right', iconSize: 13 },
						// { title: 'Address Book', name: 'AddressBook', icon: 'shield' },
						{ group: 'Accounting' },
						{ name: 'Reports', title: 'Reports', path: '../reports', icon: 'invest', visibility: Boolean($permissions.reports), iconSize: 16 },
						{ title: 'QuickBooks', name: 'Quickbooks', path: './quickbooks/billing', icon: 'table', iconSize: 16 },
						{ group: 'Advanced' },
						{ name: 'Wallets', title: 'Manage Wallets', path: ['/v0/[any]', { any: 'Accounts' }], icon: 'checking', visibility: Boolean($permissions.accounts), iconSize: 16 },
						{ name: 'Wallets New', title: 'Manage Wallets New', path: './accounts', icon: 'checking', visibility: Boolean($permissions.accounts) && !isProduction, iconSize: 16 },
						// { name: 'Wallets', title: 'Manage Wallets', path: './accounts', icon: 'checking', visibility: Boolean($permissions.accounts) },
						{
							title: 'Processing Gateway',
							name: 'Gateway',
							path: './gateway',
							icon: 'cart',
							iconSize: 16,
							visibility: Boolean($accountInformation.isSuperUser),
						},
					]}
					bind:activeComponent
					bind:activePath
					on:select={handleTabNav}>
					<slot options={{ noScroll: true }} />
				</Tabs>
			</div>
			{#if $device.desktop}
				<div class="col-9">
					<slot options={{ noScroll: true }} />
				</div>
			{/if}
		</div>
	</div>
{/if}
