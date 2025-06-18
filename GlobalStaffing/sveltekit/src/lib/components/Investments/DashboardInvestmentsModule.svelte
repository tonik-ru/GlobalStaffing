<script lang="ts">
	import { InvestmentsServices, ActiveInvestmentsStore } from './services';
	import { onMount } from 'svelte';
	import Button from '$components/elements/Button.svelte';
	import ContentLoader from '$components/loaders/ContentLoader.svelte';
	import { FlexParent } from '$services/elements';
	import { FormatString } from '$services/utilities/format';
	import { calculatePercentDifference } from '$services/utilities/math';
	import PNLText from './components/PNLText.svelte';
	let isMounted = false;
	const investmentsServices = new InvestmentsServices();

	onMount(async () => {
		await investmentsServices.getInvestPositions({});
		isMounted = true;
	});
</script>

<div class="d-flex flex-column gap-2 mb-3 w100">
	<div class="d-flex flex-row gap-2 jc-between ai-c">
		<span class="t-6">Investments</span>
		<Button text="Manage" size="xs" kind="default round" />
	</div>
	{#if isMounted}
		<div class="d-flex flex-column bg-frame b-r ss">
			<div class="d-flex flex-row w100 bb-1 b-light">
				<div class="d-flex flex-column ai-c jc-c flex-1 gap-2 p-3">
					<span class="t-5 text-neutral fs90 lh-1 mb-1">Active</span>
					<span class="t-6 fs100 lh-1">
						{$ActiveInvestmentsStore.activeOffers.length}
					</span>
				</div>
				<div class="d-flex flex-column ai-c jc-c flex-1 gap-2">
					<span class="t-5 text-neutral fs90 lh-1 mb-1">Balance</span>
					<span class="t-6 fs100 lh-1">
						{FormatString.Currency($ActiveInvestmentsStore.todayBalanceFiat)}
					</span>
				</div>
				<div class="d-flex flex-column ai-c jc-c flex-1 gap-2">
					<span class="t-5 text-neutral fs90 lh-1 mb-1">PnL 1D</span>
					<span class="t-6 fs100 lh-1">
						<PNLText showIcon previousValue={$ActiveInvestmentsStore.yesterdayBalanceFiat} currentValue={$ActiveInvestmentsStore.todayBalanceFiat} />
					</span>
				</div>
			</div>
		</div>
	{:else}
		<ContentLoader height="160" width="100%" />
	{/if}
</div>
