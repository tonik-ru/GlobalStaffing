<script lang="ts">
	import type { PageData } from './$types';
	import Quickbooks from '../../../../components/Transactions/Quickbooks.svelte';

	export let data: PageData;
	data.wide = true;
</script>

<Quickbooks />
