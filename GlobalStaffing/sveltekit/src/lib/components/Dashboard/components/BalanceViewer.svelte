<script lang="ts">
	import { onMount } from 'svelte';
	import { scale } from 'svelte/transition';
	import { Context, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Swiper } from '$lib/services/elements';
	import { device, hover, hoverClass } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';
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
	const handleHover = (active: boolean) => {
		componentHovered = active;
	};
</script>

{#if isMounted && $BalanceCollection && $BalanceCollection.length > 1}
	{#if !$device.mobile}
		<span class="t-6 mb-2 dt w100">My Portfolio</span>
	{/if}
	<div
		class="bbBW {$device.mobile ? 'mb-3 px-0' : ' gap-3 mb-4_5 pt-0'}"
		class:hovered={componentHovered}
		use:hover
		on:blur
		on:focus
		on:mouseover={() => handleHover(true)}
		on:mouseout={() => handleHover(false)}
	>
		<Swiper
			scrollbarClass=""
			navigation={!$device.mobile}
			scrollbar={!$device.mobile && $BalanceCollection.length > 3}
			pagination={!$device.mobile}
			config={{
				slidesPerView: $device.mobile ? ($BalanceCollection.length > 2 ? 2.2 : 2) : $BalanceCollection.length > 3 ? 3.2 : 3,
				spaceBetween: 12,
				scrollbar: { hide: true },
				slidesOffsetBefore: $device.mobile ? 12 : 0,
				slidesOffsetAfter: $device.mobile ? 12 : 0
			}}
			className={$device.mobile ? '' : ''}
		>
			{#each $BalanceCollection as coin}
				<!-- {#if $device.mobile} -->
				<div class="swiper-slide">
					<div class="bbMW_i d-flex flex-column {$device.mobile ? 'bg-panels-text minW40 flex-1 p-3' : 'bg-white'} gap-1 nowrap b-r z2">
						<span class="d-flex flex-row jc-between ai-c">
							<span class="{$device.mobile ? 'bg-white br-100 p-1 fs75 ' : 'fs85'} d-inline-flex text-default t-6 ai-c lh-1">
								<SvgIcon coinCode={coin['coin']} size={$device.mobile ? 12 : 18} />
							</span>
							{#if typeof coin['balance']['percentOfTotal'] != undefined}
								<span class="bbMW_perc t-6 {$device.mobile ? 'fs110 opacity-75' : 'fs100'}">
									{coin['balance']['percentOfTotal']} %
								</span>
							{/if}
						</span>
						<span class="bbMW_fiatA t-6 fs110 mfs120 lh-1 {$device.mobile ? 'mt-2' : 'mt-1'}">{FormatString.Currency(coin['balance']['balanceFiat'])}</span>
						<span class="bbMW_coinA lh-1 t-6 fs90">{coin['balance']['balanceCoin']} {coin['coin']}</span>

						<span class="p-a bg_coin">
							<SvgIcon coinCode={coin['coin']} showCoinCode={false} size={150} />
						</span>
					</div>
					<!-- {:else} -->
					<!-- <div class="bbMW_i c-p pt-2 pb-3" style="width:{$BalanceCollection[coin]['percentOfTotal']}%" data-coin={coin} use:hoverClass>
					<span class="bbMW_line br-100" />
					<div>
						<div class="d-flex flex-row ai-c gap-2">
							<div class="d-flex flex-row gap-1 ai-c p-r" />
						</div>
					</div>
				</div> -->
					<!-- {/if} -->
				</div>
			{/each}
		</Swiper>
	</div>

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
	.bbBW {
	}

	.bbMW_i {
		position: relative;
		overflow: hidden;
		user-select: none !important;
	}
	.bg_coin {
		z-index: -1;
		top: -40px;
		right: -40px;
		opacity: 0.1;
	}
	.bbMW_coinA {
		opacity: 0.75;
	}
	/* ==========================================================================
   DESKTOP AND TABLETS ONLY
   ========================================================================== */
	@media (min-width: 768px) {
		.bbMW_i {
			/* width: 170px; */
			/* min-width: 170px; */
			position: relative;
			box-shadow: var(--shadow-ticket);
			padding: 12px;
		}
		.bbMW_i:before {
			position: absolute;
			content: '';
			top: 0;
			left: 0;
			z-index: 2;
			width: 100%;
			height: 100%;
			/* -webkit-backdrop-filter: blur(25px);
			backdrop-filter: blur(25px); */
		}
		.bbMW_i > span:not(.bg_coin) {
			position: relative;
			z-index: 3;
		}
		.bg_coin {
			opacity: 0.1;
		}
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
			scroll-snap-align: center;
			background: var(--bg-balance-box);
			-webkit-overflow-scrolling: auto;
		}
	}

	/* ==========================================================================
   DESKTOP ONLY
   ========================================================================== */
	@media (min-width: 992px) {
		.bbMW_i {
			transition: transform 0.13s ease;
			transform: translateZ(0);
		}
		.bg_coin {
			transition: transform 0.2s ease;
		}

		.bbMW_i:hover .bg_coin {
			transform: scale(1.3);
		}
	}

	/* .bbBW {
			overflow-x: auto;
			scroll-snap-type: mandatory;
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
		.bbMW_i {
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
</style>
