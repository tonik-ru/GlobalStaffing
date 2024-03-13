<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { Button, Dropdown, ModalHandler, Input, Checkbox, Link } from '$lib/services/elements';
	import { getAccounts } from '../Dashboard/services';
	import { onMount } from 'svelte';
	import { accounts } from '$lib/services/utilities/stores';
	import { device } from '$lib/services/utilities/general';
	import { getBankAccount, DepositInterface } from './services';

	import QrDeposit from './QRDeposit.svelte';

	onMount(async () => {
		if (!$accounts.length) {
			await getAccounts({ cache: true });
		}
	});

	let accountId: string,
		isAgreeOnTerms = false;

	// loaded for first time
	$: if (!$DepositInterface.data.selectedAccount && $accounts) {
		$DepositInterface.data.selectedAccount = $accounts[0];
	}

	const selectAccount = () => {
		if (accountId) {
			$DepositInterface.data.selectedAccount = $accounts.filter((item: any) => {
				return item.id == accountId;
			})[0];
			// console.log($DepositInterface.data.selectedAccount);
		}
	};
</script>

<div class="container">
	<div class="mb-4 dt w100 grid_regular">
		<div class="AlignCenter w100" style="max-width: 500px;">
			<div class=" my-4">
				<div class="mb-0 b-r shadow-normal p-r p-4 w100" style="z-index: 2;">
					<span class="db text-center t-6 mb-3">Select Account</span>
					{#if $accounts.length}
						<Dropdown items={$accounts} itemsConstructor="text:displayName,value:id" bind:selectedValue={accountId} on:select={() => selectAccount()} />
					{/if}
				</div>

				<div class="mt-0 b-r shadow-normal {!$device.desktop ? 'p-2' : 'p-4'} mb-4 w100">
					<div class="ai-c jc-c">
						<div class="col-auto">
							<span class="db text-center t-6 h6">Deposit USDC only!</span>
							<p>
								To deposit, scan the QR-code or use the payment address. Use
								<span class="bbLink fs90 mt-1" on:click={() => (($DepositInterface.modal.openExchange = true), getBankAccount())} role="button" tabindex="0">Exchange & Deposit</span>
								to deposit any other currency.
							</p>
						</div>

						<div class="col-auto">
							{#if $DepositInterface.data.selectedAccount}
								<QrDeposit
									address={$DepositInterface.data.selectedAccount.address}
									coinCode={$DepositInterface.data.selectedAccount.coins[0]?.coinCode}
									network={$DepositInterface.data.selectedAccount.coins[0]?.network}
									size={!$device.desktop ? '80' : '150'}
									title={$DepositInterface.data.selectedAccount.name}
								/>
							{/if}
						</div>
						<div class="col-auto">
							<span class="db text-center t-6 h6">Wallet Address</span>

							{#if $DepositInterface.data.selectedAccount}
								<span class="bbLink fs90" role="button" tabindex="0" on:click={() => window.open($DepositInterface.data.selectedAccount.blockchainExternalURL, '_blank')}> View Blockchain </span>
								<span class="db border border-2 border-dark p-2 border-round t-6 mt-2 overflow-h" style="max-width: {!$device.desktop ? '310px' : ''};">
									{$DepositInterface.data.selectedAccount.address}
								</span>
							{/if}
						</div>
					</div>
				</div>
			</div>
		</div>
	</div>

	{#if $DepositInterface.modal.openExchange}
		<ModalHandler kind="crystal" title="Exchange Crypto" bind:open={$DepositInterface.modal.openExchange} width="700" message>
			<div>
				<div class="d-flex gap-0 my-2">
					<Input placeholder="You send" className="" componentClass="btr0 bbr0" />
					<Dropdown size="lg" minimal className="coinsDD" elementClass="bl-h btl0 bbl0" items={[{ text: 'ETC' }, { text: 'ETC' }, { text: 'ETC' }]} />
				</div>
				<div class="d-flex gap-0 my-2">
					<Input placeholder="You get" className="" componentClass="btr0 bbr0" />
					<Dropdown size="lg" minimal className="coinsDD" elementClass="bl-h btl0 bbl0" items={[{ text: 'ETC' }, { text: 'ETC' }, { text: 'ETC' }]} />
				</div>
				<p class="mt-3">
					Network fee <span class="fw-bold">0.00023</span>
					ETH will be excluded from final amount.
				</p>

				<div class="d-flex justify-content-between">
					<div class="d-flex flex-row pt-3">
						<Checkbox bind:checked={isAgreeOnTerms} /> I agree with <Link text="&nbsp;Terms of use&nbsp;" href="https://changelly.com/terms-of-use" target="_blank" /> and <Link
							text="&nbsp;Privacy Policy"
							href="https://changelly.com/privacy-policy"
							target="_blank"
						/>
					</div>
					<Button text="Exchange" disabled={!isAgreeOnTerms} />
				</div>
			</div>
		</ModalHandler>
	{/if}
</div>

<style>
	.border-round {
		border-radius: 1.5rem;
	}

	:global(.coinsDD) {
		width: 130px !important;
	}
</style>
