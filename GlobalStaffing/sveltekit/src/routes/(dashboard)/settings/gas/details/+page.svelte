<script lang="ts">
	import type { PageData } from './$types';

	import BillingDetails from '$lib/components/Settings/BillingDetails.svelte';

	export let data: PageData;
</script>

<BillingDetails />
