<script lang="ts">
	import type { PageData } from './$types';
	import fullPageLoader from '$lib/components/loaders/FullpageLoader';
	import DashboardLoader from '$lib/components/loaders/layouts/DashboardLoader.svelte';
	export let data: PageData;

	fullPageLoader(true);
</script>

<DashboardLoader />
