<script lang="ts">
	import { Tabs, Button } from '../../services/elements';
	import { menus, accountInformation } from '../../services/utilities/stores';
	import { permissions } from '../../services/utilities/permissions';
	import { Settings } from '../../components/Settings/services';
	import { url, goto } from '@roxi/routify';
	import ActivityLoader from '../../components/loaders/ActivityLoader.svelte';
	import { onMount } from 'svelte';
	import { device, isProduction } from '../../services/utilities/general';
	import { version } from '../../../package.json';
	import { registeredSWR, updateSW } from '../../ReloadPrompt.svelte';

	export let context;
	const { node } = context;

	let activeComponent: any;
	let activePath: string;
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

	const handleUpdate = async () => {
		if (registeredSWR) {
			await registeredSWR.update();
			if (updateSW) {
				await updateSW(true);
			}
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
						{
							group: {
								name: 'Account Settings',
								tabs: [
									{ title: 'Personal', name: 'Personal', path: './personal/user', icon: 'user-full', iconSize: 16 },
									{ title: 'Security', name: 'Security', path: './security/approval', icon: 'shield', iconSize: 16 },
									{ title: 'Users Control', name: 'Users', path: './users', icon: 'payees', visibility: Boolean($permissions.users), iconSize: 16 },
									{ title: 'Notifications', path: './notifications', icon: 'commenting-o', iconSize: 16 },
									{ title: 'Gas Account', name: 'Gas', path: './gas', icon: 'gas', iconSize: 16 },
								],
							},
						},
						{
							group: {
								name: 'Address Book',
								tabs: [
									{ name: 'Recipients', title: 'Recipients', path: './addressbook', visibility: Boolean($permissions.recipients), icon: 'payees', iconSize: 16 },
									{
										name: 'Vendor Profiles',
										title: 'Vendor Profiles',
										path: ['/v0/[any]', { any: 'vendor' }],
										visibility: Boolean($permissions.pay),
										icon: 'arrow-point-right',
										iconSize: 13,
									},
									{
										name: 'Banks Profiles',
										title: 'Banks Profiles',
										path: ['/v0/[any]', { any: 'bank' }],
										visibility: Boolean($permissions.pay),
										icon: 'arrow-point-right',
										iconSize: 13,
									},
									{
										name: 'Wires Profiles',
										title: 'Wires Profiles',
										path: ['/v0/[any]', { any: 'wire' }],
										visibility: Boolean($permissions.pay),
										icon: 'arrow-point-right',
										iconSize: 13,
									},
								],
							},
						},

						{
							group: {
								name: 'Accounting',
								tabs: [
									{ name: 'Reports', title: 'Reports', path: '../reports', icon: 'invest', visibility: Boolean($permissions.reports), iconSize: 16 },
									{ title: 'QuickBooks', name: 'Quickbooks', path: './quickbooks/billing', icon: 'table', iconSize: 16 },
								],
							},
						},
						{
							group: {
								name: 'Advanced',
								tabs: [
									{ name: 'Wallets', title: 'Manage Wallets', path: ['/v0/[any]', { any: 'Accounts' }], icon: 'checking', visibility: Boolean($permissions.accounts), iconSize: 16 },
									{
										name: 'Wallets New',
										title: 'Manage Wallets New',
										path: './accounts',
										icon: 'checking',
										visibility: Boolean($permissions.accounts) && !isProduction,
										iconSize: 16,
									},
									{
										title: 'Processing Gateway',
										name: 'Gateway',
										path: './gateway',
										icon: 'cart',
										iconSize: 16,
										visibility: Boolean($accountInformation.isSuperUser),
									},
								],
							},
						},
					]}
					bind:activeComponent
					bind:activePath
					on:select={handleTabNav}
				>
					<slot />
				</Tabs>

				<div class="d-flex flex-column mt-3 mb-5" style="padding-right: 25px">
					<span class="t-6 fs90 text-muted mb-2">About Application</span>
					<div class="d-flex flex-column ai-s gap-1">
						<span class="fs85">Version: {version}</span>
						<Button text="Check For Updates" className="fs80 lh-1 py-1" size="xs" kind="default" onClick={handleUpdate} />
					</div>
				</div>
			</div>
			{#if $device.desktop}
				<div class="col-9">
					<slot />
				</div>
			{/if}
		</div>
	</div>
{/if}
