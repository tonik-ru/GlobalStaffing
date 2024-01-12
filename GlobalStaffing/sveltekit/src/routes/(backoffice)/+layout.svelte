<script lang="ts">
	import { page } from '$app/stores';
	import type { LayoutData } from './$types';
	import { device } from '$lib/services/utilities/general';
	import Tabs from '$lib/components/elements/Tabs.svelte';
	import { permissions } from '$lib/services/utilities/permissions';
	import Header from '$lib/components/Header/Header.svelte';
	import { goto } from '$app/navigation';

	export let data: LayoutData;
	let activePath: string;

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

{#if $permissions.isLoggedIn}
	<Header wide={true} />

	<div class="container-fluid p-0 flex-1 d-flex flex-column">
		<div class="d-flex flex-row flex-1 {$device.desktop ? 'pe-3' : ''}">
			<div class="{$device.desktop ? '' : 'w100'} " style={$device.desktop ? 'width:250px; min-width:250px' : ''}>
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
										iconSize: 16,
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
										iconSize: 16
									},
									{
										title: 'Workers',
										route: '/backoffice/mining/workers',
										routeName: 'workers',
										icon: 'shield',
										iconSize: 16
									},
									{ title: 'Credits', route: '/backoffice/mining/credits', routeName: 'credits', icon: 'shield', iconSize: 16 }
								]
							}
						},
						{
							group: {
								name: 'Superuser',
								visibility: $permissions.backoffice_superuser,
								tabs: [
									{ title: 'New Customer', route: '/backoffice/newcustomer', routeName: 'newcustomer', icon: 'shield', iconSize: 16 }
									// { title: 'Flagged Accounts', route: '/backoffice/transactions', routeName: 'transactions', icon: 'shield', iconSize: 16 }
								]
							}
						}
					]}
					bind:activePath
					on:select={handleTabNav}
					noAccessRedirect="/noaccess"
				>
					<slot />
				</Tabs>
			</div>
			{#if $device.desktop}
				<div class="flex-1 {$device.desktop ? 'bg-white shadow-ticket b-r mt-3' : ''}" style="width:calc(100% - 250px)">
					<div class="d-flex fs110 t-6 p-4 bb-1">{$page.data.title}</div>
					<div class="{$page.data.headingAbsolutePosition ? 'mt-3' : ''} p-4">
						<slot />
					</div>
				</div>
			{/if}
		</div>
	</div>
{/if}
