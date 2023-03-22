<script lang="ts">
	import type { LayoutData } from './$types';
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

	export let data: LayoutData;
	data.wide = true;

	const core = new Transactions();

	let isMounted = false;
	let pageTitleMounted = false;
	let activePath: string;
	onMount(async () => {
		await getAccounts({ cache: true });
		await core.getProfiles();
		await core.initData();
		isMounted = true;
	});

	const handleTabNav = () => {
		goto(activePath);
	};
</script>

<PageTitle title={_.GetLabel('Transactions')}>
	<svelte:fragment slot="afterTitle">
		<WalletsDropDown bind:dataStore={$TransactionsInterface} />
	</svelte:fragment>
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			mobileKind="nav"
			className="mb-3 mb-md-0"
			tabs={[
				{ name: 'Debit', route: '/activity', routeName: 'activity', title: _.GetLabel('Credit/Debits') },
				{ name: 'Schedule', route: '/activity/scheduled', routeName: 'scheduled', title: _.GetLabel('Scheduled') },
				{ name: 'Quickbooks', route: '/activity/quickbooks', routeName: 'quickbooks', title: _.GetLabel('Quickbooks'), visibility: $accountInformation.accountingToken }
			]}
			bind:activePath
			on:select={handleTabNav}
		/>
	</svelte:fragment>
	<svelte:fragment slot="afterTabs">
		{#if $device.mobile}
			<WalletsDropDown bind:dataStore={$TransactionsInterface} />
		{/if}
	</svelte:fragment>
</PageTitle>

<div class="container">
	<slot />
</div>

<ModalHandler title="Edit Note" type="Modal" on:submit={() => core.saveTransaction()} on:close={() => core.closeModal()} bind:open={$TransactionsInterface.modal.open} actionText="Confirm">
	<div class="px-4">
		<Input type="text" label="Note" bind:value={$TransactionsInterface.modal.notes} />
	</div>
</ModalHandler>
