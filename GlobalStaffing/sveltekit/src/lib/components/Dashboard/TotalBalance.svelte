<script lang="ts">
	import { BalanceView } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';
	import { Chart } from 'chart.js';

	// export let : iAccountView1;

	const balanceView = new BalanceView();
	balanceView.getTotalBalanceTimeline(eBalanceViewType.Monthly);
</script>

<!-- <Charts categories={$MinersInterface.miners.stats.data?.categories} series={$MinersInterface.miners.stats.data?.activeMinerData} height={210} /> -->
