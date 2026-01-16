<script lang="ts">
	import type { PageData } from './$types';
	import { TransactionsInterface } from '$lib/components/Transactions/services';
	import WalletsDropDown from '$lib/components/Transactions/elements/WalletsDropDown.svelte';
	import Credits from '$lib/components/Transactions/Credits.svelte';
	export let data: PageData;
</script>

<div class="row g-1 mb-3 w-full!" style="max-width:1000px;">
	<div class="col-lg-4 col-12">
		<WalletsDropDown label="Wallets" required multiSelect bind:dataStore={$TransactionsInterface} />
	</div>
</div>
<Credits />
