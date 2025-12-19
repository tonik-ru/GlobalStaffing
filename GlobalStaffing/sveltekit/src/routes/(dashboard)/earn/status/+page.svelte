<script lang="ts">
	import type { PageData } from './$types';
	import { onMount, onDestroy } from 'svelte';
	import TransactionSuccessMessage from '$lib/components/Earn/TransactionSuccessMessage.svelte';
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

<div class="w-full! flex !h-full flex-col gap-6 md:flex-row">
	<div id="payWrapSlot" class="bg-frame ss md:p-12 w-full! b-r mx-auto flex !h-full flex-col gap-6 p-3 pt-0">
		<TransactionSuccessMessage {txID} />
	</div>
</div>

<style>
	#payWrapSlot {
		max-width: 650px;
	}
</style>
