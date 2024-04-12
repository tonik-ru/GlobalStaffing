<script lang="ts">
	import Chart from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';
	import type { ChartConfiguration, ChartType, ChartOptions } from 'chart.js';

	export let categories: string[] = [];
	export let series: number[] | {} = [];
	export let title: string | boolean = '';
	export let size: string = '';
	export let className: string = '';
	export let height: number = 300;
	// export let aspectRatio: number = 2;
	export let showLabel: boolean = true;
	// export let lineOptions: ChartConfiguration['options'] | undefined = undefined;
	export let showLegend = false;
	export let showXScale = true;
	export let showYScales = true;

	let refCanvas: HTMLCanvasElement;

	let chartJS: Chart<'line'>;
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
		gradientAbove?.addColorStop(0.2, 'rgba(0, 100, 255, 0.4)');
		gradientAbove?.addColorStop(1, 'rgba(0, 150, 255, 0.02)');

		const gradientBelow = ctx?.createLinearGradient(0, 0, 0, refCanvas.offsetHeight);
		gradientBelow?.addColorStop(0.5, 'rgba(0, 150, 255, 0.02)');
		gradientBelow?.addColorStop(1, 'rgba(0, 100, 255, 0.4)');

		let chartDataset: any = [];
		if (Array.isArray(series) && typeof series[0] === 'number') {
			chartDataset.push({
				label: title && title !== 'false' ? title : '',
				data: series,
				fill: {
					target: 'origin',
					above: gradientAbove, // Use gradient above the origin
					below: gradientBelow // Use gradient below the origin
				},

				tension: 0.4,
				yAxisID: `y`,
				pointRadius: 0, // Hide points by default
				pointHoverRadius: 8 // Show points at this radius on hover
			});
		} else if (typeof series === 'object') {
			const array = Object.keys(series);
			let i = -1;
			for (let s of array) {
				const seriesData = series[s];

				i += 1;
				if (data) {
					chartDataset.push({
						label: s && s !== 'false' ? s : '',
						data: seriesData,
						fill: {
							target: 'origin',
							above: gradientAbove, // Use gradient above the origin
							below: gradientBelow // Use gradient below the origin
						},

						tension: 0.4,
						yAxisID: `y${i ?? ''}`,
						pointRadius: 0, // Hide points by default
						pointHoverRadius: 8 // Show points at this radius on hover
					});
				}
			}
		}

		let setScales: ChartOptions['scales'] = {
			x: {
				display: showXScale,
				ticks: {
					precision: 0,
					color: 'rgba(0,0,0,0.5)', // Font color for ticks
					font: {
						size: 10 // Font size for ticks
					}
				},
				grid: { color: 'rgba(0,0,0,0.05)' }
			}
		};

		if (chartDataset.length > 1) {
			showLabel = true;
			setScales.y0 = {
				display: showYScales,
				ticks: {
					precision: 0,
					color: 'rgba(0,0,0,0.5)', // Font color for ticks
					font: {
						size: 10 // Font size for ticks
					}
				},
				grid: { color: 'rgba(0,0,0,0.05)' }
			};
			setScales.y1 = {
				type: 'linear',
				display: showYScales,
				position: 'right',
				ticks: {
					precision: 0,
					color: 'rgba(0,0,0,0.5)', // Font color for ticks
					font: {
						size: 10 // Font size for ticks
					}
				},
				grid: {
					drawOnChartArea: false,
					color: 'rgba(0,0,0,0.05)'
				}
			};
		} else {
			showLabel = false;
		}

		// console.log(lineOptions);
		let chartOptions: ChartConfiguration['options'] = {
			responsive: true,
			interaction: {
				mode: 'index',
				intersect: false
			},
			borderWidth: 1,
			ticks: {
				precision: 0,
				color: 'rgba(0,0,0,0.5)', // Font color for ticks
				font: {
					size: 10 // Font size for ticks
				}
			},
			grid: { color: 'rgba(0,0,0,0.05)' },
			scales: setScales,
			animation: {
				duration: 0
			},

			plugins: {
				legend: {
					display: showLabel && showLegend,
					labels: {
						usePointStyle: true,
						boxWidth: 6,
						boxHeight: 6
					}
				}
			}
			// ...lineOptions // Merge lineOptions here
		};

		chartJS = new Chart(refCanvas, {
			type: 'line',
			options: chartOptions,
			data: {
				labels: categories,
				datasets: chartDataset
			}
		});
	});

	onDestroy(() => {
		if (chartJS) chartJS.destroy();
	});
</script>

<canvas bind:this={refCanvas} id="test" class="bbCharts b-r {size} {className}" {height} />

<style>
</style>
