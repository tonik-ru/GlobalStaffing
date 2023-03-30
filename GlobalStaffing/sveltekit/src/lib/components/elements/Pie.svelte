<script lang="ts">
	import { PieChart } from '@toast-ui/chart';
	import { onDestroy, onMount } from 'svelte';

	export let categories: any = [],
		series: any = [],
		title = '',
		className: string = '',
		height: number = 300;

	let ref: any,
		chart: any,
		options: any = {
			series: {
				dataLabels: {
					visible: false,
				},
			},
		};

	const theme = {
		// series: {
		//     startColor: "#CCCDCF",
		//     endColor: "#11181D",
		//     borderWidth: 1,
		//     borderColor: '#ffffff',
		//     select: {
		//         color: '#fff',
		//         borderWidth: 2,
		//         borderColor: '#80CEE1',
		//     }
		// }
	};

	onMount(() => {
		if (ref) {
			let el = ref;

			const data = {
				categories: categories,
				series: series,
			};

			chart = new PieChart({ el, data, options });
		}
	});

	onDestroy(() => {
		chart.destroy();
	});
</script>

<div bind:this={ref} class="bbPie {className}" style="width:250px; height:250px" />

<style>
</style>
