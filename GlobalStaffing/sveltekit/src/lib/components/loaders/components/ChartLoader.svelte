<script lang="ts">
	import ContentLoader from '../ContentLoader.svelte';
	import Charts from '$components/elements/Charts.svelte';
	import { tweened } from 'svelte/motion';

	export let height = 300;

	$: tweenedSeries = [500, 950, 1100, 1050, 1200, 1150, 1300, 1250, 1400, 1350];
	// setInterval(() => {
	// 	tweenedSeries = [
	// 		500 + Math.random() * 100,
	// 		950 + Math.random() * 100,
	// 		1100 + Math.random() * 100,
	// 		1050 + Math.random() * 100,
	// 		1200 + Math.random() * 100,
	// 		1150 + Math.random() * 100,
	// 		1300 + Math.random() * 100,
	// 		1250 + Math.random() * 100,
	// 		1400 + Math.random() * 100,
	// 		1350 + Math.random() * 100
	// 	];
	// }, 300);

	const handleTimelineCategories = () => {
		const categories = ['Aug 1', 'Aug 2', 'Aug 3', 'Aug 4', 'Aug 5', 'Aug 6', 'Aug 7', 'Aug 8', 'Aug 9', 'Aug 10'];
		return categories;
	};
</script>

<div class="cLoad dt disabled relative w-full!">
	<ContentLoader {height} width="100%" className="absolute opacity-100!" />
	{#key tweenedSeries}
		<Charts
			id="chartloader-01"
			{height}
			width="100%"
			dataColors="primaryBigMonochromeOther"
			showXScale={false}
			singleScale
			responsive={true}
			series={tweenedSeries}
			categories={handleTimelineCategories()}
		/>
	{/key}
</div>
