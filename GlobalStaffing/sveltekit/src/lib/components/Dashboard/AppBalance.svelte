<script lang="ts">
	import { BalanceView } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';

	export let account: iAccountView1;

	const balanceView = new BalanceView();
	balanceView.getAppBalanceTimeline(account.id, eBalanceViewType.HourlyCandles);
</script>
