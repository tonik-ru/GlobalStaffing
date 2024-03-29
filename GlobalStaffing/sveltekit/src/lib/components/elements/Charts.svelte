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
	export let aspectRatio: number = 2;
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

		const ctx = refCanvas.getContext('2d');
		const gradientAbove = ctx?.createLinearGradient(0, 0, 0, refCanvas.offsetHeight);
		gradientAbove?.addColorStop(0.2, 'rgba(0, 100, 255, 0.25)');
		gradientAbove?.addColorStop(1, 'rgba(0, 150, 255, 0.05)');

		const gradientBelow = ctx?.createLinearGradient(0, 0, 0, refCanvas.offsetHeight);
		gradientBelow?.addColorStop(0.5, 'rgba(0, 150, 255, 0.1)');
		gradientBelow?.addColorStop(1, 'rgba(0, 100, 255, 0.25)');

		chartJS = new Chart(refCanvas, {
			type: 'line',
			options: {
				responsive: true,
				interaction: {
					mode: 'index',
					intersect: false
				},
				animation: {
					duration: 0 // Disable initial animation
				},
				aspectRatio: aspectRatio,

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
							above: gradientAbove, // Use gradient above the origin
							below: gradientBelow // Use gradient below the origin
						},
						pointRadius: 0, // Hide points by default
						pointHoverRadius: 8 // Show points at this radius on hover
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
