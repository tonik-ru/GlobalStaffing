<script lang="ts">
	import { AreaChart, type AreaChartOptions } from '@toast-ui/chart';
	import '@toast-ui/chart/dist/toastui-chart.min.css';
	import { onDestroy, onMount } from 'svelte';

	export let categories: string[] = [];
	export let series: number[] = [];
	export let title: string = '';
	export let size: string = '';
	export let className: string = '';
	export let areaChartOptions: AreaChartOptions | undefined = undefined;
	// export let width:number = 600;
	export let height: number = 300;
	// export let showPoint:boolean = false;
	// export let showLine:boolean = true;
	// export let showArea:boolean = true;
	export let showLabel: boolean = true;
	// export let showGrid:boolean = false;
	// export let chartPadding:number = 3;

	let ref: HTMLDivElement;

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

	let options: AreaChartOptions = {
		chart: { title: '', width: 'auto', height: 'auto' },
		plot: {
			bands: []
		},
		xAxis: {
			pointOnColumn: false,
			title: { text: '' }
		},
		yAxis: {
			title: ''
			// scale: { min: 0, max: 100 }
		},
		legend: {
			visible: false,
			showCheckbox: false
		},
		exportMenu: {
			visible: false
		},
		responsive: {
			animation: { duration: 300 }
			// rules: [
			// {
			//     condition: ({ width: w }) => {
			//     return w <= 800;
			//     },
			//     options: {
			//     xAxis: {
			//         tick: { interval: 2 },
			//         label: { interval: 2 }
			//     },
			//     legend: {
			//         align: 'bottom'
			//     }
			//     }
			// }
			// ]
		}
	};

	options = { ...options, ...areaChartOptions };
	debugger;
	let chart: AreaChart;
	onMount(() => {
		if (ref) {
			let el = ref;

			const data = {
				categories: categories,
				series: [
					{
						name: title,
						data: series
					}
				]
			};

			chart = new AreaChart({ el, data, options });
		}
	});

	onDestroy(() => {
		if (chart) chart.destroy();
	});
</script>

<div bind:this={ref} class="bbCharts {size} {className}" style="width:100%; height:{height}px" />

<style>
</style>
