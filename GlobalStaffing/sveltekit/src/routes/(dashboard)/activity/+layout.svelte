<script lang="ts">
	import type { LayoutData } from './$types';
	import { Tabs, Dropdown, ModalHandler, Input } from '$lib/services/elements';
	import { onMount } from 'svelte';
	import { getAccounts } from '$lib/components/Dashboard/services';
	import { Transactions, TransactionsInterface } from '$lib/components/Transactions/services';
	import { device } from '$lib/services/utilities/general';
	import { accountInformation, accountsIncludingSub } from '$lib/services/utilities/stores';
	import _ from '$lib/services/utilities/languages';
	import PageTitle from '$lib/components/PageTitle.svelte';
	import WalletsDropDown from '$lib/components/Transactions/elements/WalletsDropDown.svelte';
	import { goto } from '$app/navigation';

	export let data: LayoutData;

	const core = new Transactions();

	let isMounted = false;
	onMount(async () => {
		// await core.getProfiles();
		await core.getRecipients();
		await core.initData();
		isMounted = true;
	});
</script>

<slot />

<ModalHandler title="Edit Note" on:submit={() => core.saveTransaction()} on:close={() => core.closeModal()} bind:open={$TransactionsInterface.modal.open} actionText="Confirm">
	<div class="px-4">
		<Input type="text" label="Note" bind:value={$TransactionsInterface.modal.notes} />
	</div>
</ModalHandler>
