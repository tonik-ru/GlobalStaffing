<script lang="ts">
	import type { PageData } from './$types';
	import { onMount, onDestroy } from 'svelte';
	import TransactionSuccessMessage from '$lib/components/Investments/TransactionSuccessMessage.svelte';
	import Button from '$elements/Button.svelte';
	import { Approvals } from '$components/Header/services';
	import { Transactions } from '$components/Dashboard/services';
	import { getAccounts } from '$components/Dashboard/services';
	import { getSessionSettings } from '$lib/main-shared';
	import { goto } from '$app/navigation';
	import Storage from '$services/utilities/storage';
	import { storeUpdate } from '$services/utilities/stores';
	import { device } from '$lib/services/utilities/general';
	import { page } from '$app/stores';
	import { deleteParam, getParam } from '$services/utilities/urls';

	export let data: PageData;

	let isMounted = false;
	const storage = new Storage();
	let txID = getParam('id') ?? 0;
	onMount(async () => {
		// let params = deleteParam('id', true);
		isMounted = true;
		const approvals = new Approvals();
		await getSessionSettings();
		setTimeout(async () => {
			await approvals.getApprovals(true);
		}, 300);
	});

	onDestroy(async () => {
		// await PaymentsIntefraceClear();
	});
</script>

<div class="d-flex flex-column flex-md-row gap-3 w100 h-100">
	<div id="payWrapSlot" class="d-flex flex-column gap-3 bg-frame ss p-3 pt-0 p-md-5 w100 b-r mx-auto h-100">
		<TransactionSuccessMessage {txID} />
	</div>
</div>

<style>
	#payWrapSlot {
		max-width: 650px;
	}
</style>
