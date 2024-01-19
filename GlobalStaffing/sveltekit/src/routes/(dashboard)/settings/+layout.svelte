<script lang="ts">
	import { page } from '$app/stores';
	import { Tabs, Button } from '$lib/services/elements';
	import { accountInformation } from '$lib/services/utilities/stores';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Settings } from '$lib/components/Settings/services';
	import ActivityLoader from '$lib/components/loaders/ActivityLoader.svelte';
	import { onMount } from 'svelte';
	import { device, isProduction } from '$lib/services/utilities/general';
	import { version } from '$app/environment';
	import { goto } from '$app/navigation';
	import { externalUpdatePWA, getReg } from '../../../ReloadPrompt.svelte';
	import Storage from '$lib/services/utilities/storage';

	import type { LayoutData } from './$types';
	import SvgIcon from '$lib/components/elements/SvgIcon.svelte';
	import SettingsContentShell from '$lib/layouts/SettingsContentShell.svelte';

	export let data: LayoutData;

	let activeComponent: any;
	let activePath: string;
	let isMounted = false;
	let checkedForUpdate = false;
	$: isLatestApp = false;
	const storage = new Storage();

	const coreSettings = new Settings();

	onMount(async () => {
		await coreSettings.getSettingsData();

		const appV = storage.getCookie('appV');
		let _registration: ServiceWorkerRegistration = {} as ServiceWorkerRegistration;
		if ('serviceWorker' in navigator) {
			_registration = await getReg();
		}

		if (appV === version) {
			if (_registration && _registration.waiting) {
				checkedForUpdate = false;
				isLatestApp = false;
			} else {
				checkedForUpdate = true;
				isLatestApp = true;
			}
		}

		isMounted = true;
	});
	const handleTabNav = () => {
		goto(activePath);
	};

	const handleUpdate = async () => {
		checkedForUpdate = true;
		isLatestApp = await externalUpdatePWA();
	};
</script>

{#if isMounted}
	<div class="container">
		<div class="row g-1">
			<div class={$device.desktop ? 'col-3' : 'col-12'}>
				<Tabs
					side
					minimal
					preselect={$device.desktop}
					mobileKind="pages"
					tabs={[
						{
							group: {
								name: 'Account Settings',
								tabs: [
									{ title: 'Personal', name: 'Personal', route: '/settings/personal/user', routeName: 'user', icon: 'user-full', iconSize: 16 },
									{ title: 'Security', name: 'Security', route: '/settings/security/access', routeName: 'access', icon: 'shield', iconSize: 16 },
									{ title: 'Users Control', name: 'Users', route: '/settings/users', routeName: 'users', icon: 'payees', visibility: Boolean($permissions.users), iconSize: 16 },
									{ title: 'Notifications', route: '/settings/notifications', routeName: 'notifications', icon: 'commenting-o', iconSize: 16 },
									{ title: 'Gas Account', name: 'Gas', route: '/settings/gas', routeName: 'gas', icon: 'gas', iconSize: 16 },
									{
										title: 'Billing Information',
										route: '/settings/billing',
										routeName: 'billing',
										icon: 'shield',
										iconSize: 16
									},
									{
										title: 'Quickbooks',
										route: '/settings/quickbooks',
										routeName: 'quickbooks',
										icon: 'shield',
										iconSize: 16
									}
								]
							}
						},
						{
							group: {
								name: 'Address Book',
								tabs: [
									{ title: 'Recipients', route: '/settings/recipients', routeName: 'recipients', visibility: Boolean($permissions.recipients), icon: 'payees', iconSize: 16 },
									{ title: 'Customers', route: '/settings/customers', routeName: 'customers', visibility: Boolean($permissions.recipients), icon: 'payees', iconSize: 16 }
									// {
									// 	name: 'Vendor Profiles',
									// 	title: 'Vendor Profiles',
									// 	path: ['/v0/[any]', { any: 'vendor' }],
									// 	visibility: Boolean($permissions.pay),
									// 	icon: 'arrow-point-right',
									// 	iconSize: 13
									// },
									// {
									// 	name: 'Banks Profiles',
									// 	title: 'Banks Profiles',
									// 	path: ['/v0/[any]', { any: 'bank' }],
									// 	visibility: Boolean($permissions.pay),
									// 	icon: 'arrow-point-right',
									// 	iconSize: 13
									// },
									// {
									// 	name: 'Wires Profiles',
									// 	title: 'Wires Profiles',
									// 	path: ['/v0/[any]', { any: 'wire' }],
									// 	visibility: Boolean($permissions.pay),
									// 	icon: 'arrow-point-right',
									// 	iconSize: 13
									// }
								]
							}
						},

						// {
						// 	group: {
						// 		name: 'Accounting',
						// 		tabs: [
						// 			{ name: 'Reports', title: 'Reports', route: '/reports', routeName: 'reports', icon: 'invest', visibility: Boolean($permissions.reports), iconSize: 16 },
						// 			{ title: 'Quickbooks', name: 'Quickbooks', route: '/settings/quickbooks', routeName: 'quickbooks', icon: 'table', iconSize: 16 }
						// 		]
						// 	}
						// },
						{
							group: {
								name: 'Advanced',
								tabs: [
									{
										name: 'Wallets',
										title: 'Manage Wallets & Apps',
										route: '/settings/accounts',
										routeName: 'accounts',
										icon: 'checking',
										visibility: Boolean($permissions.accounts),
										iconSize: 16
									},
									{
										name: 'Auto Transfer Rules',
										title: 'Auto Transfer Rules',
										route: '/settings/transferrules',
										routeName: 'transferrules',
										icon: 'split',
										visibility: Boolean($permissions.accounts),
										iconSize: 16
									},
									{
										title: 'Processing Gateway',
										name: 'Gateway',
										route: '/settings/gateway',
										routeName: 'gateway',
										icon: 'cart',
										iconSize: 16,
										visibility: Boolean($accountInformation.isSuperUser)
									}
								]
							}
						}
					]}
					bind:activeComponent
					bind:activePath
					on:select={handleTabNav}
				>
					<slot />
				</Tabs>

				<div class="d-flex flex-column mt-4 mb-5" style="padding-right: 25px">
					<span class="t-6 fs90 text-muted mb-2 mt-1">About Application</span>
					<div class="d-flex flex-column ai-s gap-1">
						<span class="fs85">Version: {version}</span>
						{#if !checkedForUpdate}
							<Button text="Check For Updates" className="fs80 lh-1 py-1" size="xs" kind="default" onClick={handleUpdate} />
						{:else if isLatestApp}
							<span class="mt-1">
								<SvgIcon icon="check-black" className="text-success" size={16} text="Latest version installed" />
							</span>
						{:else}
							<span class="mt-1">
								<SvgIcon icon="nopack/animated-fixed-loader" className="text-success" size={18} text="Updating" />
							</span>
						{/if}
					</div>
				</div>
			</div>
			{#if $device.desktop}
				<div class="col-9">
					<SettingsContentShell bind:title={$page.data.title} tabs={$page.data.tabs} action={$page.data.action}>
						<slot />
					</SettingsContentShell>
				</div>
			{/if}
		</div>
	</div>
{/if}
