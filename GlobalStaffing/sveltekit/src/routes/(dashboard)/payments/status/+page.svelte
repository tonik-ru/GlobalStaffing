<script lang="ts">
	import type { PageData } from './$types';
	import { onMount, onDestroy } from 'svelte';
	import { PaymentsStore, Payments, PaymentsIntefraceClear } from '$lib/components/Payments3/services';
	import TransactionSuccessMessage from '$lib/components/Payments3/Components/TransactionSuccessMessage.svelte';
	import Button from '$elements/Button.svelte';
	import { Approvals } from '$components/Header/services';
	import { Transactions } from '$components/Dashboard/services';
	import { getAccounts } from '$components/Dashboard/services';
	import { getSessionSettings } from '$lib/main-shared';
	import { goto } from '$app/navigation';
	import Storage from '$services/utilities/storage';
	import { storeUpdate } from '$services/utilities/stores';
	import { device } from '$lib/services/utilities/general';
	import { beforeNavigate } from '$app/navigation';

	export let data: PageData;

	let isMounted = false;
	const storage = new Storage();
	onMount(async () => {
		const paymentsStore = storage.get('$PaymentsStore');
		if (paymentsStore) {
			await storeUpdate(PaymentsStore, JSON.parse(paymentsStore), { replace: true });
		}
		isMounted = true;
		const approvals = new Approvals();
		await getSessionSettings();
		setTimeout(async () => {
			await approvals.getApprovals(true);
		}, 300);
	});

	onDestroy(async () => {
		isMounted = false;
		await PaymentsIntefraceClear();
	});
</script>

<div class="!w-full flex !h-full flex-col gap-6 md:flex-row">
	<div id="payWrapSlot" class="bg-frame ss md:p-12 !w-full b-r mx-auto flex !h-full flex-col gap-6 p-3 pt-0">
		<TransactionSuccessMessage />
	</div>
</div>

<style>
	#payWrapSlot {
		max-width: 650px;
	}
</style>
