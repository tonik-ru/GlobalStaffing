<script lang="ts">
	import type { PageData } from './$types';
	// import fullPageLoader from '$lib/components/loaders/FullpageLoader';
	import { bbaLoaderComponent } from '$lib/components/loaders/BBALoader.svelte';
	import DashboardLoader from '$lib/components/loaders/layouts/DashboardLoader.svelte';
	export let data: PageData;

	// fullPageLoader(true);
	bbaLoaderComponent({ open: true, identifier: 'clear' });
</script>

<DashboardLoader />
