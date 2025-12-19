<script lang="ts">
	import type { PageData } from './$types';
	import { TransactionsInterface } from '$lib/components/Transactions/services';
	import WalletsDropDown from '$lib/components/Transactions/elements/WalletsDropDown.svelte';
	import Credits from '$lib/components/Transactions/Credits.svelte';
	export let data: PageData;
</script>

<div class="row w-full! mb-3 g-1" style="max-width:1000px;">
	<div class="col-12 col-lg-4">
		<WalletsDropDown label="Wallets" required multiSelect bind:dataStore={$TransactionsInterface} />
	</div>
</div>
<Credits />
