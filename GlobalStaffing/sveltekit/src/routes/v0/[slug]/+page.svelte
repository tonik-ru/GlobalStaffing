<script lang="ts">
	import type { PageData } from './$types';
	import { LOCATION_API } from '$lib/services/utilities/urls';
	// import fullPageLoader from '$lib/components/loaders/FullpageLoader';
	import { bbaLoaderComponent } from '$lib/components/loaders/BBALoader.svelte';
	import { route } from '$lib/services/utilities/stores';

	export let data: PageData;

	$: headerH = 117;
	$: url = data.slug ? data.slug + ($route.params.dates ? '?date=' + $route.params.date : '') : '';

	const handleLoad = () => {
		// fullPageLoader(false);
		bbaLoaderComponent({ open: false, identifier: 'embed' });
	};
</script>

<embed
	on:load={handleLoad}
	type="text/html"
	src="{LOCATION_API}/{url}"
	width="1000"
	height="1000"
	style="width:100vw !important; height:calc(100vh - {headerH}px) !important; position:fixed; top:{headerH}px; left:0;"
/>
