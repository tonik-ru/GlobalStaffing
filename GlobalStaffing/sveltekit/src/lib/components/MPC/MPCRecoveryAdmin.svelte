<script lang="ts">
	import CubeLoader from '$lib/components/loaders/CubeLoader.svelte';
	import { onMount } from 'svelte';
	import { Button, Input, AuthCheck } from '$lib/services/elements';
	import { Accounts } from '../Accounts/services';
	import { MPCRecoveryAdmin } from './services';
	import { PaymentsInterface, Payments } from '../Payments/services';
	import { fly, fade } from 'svelte/transition';
	import { RecurringModals } from '../modals/recurringModals';
	import { MPCTransactionSign } from '$lib/components/Accounts/services';
	import { getSessionSettings } from '$lib/main-shared';
	import { Transactions } from '$lib/components/Dashboard/services';
	import { Approvals } from '$lib/components/Header/services';
	export let open = false;
	$: key =
		'MIIEvAIBADANBgkqhkiG9w0BAQEFAASCBKYwggSiAgEAAoIBAQDRcTmQUmaZKehNfwn8Nc1oRdKwsz54u/2DzXsQO2NY5p0ymDldJug94CER1zmLNiS9DNUvJ/ZPB2krjZsaa+LJ4WxrGVBk7Swfb+I2RKky4I/gTff/gSdEe2L8SvUOC4JNZrS4JLTJD3rCStCrf2NV8C8V9KxViqSw3QWK3HLxIxy9x1bL1aZgNQNYDYHSeTunLbgli/7sZG4jkaztmvV9iqcd3WPq+aHlEMNqqWEqIczNRdKrmcPuNkoPmpVq0T5RJ20GV4bJ1iaAkhi+uyoyvgAIvMVREO0S9TEuT6Ra7Sn/O3DVImuKTyfZvHbEuhZPxpX2mLJ/1a0vBTOmdSOvAgMBAAECggEACd+WEJ0p1AebOWgHPvoEVGmSPJ0+kS9/jIKXzhSWot7AQ13UunT2ltAljvM/9bWYNsdPl3kBTglx5kk3KiAy4UR8uXHIjfF2VocOOXO0LD9U2QSj78oVYU+Vw4H/GmnleyOf2lx0n1PY/CbNvn/zXV5Ewfq2UxQFnobU14575q0krv4MlHlGHxppPfVzawJPnXZG3mmcCFhEfMVVJSmUqXkqgNJ4Ypb4jZnH0uUxDIcyxefwoxyWedsTU1f3nnn4dEgLkKvFifKZDnLghTBHD0w7ZFoibvUFuNM1p4VyzouWkAdp6gmdeSsDrYAsewexdjfa6ZifoZoIfHS3wHxsOQKBgQD4tEbp0FPsEgBFTIcnL9ZaTsQ4hTAr3d5zVTlbxqGpEvZlblvnTEW2W57tL57QKn+4aEZ3mr2k5CKjd++owW4jzl41tPIvkRYjIe3DClollh8md5hoCOe9Jb3UsSVTiEsKfkPVBy1o/vi9Af8ifXFqn+wadz824VlG3j/AAbSp+QKBgQDXlhkXd7pbBnIH99RLmWtvjd3ZjoD+BivB9cKtK43M7gLreCgajHGegumT4rW4lotkY3JnsqtZoIHXXO+pN5xzBv3DS1GvaMxb8c8inXwNOR8P4CXqQ0aWkCCTfV0qVZAXf3pJHOvk8HiHDkZM7aer+/oKr5Jjxx2j9xk1EP7k5wKBgDdTS08qM/EZFAxWeN5jyuhuC0KThmLLyXeYptjeuAm3mS55PWKX2g42FYWoCUk/mwf30m069CMhSP9aZ+r/lLPMbbK+3P1t5iHMo2q2+9TOr4FMK5BBIuQ16CPPgIEzmZXs/sP+A8EOr2DEd/BBPaC9kLVWf66CtOyJ9l6NQpZpAoGAOlfcooU8YbX01kMzqOH0OVRjXaU7M4PoA63G6aaH0ZX4JFF4SPcJKKS1IdiQ5UuYnapsI7Quuyq8+NOl6F2scVTLCDcx/A6Yf6mJLQ0BrXJv/ZPjrupWCBkpN8ENnY9aV4GgTnkNPf/2Hla2n8sRPXIL0SiCrY4Nb3pH0ByxXrECgYAITN7sgc7+TCZsiRsKib6SltwHxSpErzE/MnA3ldl1lArMsalPsUCObjRKIyq4bwqLT3dgHzG7A1VQetlqjP98pPpbKGagdCgfD9MSu52a5mAHqaYl94svlwbzMOftkZHJoYywfs1xm1+TRzetQ0fePQYCvWale1plJx6a8cQ62w==';

	onMount(async () => {});

	const handleSubmit = async () => {
		const recurringModals = new RecurringModals();
		if (!key) return;
		const _MPCRecoveryAdmin = new MPCRecoveryAdmin();
		const process = await _MPCRecoveryAdmin.initiateAdminRecoveryProcess(key);
		if (process) {
			await handleClose();
			await recurringModals.hellobar_success({ open: true, type: 'success', title: 'MPC Recovery', message: 'MPC recovery successful' });

			const tx = new Transactions();
			const approvals = new Approvals();

			if (typeof process === 'object' && process.key) {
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
				<span class="t-4 fs110 lh-sm text-center mb-3 mt-2" style="max-width:350px">Recovering administrator required: <b>admin 1</b></span>
				<div class="d-flex w100 flex-column gap-2">
					<Input placeholder="Password" />
					<textarea required class="form-control w100 fs80" placeholder="RSA Key..." bind:value={key}></textarea>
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
