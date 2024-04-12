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
	export let borderColors: string[] = ['rgba(0, 100, 255, 1)', 'rgba(250, 150, 0, 1)', 'rgba(120, 250, 0, 1)', 'rgba(250, 230, 0, 1)', 'rgba(200, 20, 20, 1)'];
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

		const generateGradient = (color: string) => {
			const ctx = refCanvas.getContext('2d');
			let rgbColor = color?.replaceAll(' ', '') ?? color;
			// add a bit of transaparency to the color
			if (rgbColor.endsWith(',1)')) {
				rgbColor = rgbColor.replace(',1)', ',0.5)');
			}
			console.log(rgbColor);
			const gradientAbove = ctx?.createLinearGradient(0, 0, 0, refCanvas.offsetHeight);
			gradientAbove?.addColorStop(0.2, rgbColor);
			gradientAbove?.addColorStop(1, 'rgba(0, 150, 255, 0.02)');

			const gradientBelow = ctx?.createLinearGradient(0, 0, 0, refCanvas.offsetHeight);
			gradientBelow?.addColorStop(0.5, 'rgba(0, 150, 255, 0.02)');
			gradientBelow?.addColorStop(1, rgbColor);

			return { gradientAbove, gradientBelow };
		};

		let chartDataset: any = [];
		if (Array.isArray(series) && typeof series[0] === 'number') {
			chartDataset.push({
				label: title && title !== 'false' ? title : '',
				data: series,
				fill: {
					target: 'origin',
					above: generateGradient(borderColors[0]).gradientAbove, // Use gradient above the origin
					below: generateGradient(borderColors[0]).gradientBelow // Use gradient below the origin
				},
				borderColor: borderColors[0],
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
							above: generateGradient(borderColors[i] ?? 'rgba(0, 100, 255, 1)').gradientAbove, // Use gradient above the origin
							below: generateGradient(borderColors[i] ?? 'rgba(0, 100, 255, 1)').gradientBelow // Use gradient below the origin
						},
						borderColor: borderColors[i] ?? 'rgba(0, 100, 255, 1)',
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
					precision: 1,
					color: 'rgba(150,150,150,0.5)', // Font color for ticks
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
					precision: 1,
					color: borderColors[0] ?? 'rgba(0,0,0,0.5)', // Font color for ticks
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
					precision: 1,
					color: borderColors[1] ?? 'rgba(0,0,0,0.5)', // Font color for ticks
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
