<script lang="ts">
	import { Tabs, Boundary } from '../../services/elements';
	import { menus, accountInformation } from '../../services/utilities/stores';
	import { permissions } from '../../services/utilities/permissions';
	import { Settings } from '../../components/Settings/services';
	import { url, goto } from '@roxi/routify';
	import ActivityLoader from '../../components/loaders/ActivityLoader.svelte';
	import { onMount } from 'svelte';
	import { RecurringModals } from '../../components/modals/recurringModals';
	import Header from '../../components/Header/Header.svelte';
	import { device, isProduction } from '../../services/utilities/general';

	export let context;
	const { node } = context;

	let activeComponent;
	let activePath;
	let isMounted = false;
	let _RecurringModals = new RecurringModals();
	onMount(async () => {
		if (!$permissions.clients) {
			isMounted = false;
			_RecurringModals.noPermissions('Backoffice');
			$goto('/');
			return;
		}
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
	<div class="container-fluid p-0 flex-1 d-flex flex-column">
		<div class="d-flex flex-row flex-1">
			<div class={$device.desktop ? '' : 'w100'} style={$device.desktop ? 'width:250px;background:#09162e;' : ''}>
				<Tabs
					side
					wideLayout
					preselect={$device.desktop}
					mobileKind="pages"
					tabs={[
						{ group: 'Compliance' },
						{ title: 'Users', name: 'Users', path: './users', icon: 'shield', iconSize: 16 },
						{ title: 'Flagged Accounts', name: 'Transactions', path: './transactions', icon: 'shield', iconSize: 16 },
					]}
					bind:activeComponent
					bind:activePath
					on:select={handleTabNav}>
					<slot options={{ noScroll: true }} />
				</Tabs>
			</div>
			{#if $device.desktop}
				<div class="flex-1">
					<!-- <Boundary silent onError={console.error}>
						<Header alternative />
					</Boundary> -->
					<slot options={{ noScroll: true }} />
				</div>
			{/if}
		</div>
	</div>
{/if}
