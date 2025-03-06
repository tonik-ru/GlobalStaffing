<script lang="ts">
	import { onMount } from 'svelte';
	import { Gas } from './services';
	import HeatCharts from './HeatCharts.svelte';
	import { FormatString } from '$lib/services/utilities/format';
	import { escrow, gasInfo } from '$lib/services/utilities/stores';
	import { Lineloader } from '$lib/services/loaders';
	import ModalHandler from '$components/modals/ModalHandler.svelte';
	import Tip from '$elements/Tip.svelte';
	import Button from '$elements/Button.svelte';
	import Storage from '$lib/services/utilities/storage';
	import { getSessionSettings } from '$lib/main-shared';
	import { runA11yKeyup } from '$lib/services/utilities/general';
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
		allowGasUI = $permissions.settingsData.customer.allowGasReplenish;
		if (allowGasUI) {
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
		}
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

	const handleKeyUp = (e: UI.keyboardEventH) => {
		runA11yKeyup(e, gotoBilling);
	};

	const handleKeyUp2 = (e: UI.keyboardEventH, type: string) => {
		runA11yKeyup(e, getGas, type);
	};
</script>

{#if allowGasUI}
	<div class="d-flex flex-column gap-2 mb-4_5">
		<span class="flex-break t-6 mb-1 dt w100 d-flex ai-c gap-1">
			Fees Center
			<Tip title="Fees Center" text="Fees Center provides information about blockchains current conditions and transaction fees.">
				<span class="h6 mb-2 db">Blockchain Gas Prices</span>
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
				<span class="h6 mb-2 db">Your Fees Account</span>
				<p>Prepaid fees account is used to cover gas expenses along with any fees that might occur while initiating transactions.</p>
			</Tip>
		</span>
		<!-- <span class="flex-break t-6 mb-1 dt w100 muted fs90">Blockchain Gas Prices</span> -->

		{#if isMounted && $permissions.payment}
			<div class="d-flex flex-row mp0 mb-3">
				<div class="col shadow-ticket msn br-100 d-flex jc-s ai-c bg-white p-1 gap-2 c-p h-default" role="button" tabindex="0" on:click={() => gotoBilling()} on:keyup={(e) => handleKeyUp(e)}>
					<span class="bg-default br-100 d-flex ai-c jc-c ms-1" style="width:26px; height:26px">
						<SvgIcon icon="gas" size={14} className="bba-primary" />
					</span>
					<span class="d-flex flex-column">
						<span class="t-6 fs110 lh-1">{FormatString.Currency($escrow)}</span>
						<span class="t-4 text-muted-light fs80 lh-sm">Fees Account Balance</span>
					</span>
					<span class="d-flex ms-auto">
						<Button onClick={() => gotoBilling()} text="Manage" kind="default" size="sm" className="round " />
					</span>
				</div>
			</div>
		{:else}
			<Lineloader height="50" contentR={25} />
		{/if}

		<span class="flex-break t-6 mb-1 dt w100 muted fs90">Gas Prices Tracker</span>

		{#if hasGasPrices && ERC20usdc && BTCusdc}
			<div class="d-flex flex-row mp0 mb-3">
				<div
					class="d-flex flex-fill shadow-ticket msn b-r d-flex flex-column bg-white p-2 py-4 p-lg-4 me-2 cursor-p h-default"
					role="button"
					tabindex="0"
					on:click={() => getGas('ETH')}
					on:keyup={(e) => handleKeyUp2(e, 'ETH')}
				>
					<span class="text-center mfs110 fs100">
						<span class="t-6">{ERC20usdc}</span>
						&nbsp;
						<span class="muted t-4">{ERC20unit}</span>
					</span>
					<span class="text-center muted fs80">ERC20 Blockchain</span>
				</div>
				<div
					class="d-flex flex-fill shadow-ticket msn b-r d-flex flex-column bg-white p-2 py-4 p-lg-4 ms-2 cursor-p h-default"
					role="button"
					tabindex="0"
					on:click={() => getGas('BTC')}
					on:keyup={(e) => handleKeyUp2(e, 'BTC')}
				>
					<span class="text-center mfs110 fs100">
						<span class="t-6">{BTCusdc}</span>
						&nbsp;
						<span class="muted t-4">{BTCunit}</span>
					</span>
					<span class="text-center muted fs80">Bitcoin Blockchain</span>
				</div>
			</div>
		{:else}
			<Lineloader height="100" contentR={5} />
		{/if}
	</div>

	{#if gasData && gasData.activeModal}
		<ModalHandler type="PageEmpty" bind:open={gasData.activeModal} width="700" kind="crystal" message>
			<HeatCharts bind:chartData={gasData.gasPrices} title="Average Transaction Price" />
		</ModalHandler>
	{/if}
{/if}

<style>
	.cursor-p {
		cursor: pointer;
	}
</style>
