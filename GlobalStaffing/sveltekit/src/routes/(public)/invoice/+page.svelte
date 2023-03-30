<script lang="ts">
	import type { PageData } from './$types';
	import ViewInvoice from '$lib/components/Invoices/ViewInvoice.svelte';

	export let data: PageData;
</script>

<ViewInvoice />
