<script lang="ts">
	import { onMount } from 'svelte';
	import { Context, SvgIcon, Button, SearchExpand, Input, Label, Dropdown, Device, Checkbox } from '../../../services/elements';
	import { device } from '../../../services/utilities/general';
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
</script>

{#if isMounted}
	<div class="bbBW d-flex flex-row gap-3 mb-3 overflow-x-a px-3">
		{#each Object.keys($BalanceCollection) as coin}
			{#if $BalanceCollection[coin]}
				<div class="bbMW_i d-flex flex-column bg-panels-text gap-1 p-3 flex-1 nowrap minW40 b-r z2">
					<span class="d-flex flex-row jc-between ai-c">
						<span class="bg-white br-100 d-inline-flex text-default t-6 fs75 px-1 py-1 ai-c lh-1">
							<SvgIcon coinCode={coin} size={12} />
						</span>
						{#if typeof $BalanceCollection[coin]['percentOfTotal'] != undefined}
							<span class="t-8 fs100" style="opacity:0.6">
								~{$BalanceCollection[coin]['percentOfTotal']} %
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
		{/each}
	</div>
{/if}

<style>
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
	/* .bbMW_i::before {
		content: '';
		position: absolute;
		top: 0;
		left: 0;
		width: 3px;
		height: 100%;
		z-index: 2;
		background: #ff8b0f;
		border-radius: 5px;
	} */
</style>
