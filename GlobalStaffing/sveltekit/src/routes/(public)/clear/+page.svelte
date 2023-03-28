<script lang="ts">
	import type { PageData } from './$types';
	import fullPageLoader from '../../../components/loaders/FullpageLoader';
	import DashboardLoader from '../../../components/loaders/layouts/DashboardLoader.svelte';
	export let data: PageData;

	fullPageLoader(true);
</script>

<DashboardLoader />
