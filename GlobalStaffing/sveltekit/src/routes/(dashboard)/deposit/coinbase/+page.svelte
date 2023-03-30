<script lang="ts">
	import type { PageData } from './$types';
	import CoinbaseDeposit from '$lib/components/Desposit/CoinbaseDeposit.svelte';

	export let data: PageData;
</script>

<CoinbaseDeposit />
