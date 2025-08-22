<script lang="ts">
	import type { PageData } from './$types';
	import ActiveInvestments from '$lib/components/Earn/ActiveInvestments.svelte';
	import { InvestmentsUIData } from '$lib/components/Earn/services';

	export let data: PageData;
	const investmentsUIData = new InvestmentsUIData();
</script>

<ActiveInvestments />
