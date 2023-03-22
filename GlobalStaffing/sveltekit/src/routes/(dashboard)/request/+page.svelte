<script lang="ts">
	import type { PageData } from './$types';
	import Invoices from '../../../components/Invoices/Invoices.svelte';

	export let data: PageData;
	data.wide = true;
</script>

<Invoices />
