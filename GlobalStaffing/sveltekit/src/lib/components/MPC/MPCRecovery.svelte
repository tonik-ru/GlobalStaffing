<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount } from 'svelte';
	import { Button, Input, AuthCheck } from '$lib/services/elements';
	import { Accounts } from '../Accounts/services';
	import { MPCRecoverInterface, MPCRecovery } from './services';
	import { PaymentsInterface, Payments } from '../Payments/services';
	import { fly, fade } from 'svelte/transition';
	import { RecurringModals } from '../modals/recurringModals';

	export let open = false;

	let regex: string = '';
	$: coinCode = $MPCRecoverInterface.account?.coins[0]?.coinCode ?? '';
	$: network = $MPCRecoverInterface.account?.coins[0]?.network ?? '';

	onMount(async () => {
		const accounts = new Accounts();
		const networks = await accounts.availableNetworks(coinCode);
		regex = networks?.length ? networks[0].regex : '';
	});

	const handleSubmit = async () => {
		if ($MPCRecoverInterface.recoveryWalletAddress) {
			const _MPCRecovery = new MPCRecovery();
			await _MPCRecovery.startRecovery();
		}
	};

	const handleClose = () => {
		open = false;
		$MPCRecoverInterface = new MPCRecovery();
	};

	const handleTransactionCreate = async () => {
		const payments = new Payments();
		await payments.createTransaction(true);
		await handleClose();
		const recurringModals = new RecurringModals();
		await recurringModals.hellobar_success({ open: true, type: 'success', title: 'Recovery Requested' });
	};
</script>

{#if open}
	<div transition:fade={{ duration: 100 }} class="mpcgenloader recoverWallet ns bg-blur floating fixed flex flex-col items-center justify-center gap-1">
		<div transition:fly={{ y: 100, duration: 500 }} class=" bg-blur-light b-r z3 shadow-ticket flex flex-col items-center justify-center gap-1 overflow-hidden">
			<div class="bg-blur-light b-r z3 flex flex-col items-center justify-center gap-1 p-4">
				<h6 class="fs130 mt-2 mb-2">Lost Your MPC Wallet Keys?</h6>
				<span class="t-4 fs110 lh-sm mt-2 mb-3 text-center" style="max-width:350px">No worries, we can help! Request a recovery of your funds from the wallet you lost the keys for.</span>
				<div class="!w-full mt-1 flex flex-col gap-1">
					<Input pattern={regex} required bind:value={$MPCRecoverInterface.recoveryWalletAddress} label="Receiving Wallet Address" placeholder="{coinCode} ({network}) wallet address..." />
					<span class="fs90 t-6 text-muted">Please ensure your receiving account can accept <u class="text-default">{coinCode}</u> on <u class="text-default">{network}</u>.</span>
				</div>
				<div class="mt-3 flex flex-col items-center gap-2">
					<Button text="Recover" kind="primary" size="md" className="btn-w2" validate="mpcgenloader" on:submit={handleSubmit} />
					<Button text="Close" kind="default" size="xs" onClick={handleClose} />
				</div>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} speed="12s" />
		</div>
	</div>
{/if}

{#if $PaymentsInterface.objects.authOpen}
	<AuthCheck bind:open={$PaymentsInterface.objects.authOpen} bind:data={$PaymentsInterface.transactionInput.authentication} on:submit={handleTransactionCreate} />
{/if}

<style>
	.mpcgenloader.recoverWallet {
		z-index: 5 !important;
	}
</style>
