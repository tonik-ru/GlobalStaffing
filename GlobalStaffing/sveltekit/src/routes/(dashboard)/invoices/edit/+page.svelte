<script lang="ts">
	import type { PageData } from './$types';
	import New from '$lib/components/Invoices/new.svelte';

	export let data: PageData;
</script>

<New edit />
