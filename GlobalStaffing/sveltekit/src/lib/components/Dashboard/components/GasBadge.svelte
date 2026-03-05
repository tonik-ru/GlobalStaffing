<script lang="ts">
	import { SvgIcon } from '$services/elements';
	import { device } from '$services/utilities/general';
	import { onMount, onDestroy } from 'svelte';
	import { GasBalancesInterface } from '$components/Dashboard/services';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import { FormatString } from '$services/utilities/format';
	import { accountInformation } from '$services/utilities/stores';
	import { escrow } from '$services/utilities/stores';

	export let style = '';
	export let className = '';
	export let appID = 0;
	export let balanceFiat = 0;
	export let balanceCoin = 0;
	export let showAll = false;

	let ref: HTMLSpanElement;
	let tippyInstance: any;

	const initTippy = (node: HTMLSpanElement, balance: iGasBalance) => {
		if ($device.desktop) {
			import('tippy.js').then(({ default: tippy }) => {
				tippyInstance = tippy(node, {
					allowHTML: true,
					content: `<span class="t-6">Gas Balance</span><br>
					<span class="fs90">Fiat Value: ${FormatString.Currency(balance.fiatBalance)}</span><br>
					<span class="fs90">Coin Amount: ${FormatString.Currency(balance.coinBalance, { forceCrypto: true, currency: balance.network })}</span>`
				});
			});
		}

		return {
			update(newBalance: iGasBalance) {
				if (tippyInstance && $device.desktop) {
					tippyInstance.setContent(`<span class="t-6">Gas Balance</span><br>
					<span class="fs90">Fiat Value: ${FormatString.Currency(newBalance.fiatBalance)}</span><br>
					<span class="fs90">Coin Amount: ${FormatString.Currency(newBalance.coinBalance, { forceCrypto: true, currency: newBalance.network })}</span>`);
				}
			},
			destroy() {
				if (tippyInstance) {
					tippyInstance.destroy();
				}
			}
		};
	};
</script>

<span bind:this={ref} class="text-default t-6 lh-1 ns relative flex flex-row items-center justify-start {className}" {style}>
	<SvgIcon icon="gas" className="text-muted" size={10} />
	{#if $GasBalancesInterface?.[appID] && $GasBalancesInterface[appID].status === 'pending'}
		<span style="padding-left:3px;">
			<ContentLoader width={25} height={11} />
		</span>
	{:else if $GasBalancesInterface?.[appID] && $GasBalancesInterface[appID].success === true}
		<span class="text-muted t-6 lh-1 fs90" style="padding-left:3px;" use:initTippy={$GasBalancesInterface[appID]}>
			{FormatString.Currency($GasBalancesInterface[appID].fiatBalance)}
			{#if showAll}
				<span class="text-muted t-4 lh-1 fs90" style="padding-left:3px;">
					({FormatString.Currency($GasBalancesInterface[appID].coinBalance, { forceCrypto: true, currency: $GasBalancesInterface[appID].network })})
				</span>
			{/if}
		</span>
	{:else}
		<span class="text-muted t-6 lh-1 fs90" style="padding-left:3px;">
			{#if $escrow}
				{FormatString.Currency($escrow)}
			{:else}
				{FormatString.Currency($accountInformation.replenishGasWalletBalanceFiat)}
			{/if}
		</span>
	{/if}
</span>
