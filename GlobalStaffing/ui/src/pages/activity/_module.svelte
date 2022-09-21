<script lang="ts">
	import { Tabs, Dropdown, ModalHandler, Input } from '../../services/elements';
	import { onMount } from 'svelte';
	import { getAccounts } from '../../components/Dashboard/services';
	import { Transactions, TransactionsInterface, eApproveStatus } from '../../components/Transactions/services';
	import { device } from '../../services/utilities/general';
	import { accountsIncludingSub, accountInformation } from '../../services/utilities/stores';
	import _ from '../../services/utilities/languages';
	import { goto } from '@roxi/routify';
	import PageTitle from '../../components/PageTitle.svelte';
	import WalletsDropDown from '../../components/Transactions/elements/WalletsDropDown.svelte';

	const core = new Transactions();

	let isMounted = false;
	let activePath;
	onMount(async () => {
		await getAccounts();
		await core.getProfiles();
		await core.initData();
		isMounted = true;

		// setTimeout(async () => {
		// 	if (location.search) {
		// 		await core.search(2);
		// 	}
		// }, 300);
	});

	const handleTabNav = () => {
		$goto(activePath);
	};
</script>

<PageTitle title={_.GetLabel('Transactions')}>
	<svelte:fragment slot="afterTitle">
		<WalletsDropDown TransactionsInterface={$TransactionsInterface} />
	</svelte:fragment>
	<svelte:fragment slot="tabs">
		<Tabs
			full={false}
			mobileTabStyle="nav"
			tabs={[
				{ name: 'Debit', path: './index', title: _.GetLabel('Credit/Debits') },
				{ name: 'Schedule', path: './scheduled', title: _.GetLabel('Scheduled') },
				{ name: 'Quickbooks', path: './quickbooks', title: _.GetLabel('Quickbooks'), visibility: $accountInformation.accountingToken },
			]}
			bind:activePath
			on:select={handleTabNav} />
	</svelte:fragment>
	<svelte:fragment slot="afterTabs">
		{#if $device.mobile}
			<WalletsDropDown TransactionsInterface={$TransactionsInterface} />
		{/if}
	</svelte:fragment>
</PageTitle>

<div class="container">
	<slot options={{ noScroll: true }} />
</div>

<ModalHandler title="Edit Note" type="Modal" on:submit={() => core.saveTransaction()} on:close={() => core.closeModal()} bind:open={$TransactionsInterface.modal.open} actionText="Confirm">
	<div class="px-4">
		<Input type="text" label="Note" bind:value={$TransactionsInterface.modal.notes} />
	</div>
</ModalHandler>
