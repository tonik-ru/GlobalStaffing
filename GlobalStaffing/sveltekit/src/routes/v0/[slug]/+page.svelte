<script lang="ts">
	import type { PageData } from './$types';
	import { Fullpageloader } from '../../../services/loaders';
	import { LOCATION_API } from '../../../services/utilities/urls';
	import { route } from '../../../services/utilities/stores';

	export let data: PageData;

	$: headerH = 117;
	$: url = data.slug ? data.slug + ($route.params.date ? '?date=' + $route.params.date : '') : '';

	const handleLoad = () => {
		Fullpageloader(false);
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
