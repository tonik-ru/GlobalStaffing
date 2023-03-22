<script lang="ts">
	import type { LayoutData } from '../$types';
	import { Tabs, Dropdown, ModalHandler, Input } from '../../../services/elements';
	import { onMount } from 'svelte';
	import { getAccounts } from '../../../components/Dashboard/services';
	import { Transactions, TransactionsInterface } from '../../../components/Transactions/services';
	import { device } from '../../../services/utilities/general';
	import { accountInformation, accountsIncludingSub } from '../../../services/utilities/stores';
	import _ from '../../../services/utilities/languages';
	import PageTitle from '../../../components/PageTitle.svelte';
	import WalletsDropDown from '../../../components/Transactions/elements/WalletsDropDown.svelte';
	import { goto } from '$app/navigation';

	let title = 'Mining Dashboard';
	let isMounted = false;
	let activePath;
	onMount(async () => {
		isMounted = true;
	});

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<PageTitle {title}>
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			mobileKind="nav"
			className="mb-3 mb-md-0"
			tabs={[
				{ route: '/mining', routeName: 'dashboard', title: 'Mining Dashboard' },
				{ route: '/mining/workers', routeName: 'workers', title: 'Workers' },
				{ route: '/mining/credits', routeName: 'credits', title: 'Credits' }
			]}
			bind:activePath
			on:select={handleTabNav}
		/>
	</svelte:fragment>
</PageTitle>

<div class="container">
	<slot />
</div>
