<script lang="ts">
	import { onMount } from 'svelte';
	import { Gas } from './services';
	import HeatCharts from './HeatCharts.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { escrow, gasInfo, accountInformation } from '$lib/services/utilities/stores';
	import { Lineloader } from '$lib/services/loaders';
	import ModalHandler from '$components/modals/ModalHandler.svelte';
	import Tip from '$elements/Tip.svelte';
	import Button from '$elements/Button.svelte';
	import Storage from '$lib/services/utilities/storage';
	import { getSessionSettings } from '$lib/main-shared';
	import { isProduction, runA11yKeyup } from '$lib/services/utilities/general';
	import { goto } from '$app/navigation';
	import SvgIcon from '../elements/SvgIcon.svelte';
	import { permissions } from '$lib/services/utilities/permissions';

	const storage = new Storage();
	const gas = new Gas();

	let gasData: iGasObject | undefined = undefined;
	let ERC20unit: string | undefined = undefined;
	let ERC20usdc: string | undefined = undefined;
	let BTCunit: string | undefined = undefined;
	let BTCusdc: string | undefined = undefined;

	let allowGasUI = false;
	let isMounted = false;
	let hasGasPrices = false;

	onMount(async () => {
		allowGasUI = $permissions?.settingsData?.customer?.allowGasReplenish ?? false;
		// if (allowGasUI) {
		await getSessionSettings({ escrow: true, gasPrices: true });
		isMounted = true;

		if ($gasInfo && $gasInfo.gasPrices && $gasInfo.gasPrices.length > 0) {
			$gasInfo.gasPrices.forEach((gas: iLookupItem) => {
				if (typeof gas.ID === 'string') {
					if (gas.ID?.includes('ERC20unit')) {
						ERC20unit = gas.Value;
					}
					if (gas.ID?.includes('ERC20usdc')) {
						ERC20usdc = gas.Value;
					}
					if (gas.ID?.includes('BTCunit')) {
						BTCunit = gas.Value;
					}
					if (gas.ID?.includes('BTCusdc')) {
						BTCusdc = gas.Value;
					}
				}
			});
		}
		hasGasPrices = true;
		// }
	});

	const getGas = (coinCode: string) => {
		if (['ETH', 'BTC'].includes(coinCode)) {
			gas.getGas(coinCode).then((res) => {
				gasData = res;
			});
		}
	};

	const gotoBilling = () => {
		goto('/settings/gas');
	};

	const walletWarningThreshold = 10;

	const getConsolidatedWalletWarning = (feesValue?: number | string | null, gasValue?: number | string | null) => {
		const parseFees = typeof feesValue === 'string' ? Number(feesValue) : feesValue;
		const parseGas = typeof gasValue === 'string' ? Number(gasValue) : gasValue;

		const feesValid = typeof parseFees === 'number' && !Number.isNaN(parseFees);
		const gasValid = typeof parseGas === 'number' && !Number.isNaN(parseGas);

		if (!feesValid && !gasValid) return '';

		const feesEmpty = feesValid && parseFees <= 0;
		const gasEmpty = gasValid && parseGas <= 0;
		const feesLow = feesValid && parseFees > 0 && parseFees <= walletWarningThreshold;
		const gasLow = gasValid && parseGas > 0 && parseGas <= walletWarningThreshold;

		const canAutoReplenishGas = $permissions.settingsData?.customer?.allowGasReplenish;

		if (feesEmpty && gasEmpty) {
			return 'Gas and Fees wallets are empty. Please replenish.';
		}
		if (feesEmpty) {
			return 'Fees wallet is empty. Please replenish.';
		}
		if (gasEmpty && !canAutoReplenishGas) {
			return 'Gas wallet is empty. Please replenish.';
		}
		if (feesLow && gasLow && !canAutoReplenishGas) {
			return 'Gas and Fees wallets are low. Please replenish soon.';
		}
		if (feesLow) {
			return 'Fees wallet is low. Please replenish soon.';
		}
		if (gasLow && !canAutoReplenishGas) {
			return 'Gas wallet is low. Please replenish soon.';
		}
		return '';
	};

	const handleBillingClick = () => {
		gotoBilling();
	};

	const handleBillingKeyDown = (e: KeyboardEvent) => {
		if (e.key === 'Enter') {
			gotoBilling();
		}
	};

	const handleGasPricesClick = () => {
		getGas('ETH');
	};

	const handleManageClick = () => {
		gotoBilling();
	};

	const handleKeyUp = (e: UI.keyboardEventH) => {
		runA11yKeyup(e, gotoBilling);
	};

	const handleKeyUp2 = (e: UI.keyboardEventH, type: string) => {
		runA11yKeyup(e, getGas, type);
	};

	$: walletWarning = getConsolidatedWalletWarning($escrow, $accountInformation.replenishGasWalletBalanceFiat);
