<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount } from 'svelte';
	import { Button, Input, AuthCheck } from '$lib/services/elements';
	import { Accounts } from '../Accounts/services';
	import { MPCRecoveryAdmin, MPCRecoverAdminInterface } from './services';
	import { PaymentsInterface, Payments } from '../Payments/services';
	import { fly, fade } from 'svelte/transition';
	import { RecurringModals } from '../modals/recurringModals';
	import { MPCTransactionSign } from '$lib/components/Accounts/services';
	import { getSessionSettings } from '$lib/main-shared';
	import { Transactions } from '$lib/components/Dashboard/services';
	import { Approvals } from '$lib/components/Header/services';
	import { AesEncryptor } from '$lib/services/mpcWallet/services/aesEncryptor';
	import fetch from '$lib/services/utilities/fetch';
	export let open = false;

	$: key = '';
	$: pass = '';

	onMount(async () => {});

	const handleSubmit = async () => {
		debugger;
		let usingKey = key;
		const recurringModals = new RecurringModals();
		if (!usingKey) return;
		const _MPCRecoveryAdmin = new MPCRecoveryAdmin();
		if (pass) {
			const AES = new AesEncryptor();
			try {
				usingKey = await AES.decryptKey(usingKey, pass);
			} catch (error) {
				return recurringModals.hellobar_success({ open: true, type: 'error', title: 'MPC Recovery', message: 'Invalid password or key' });
			}
		}

		const process = await _MPCRecoveryAdmin.initiateAdminRecoveryProcess(usingKey);
		if (process) {
			await handleClose();
			await recurringModals.hellobar_success({ open: true, type: 'success', title: 'MPC Recovery', message: 'MPC recovery successful' });

			const tx = new Transactions();
			const approvals = new Approvals();

			if (typeof process === 'object' && process.key) {
				if ($MPCRecoverAdminInterface.recovery.admin1CompleteDate && !$MPCRecoverAdminInterface.recovery.admin1CompleteDate.startsWith('000')) {
					// run this for admin 2
					const postData = { transactionID: $MPCRecoverAdminInterface.transactionID, approved: true };
					const response = await fetch.POSTJSON('processTransactionSignature', postData);
				}
				const sign = await MPCTransactionSign(process.transactionID, '', process.key);
				if (sign === true) {
					await recurringModals.hellobar_success({ open: true, title: `Transaction Signed`, message: 'Transaction has been signed successfully.', type: 'success' });
					await getSessionSettings({ notifications: true });
					await tx.dashboardRecentTransactions({ clearCache: true });
					await approvals.getApprovals(true);
				}
			} else {
				await getSessionSettings({ notifications: true });
				await tx.dashboardRecentTransactions({ clearCache: true });
				await approvals.getApprovals(true);
			}
		} else {
			await recurringModals.hellobar_success({ open: true, type: 'error', title: 'MPC Recovery', message: 'MPC recovery failed' });
		}
	};

	const handleClose = async () => {
		open = false;
		// $MPCRecoverInterface = new MPCRecovery();
	};
</script>

{#if open}
	<div transition:fade={{ duration: 100 }} class="mpcgenloader recoverWallet d-flex ai-c jc-c flex-column gap-1 p-r ns bg-blur floating">
		<div transition:fly={{ y: 100, duration: 500 }} class=" d-flex ai-c jc-c flex-column gap-1 bg-blur-light b-r z3 overflow-hidden shadow-ticket">
			<div class="d-flex ai-c jc-c flex-column gap-1 bg-blur-light b-r z3 p-4">
				<h6 class="mt-2 mb-2 fs130">MPC Recovery</h6>
				<span class="t-4 fs110 lh-sm text-center mb-3 mt-2" style="max-width:350px">Please enter your key to authorize the recovery.</span>
				<div class="d-flex w100 flex-column gap-2">
					<Input placeholder="Password..." type="password" bind:value={pass} size="sm" />
					<textarea required class="form-control w100 fs80" style="height:80px" placeholder="RSA Key..." bind:value={key}></textarea>
				</div>
				<div class="mt-3 d-flex flex-column gap-2 ai-c">
					<Button text="Proceed" kind="primary" size="md" className="btn-w2" validate="mpcgenloader" on:submit={handleSubmit} />
					<Button text="Close" kind="default" size="xs" onClick={handleClose} />
				</div>
			</div>
			<CubeLoader style="position:absolute; top:20px; z-index:1; opacity:0.7" size={3} speed="12s" />
		</div>
	</div>
{/if}

<style>
	.mpcgenloader.recoverWallet {
		z-index: 5 !important;
	}
</style>
