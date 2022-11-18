<script lang="ts">
	import _ from '../../services/utilities/languages';
	import { Button, Dropdown, Label } from '../../services/elements';
	import { getAccounts } from '../Dashboard/services';
	import { onMount } from 'svelte';
	import { accounts } from '../../services/utilities/stores';
	import QR from '../Invoices/QR.svelte';
	import { device } from '../../services/utilities/general';

	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts({ cache: true });
		}
	});

	let accountId, selectedAccount;
	const selectAccount = () => {
		if (accountId) {
			selectedAccount = $accounts.filter((item) => {
				return item.id == accountId;
			});
			// console.log(selectedAccount);
		}
	};
</script>

<div class="container">
	<div class="mb-4 dt w100 grid_regular">
		<div class="AlignCenter w100" style="max-width: 500px;">
			<div class="billing_acc_info my-4">
				<div class="mb-0 b-r shadow-normal p-r p-4 w100" style="z-index: 2;">
					<span class="db text-center t-6 mb-3">Select Account</span>
					{#if $accounts.length}
						<Dropdown items={$accounts} itemsConstructor="text:displayName,value:id" bind:selectedValue={accountId} on:select={() => selectAccount()} />
					{/if}
				</div>

				<div class="mt-0 b-r shadow-normal p-4 mb-4 w100">
					<div class="form-row ai-c jc-c">
						<div class="col-auto">
							<span class="db text-center t-6 h6">Deposit USDC only!</span>
							<p>
								To deposit, scan the QR-code or use the payment address. Use
								<span class="bbLink fs90 mt-1" role="button" tabindex="0">Exchange & Deposit</span>
								to deposit any other currency.
							</p>
						</div>

						<div class="col-auto">
							{#if selectedAccount}
								<QR value={selectedAccount.address} size={$device.mobile ? '80' : '150'} title={selectedAccount.name} />
							{/if}
						</div>
						<div class="col-auto">
							<span class="db text-center t-6 h6">Wallet Address</span>

							{#if selectedAccount}
								<span class="bbLink fs90" role="button" tabindex="0" on:click={() => window.open(selectedAccount[0].blockchainExternalURL, '_blank')}>View Blockchain</span>
								<span class="db border border-2 border-dark p-2 border-round t-6">{selectedAccount[0].address}</span>
							{/if}
						</div>
					</div>
				</div>
			</div>
		</div>
	</div>
</div>

<style>
	.border-round {
		border-radius: 1.5rem;
	}
</style>