</script>

<!-- {#if allowGasUI} -->
<div class="mb-4_5 flex flex-col gap-2">
	<span class="flex-break t-6 dt mb-1 flex w-full! items-center gap-1">
		Fees Center
		<Tip title="Fees Center" text="Fees Center provides information about blockchains current conditions and transaction fees.">
			<span class="h6 db mb-2">Blockchain Gas Prices</span>
			<p>"Gas" is a cost to initiate a transaction of coins between two wallet addresses.</p>
			<p>
				<b>ERC20</b>
				- Ethereum blockchain processes all stablecoins. Gas is measured in ETH units - GWEIs. Amount of GWEIs needed to make a transaction depends on current load of Ethereum network.
			</p>
			<p>
				<b>Bitcoin</b>
				- Bitcoin blockchain process only Bitcoins and its gas is measured in Satoshis. Amount of Satoshis needed to make a transaction depends on current load of Bitcoin network and size of transaction
				measured in bytes.
			</p>
			<p>Our gas price analytic will show you current and daily average gas prices.</p>
			<br />
			<span class="h6 db mb-2">Your Fees Account</span>
			<p>Prepaid fees account is used to cover gas expenses along with any fees that might occur while initiating transactions.</p>
		</Tip>
	</span>
	<!-- <span class="flex-break t-6 mb-1 dt w-full! muted fs90">Blockchain Gas Prices</span> -->

	{#if isMounted && $permissions.payment}
		<div class="mp0 mb-3 flex flex-col gap-2">
			<div class="col flex items-center justify-start gap-5">
				<!-- {#if $permissions.settingsData.customer.allowGasReplenish} -->
				<div class="h-primary-text flex items-center justify-start gap-1.5" on:click={handleBillingClick} role="button" tabindex={0} on:keydown={handleBillingKeyDown}>
					<span class="bg-frame b-1 b-light ss br-100 flex items-center justify-center" style="width:26px; height:26px">
						<SvgIcon icon="outline/file-invoice" size={12} className="" />
					</span>
					<span class="flex flex-col">
						<span class="t-6 fs100 lh-1"> {FormatString.Currency($escrow)}</span>
						<span class="t-4 text-neutral fs70 lh-sm t-5"> Fees Wallet</span>
					</span>
				</div>
				<!-- {/if} -->
				<div class="h-primary-text flex items-center justify-start gap-1.5" on:click={handleBillingClick} role="button" tabindex={0} on:keydown={handleBillingKeyDown}>
					<span class="bg-frame b-1 b-light ss br-100 flex items-center justify-center" style="width:26px; height:26px">
						<SvgIcon icon="gas" size={11} className="" />
					</span>
					<span class="flex flex-col">
						<span class="t-6 fs100 lh-1"> {FormatString.Currency($accountInformation.replenishGasWalletBalanceFiat)}</span>
						<span class="t-4 text-neutral fs70 lh-sm t-5"> Gas Wallet</span>
					</span>
				</div>
				<span class="ms-auto flex gap-1">
					<Button onClick={handleGasPricesClick} text="Gas Prices" kind="default" size="xs" className="round fs80" />
					<Button onClick={handleManageClick} text="Manage" kind="default" size="xs" className="round fs80" />
				</span>
			</div>
				{#if walletWarning}
				<span class="bg-warning bg-warning-text b-r fs80 lh-sm t-4 px-2 py-1" on:click={gotoBilling} on:keydown={handleBillingKeyDown} role="button" tabindex={0}>
					{walletWarning}
				</span>
			{/if}
		</div>
	{:else}
		<Lineloader height="50" contentR={25} />
	{/if}
</div>

{#if gasData && gasData.activeModal}
	<ModalHandler type="PageEmpty" bind:open={gasData.activeModal} width="700" kind="crystal" message>
		<HeatCharts bind:chartData={gasData.gasPrices} title="Average Transaction Price" />
	</ModalHandler>
{/if}

<!-- {/if} -->

<style>
	.cursor-p {
		cursor: pointer;
	}
</style>
