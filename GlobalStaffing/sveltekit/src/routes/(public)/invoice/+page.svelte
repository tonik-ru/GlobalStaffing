<script lang="ts">
	import type { PageData } from './$types';
	import ViewInvoice from '../../../components/Invoices/ViewInvoice.svelte';

	export let data: PageData;
	data.wide = true;
</script>

<ViewInvoice />
