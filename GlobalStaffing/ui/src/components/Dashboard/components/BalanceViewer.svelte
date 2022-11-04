<script lang="ts">
	import { onMount } from 'svelte';
	import { scale } from 'svelte/transition';
	import { Context, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox } from '../../../services/elements';
	import { device, hover, hoverClass } from '../../../services/utilities/general';
	import { FormatString } from '../../../services/utilities/format';
	import { AccountsInterface, Accounts, BalanceCollection } from '../services';

	let core = new Accounts();
	let isMounted = false;
	onMount(async () => {
		let cb = await core.collectBalances();
		if (cb && Object.keys(cb).length) {
			isMounted = true;
		}
	});

	let componentHovered = false;
	const handleHover = (active) => {
		componentHovered = active;
	};
</script>

{#if isMounted}
	<div
		class="bbBW d-flex flex-row {$device.mobile ? 'gap-3 mb-3 overflow-x-a px-3' : ' gap-1 mb-0 pt-0'}"
		class:hovered={componentHovered}
		use:hover
		on:in={() => handleHover(true)}
		on:out={() => handleHover(false)}
	>
		{#each Object.keys($BalanceCollection) as coin}
			<!-- {#if $device.mobile} -->
			{#if $BalanceCollection[coin]}
				<div class="bbMW_i d-flex flex-column bg-panels-text gap-1 p-3 flex-1 nowrap minW40 b-r z2">
					<span class="d-flex flex-row jc-between ai-c">
						<span class="bg-white br-100 d-inline-flex text-default t-6 fs75 px-1 py-1 ai-c lh-1">
							<SvgIcon coinCode={coin} size={12} />
						</span>
						{#if typeof $BalanceCollection[coin]['percentOfTotal'] != undefined}
							<span class="t-8 fs100" style="opacity:0.6">
								{$BalanceCollection[coin]['percentOfTotal']} %
							</span>
						{/if}
					</span>
					<span class="t-6 fs120 lh-1 mt-2">{FormatString.Currency($BalanceCollection[coin]['balanceFiat'])}</span>
					<span class="lh-1 t-6 fs90" style="opacity: 0.65">{$BalanceCollection[coin]['balanceCoin']} {coin}</span>

					<span class="p-a bg_coin">
						<SvgIcon coinCode={coin} showCoinCode={false} size={150} />
					</span>
				</div>
			{/if}
			<!-- {:else}
			{/if} -->
		{/each}
	</div>

	<!-- <div class="bbMW_i c-p pt-2 pb-3" style="width:{$BalanceCollection[coin]['percentOfTotal']}%" data-coin={coin} use:hoverClass>
			<span class="bbMW_line br-100" />
			<div>
				<div class="d-flex flex-row ai-c gap-2">
					<div class="d-flex flex-row gap-1 ai-c p-r" />
				</div>
			</div>
		</div> -->
	<!-- {#if !$device.mobile}
		<div class="d-flex flex-row gap-1 ai-c mb-4 mt-1">
			{#each Object.keys($BalanceCollection) as coin}
				<span class="lh-normal">
					<SvgIcon coinCode={coin} size={16} showCoinCode />
				</span>
				{#if typeof $BalanceCollection[coin]['percentOfTotal'] != undefined}
					<span class="lh-normal fs90 me-2">
						{#if $BalanceCollection[coin]['percentOfTotal'] == 0}~{/if}{$BalanceCollection[coin]['percentOfTotal']} %
					</span>
				{/if}
			{/each}
		</div>
	{/if} -->
{/if}

<style>
	/* ==========================================================================
   DESKTOP AND TABLETS ONLY
   ========================================================================== */
	@media (min-width: 768px) {
		.bbBW {
			overflow-x: auto;
			scroll-snap-type: mandatory;
			/* scroll-snap-points-y: repeat(50px); */
			scroll-snap-type: x mandatory;
		}

		.bbMW_i {
			position: relative;
			scroll-snap-align: center;
			background: var(--bg-balance-box);
			overflow: hidden;
			box-shadow: var(--shadow-menu);
			-webkit-overflow-scrolling: auto;
		}
		.bg_coin {
			z-index: -1;
			top: -40px;
			right: -40px;
			opacity: 0.1;
		}
		/* .bbMW_i {
			position: relative;
			padding-top: 12px;
			min-width: 30px;
		}
		.bbMW_line {
			position: absolute;
			top: 10px;
			left: 0;
			width: 100%;
			height: 4px;
			background: var(--bg-default);
			display: block;
			transition: all 0.1s;
			transform: translateZ(0);
		}
		:global(.bbMW_i.hover .bbMW_line) {
			height: 10px;
			transform: translateY(-2px);
		}
		.coinPH_d {
			background: var(--bg-default);
			top: 0;
			left: 0;
			width: 10px;
			height: 10px;
			display: block;
			position: absolute;
			top: 1px;
			left: 2px;
			transition: all 0.1s ease;
		}
		:global(.hovered .coinPH_d) {
			width: 18px;
			height: 18px;
			top: -2px;
			left: -3px;
		}

		.coinPlace {
			width: 14px;
		}
		:global(.coinPlace *) {
			position: absolute;
		}
		:global(.coinPlace svg) {
			top: -8px;
			left: -1px;
		}

		:global(.bbMW_i[data-coin='USDC'] .bbMW_line, .bbMW_i[data-coin='USDC'] .coinPH_d) {
			background: #2775c9;
		}
		:global(.bbMW_i[data-coin='ETH'] .bbMW_line, .bbMW_i[data-coin='ETH'] .coinPH_d) {
			background: #627eea;
		}
		:global(.bbMW_i[data-coin='BTC'] .bbMW_line, .bbMW_i[data-coin='BTC'] .coinPH_d) {
			background: #f7931a;
		}
		:global(.bbMW_i[data-coin='BCH'] .bbMW_line, .bbMW_i[data-coin='BCH'] .coinPH_d) {
			background: #8dc351;
		}
		:global(.bbMW_i[data-coin='USDT'] .bbMW_line, .bbMW_i[data-coin='USDT'] .coinPH_d) {
			background: #26a17b;
		}
		:global(.bbMW_i[data-coin='XRP'] .bbMW_line, .bbMW_i[data-coin='XRP'] .coinPH_d) {
			background: #23292f;
		}
		:global(.bbMW_i[data-coin='WCR'] .bbMW_line, .bbMW_i[data-coin='WCR'] .coinPH_d) {
			background: #ffd400;
		}
		:global(.bbMW_i[data-coin='WCP'] .bbMW_line, .bbMW_i[data-coin='WCP'] .coinPH_d) {
			background: #ffd400;
		}
		:global(.bbMW_i[data-coin='TRX'] .bbMW_line, .bbMW_i[data-coin='TRX'] .coinPH_d) {
			background: #020100;
		}
		:global(.bbMW_i[data-coin='LTC'] .bbMW_line, .bbMW_i[data-coin='LTC'] .coinPH_d) {
			background: #bfbbbb;
		} */
	}

	/* ==========================================================================
   MOBILE ONLY
   ========================================================================== */
	@media (max-width: 767px) {
		.bbBW {
			scroll-snap-type: mandatory;
			/* scroll-snap-points-y: repeat(50px); */
			scroll-snap-type: x mandatory;
		}

		.bbMW_i {
			position: relative;
			scroll-snap-align: center;
			background: var(--bg-balance-box);
			overflow: hidden;
			box-shadow: var(--shadow-menu);
			-webkit-overflow-scrolling: auto;
		}
		.bg_coin {
			z-index: -1;
			top: -40px;
			right: -40px;
			opacity: 0.1;
		}
	}
</style>
