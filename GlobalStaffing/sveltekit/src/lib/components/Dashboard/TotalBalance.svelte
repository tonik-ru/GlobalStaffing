<script lang="ts">
	import { BalanceView } from './services';
	import { eBalanceViewType } from '$lib/services/misc/types';

	export let account: iAccountView1;

	const balanceView = new BalanceView();
	balanceView.getBalanceTimeline(account.id, eBalanceViewType.Monthly);
</script>
