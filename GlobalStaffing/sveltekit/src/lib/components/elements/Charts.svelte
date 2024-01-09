<script lang="ts">
	import Chart from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';

	export let categories: string[] = [];
	export let series: number[] = [];
	export let title: string = '';
	export let size: string = '';
	export let className: string = '';
	// export let areaChartOptions: AreaChartOptions | undefined = undefined;
	// export let width:number = 600;
	export let height: number = 300;
	// export let showPoint:boolean = false;
	// export let showLine:boolean = true;
	// export let showArea:boolean = true;
	export let showLabel: boolean = true;
	// export let showGrid:boolean = false;
	// export let chartPadding:number = 3;

	let refCanvas: HTMLCanvasElement;

	// let options: AreaChartOptions = {
	// 	chart: { title: '', width: 'auto', height: 'auto' },
	// 	plot: {
	// 		bands: []
	// 	},
	// 	xAxis: {
	// 		pointOnColumn: false,
	// 		title: { text: '' }
	// 	},
	// 	yAxis: {
	// 		title: ''
	// 		// scale: { min: 0, max: 100 }
	// 	},
	// 	legend: {
	// 		visible: false,
	// 		showCheckbox: false
	// 	},
	// 	exportMenu: {
	// 		visible: false
	// 	},
	// 	responsive: {
	// 		animation: { duration: 300 }
	// 		// rules: [
	// 		// {
	// 		//     condition: ({ width: w }) => {
	// 		//     return w <= 800;
	// 		//     },
	// 		//     options: {
	// 		//     xAxis: {
	// 		//         tick: { interval: 2 },
	// 		//         label: { interval: 2 }
	// 		//     },
	// 		//     legend: {
	// 		//         align: 'bottom'
	// 		//     }
	// 		//     }
	// 		// }
	// 		// ]
	// 	}
	// };

	// options = { ...options, ...areaChartOptions };

	let chartJS: Chart;
	onMount(() => {
		const data = {
			categories: categories,
			series: [
				{
					name: title,
					data: series
				}
			]
		};
		chartJS = new Chart(refCanvas, {
			type: 'line',
			options: {
				animation: {
					duration: 0 // Disable initial animation
				},
				plugins: {
					legend: {
						display: title ? true : false
					}
				}
			},
			data: {
				labels: categories,
				datasets: [
					{
						label: title,
						data: series,
						fill: {
							target: 'origin',
							above: 'rgb(0 141 255 / 30%)', // Area will be red above the origin
							below: 'rgb(0, 0, 255)' // And blue below the origin
						}
					}
				]
			}
		});
	});

	onDestroy(() => {
		if (chartJS) chartJS.destroy();
	});
</script>

<canvas bind:this={refCanvas} id="test" class="bbCharts {size} {className}" />

<style>
</style>
