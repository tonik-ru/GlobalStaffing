<script lang="ts">
	import type { PageData } from './$types';
	import Reports from '../../../components/Reports/Reports.svelte';

	export let data: PageData;
	data.wide = true;
</script>

<Reports />
