<script lang="ts">
	import { page } from '$app/stores';
	import type { LayoutData } from './$types';
	import { device } from '$lib/services/utilities/general';
	import Tabs from '$lib/components/elements/Tabs.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import { accountInformation } from '$lib/services/utilities/stores';
	import Header from '$lib/components/Header/Header.svelte';
	import { goto } from '$app/navigation';
	// import SettingsContentShell from '$lib/layouts/SettingsContentShell.svelte';
	import BackofficeContentShell from '$lib/layouts/BackofficeContentShell.svelte';
	import { eTestingLevel } from '$lib/services/misc/types';

	export let data: LayoutData;
	let activePath: string;

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

{#if $permissions.isLoggedIn}
	<Header wide={true} />

	<div class="container-fluid p-0 flex-1 d-flex flex-column bt-1">
		<div class="d-flex flex-row flex-1 {$device.desktop ? '' : ''}">
			<div class="{$device.desktop ? 'br-1' : 'w100'} " style={$device.desktop ? 'width:250px; min-width:250px' : ''}>
				<Tabs
					side
					minimal
					wideLayout
					preselect={$device.desktop}
					mobileKind="pages"
					tabs={[
						{
							group: {
								name: 'Accounting',
								// visibility: $permissions.backoffice_accounting,
								tabs: [
									{
										title: 'Reports',
										route: '/backoffice/reports',
										routeName: 'reports',
										icon: 'shield',
										iconSize: 14,
										visibility: $permissions.reports
									}
								]
							}
						},
						{
							group: {
								name: 'Compliance',
								visibility: $permissions.backoffice_compliance,
								tabs: [
									{ title: 'Users', route: '/backoffice/users', routeName: 'users', icon: 'shield', iconSize: 16 }
									// { title: 'Flagged Accounts', route: '/backoffice/transactions', routeName: 'transactions', icon: 'shield', iconSize: 16 }
								]
							}
						},
						{
							group: {
								name: 'Mining Management',
								visibility: $permissions.backoffice_mining,
								tabs: [
									{
										title: 'Mining Dashboard',
										route: '/backoffice/mining',
										routeName: 'mining',
										icon: 'shield',
										iconSize: 14
									},
									{
										title: 'Workers',
										route: '/backoffice/mining/workers',
										routeName: 'workers',
										icon: 'shield',
										iconSize: 14
									},
									{
										title: 'Workers v2',
										route: '/backoffice/mining/workers2',
										visibility: $permissions.testingLevel === eTestingLevel.Alpha,
										routeName: 'workers2',
										icon: 'shield',
										iconSize: 14
									},
									{
										title: 'Assets Management',
										route: '/backoffice/mining/assets',
										routeName: 'assets',
										icon: 'shield',
										iconSize: 14
									},
									{ title: 'Credits', route: '/backoffice/mining/credits', routeName: 'credits', icon: 'shield', iconSize: 14 }
								]
							}
						},
						{
							group: {
								name: 'Superuser',
								visibility: $permissions.backoffice_superuser || $accountInformation.uid === 14 || $accountInformation.uid === 15 || $accountInformation.uid === 37,
								tabs: [
									{ title: 'New Customer', route: '/backoffice/newcustomer', routeName: 'newcustomer', icon: 'shield', iconSize: 14 },
									{ title: 'RSA Generate', route: '/backoffice/rsa', routeName: 'rsa', icon: 'shield', iconSize: 14 }
									// { title: 'Flagged Accounts', route: '/backoffice/transactions', routeName: 'transactions', icon: 'shield', iconSize: 16 }
								]
							}
						},
						{
							group: {
								name: 'Tester',
								visibility: $permissions.testingLevel === eTestingLevel.Alpha,
								tabs: [
									{
										title: 'Playground',
										route: '/backoffice/playground',
										routeName: 'playground',
										icon: 'shield',
										iconSize: 14
									}
								]
							}
						}
					]}
					bind:activePath
					on:select={handleTabNav}
					noAccessRedirect="/noaccess"
				>
					<BackofficeContentShell titleComponent={$page.data.titleComponent} bind:title={$page.data.title} tabs={$page.data.tabs} action={$page.data.action}>
						<slot />
					</BackofficeContentShell>
				</Tabs>
			</div>
			{#if $device.desktop}
				<BackofficeContentShell
					bind:title={$page.data.title}
					titleComponent={$page.data.titleComponent}
					style="width:calc(100% - 250px)"
					action={$page.data.action}
					contentPadding={$page.data.contentPadding ?? 3}
				>
					<slot />
				</BackofficeContentShell>
			{/if}
		</div>
	</div>
{/if}
