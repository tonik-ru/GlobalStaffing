<script lang="ts">
	import Chart from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';
	import type { ChartConfiguration, ChartType, ChartOptions } from 'chart.js';
	import { Checkbox } from '$lib/services/elements';

	export let categories: string[] = [];
	export let series: number[] | {} = [];
	export let showCheckboxes = false;
	export let title: string | boolean = '';
	export let size: string = '';
	export let className: string = '';
	export let height: number = 300;
	export let borderColors: string[] = ['rgba(0, 100, 255, 1)', 'rgba(250, 150, 0, 1)', 'rgba(0, 201, 40, 1)', 'rgba(250, 230, 0, 1)', 'rgba(200, 20, 20, 1)'];
	export let borderDash: string[] = [[0, 0]];
	// export let aspectRatio: number = 2;
	export let showLabel: boolean = true;
	// export let lineOptions: ChartConfiguration['options'] | undefined = undefined;
	export let showLegend = false;
	export let showXScale = true;
	export let showYScales = true;
	export let fillLines = true;

	let refCanvas: HTMLCanvasElement;
	let seriesKeys: any = {};
	let chartJS: Chart<'line'>;
	let _baritem = Object.values(series)[Object.keys(series).findIndex((i) => i.indexOf('_bar') > -1)];
	let barMax = typeof series === 'object' && _baritem ? Math.max(..._baritem) : undefined;
	console.log('%csrclibcomponentselementsCharts.svelte:29 barMax', 'color: #007acc;', barMax);
	onMount(() => {
		init();
	});

	onDestroy(() => {
		if (chartJS) chartJS.destroy();
	});

	const init = () => {
		if (showCheckboxes && seriesKeys && Object.keys(seriesKeys).length > 1) {
			let isTrue = false;
			for (let key in seriesKeys) {
				if (seriesKeys[key]) {
					isTrue = true;
					break;
				}
			}
			if (!isTrue) {
				seriesKeys[Object.keys(seriesKeys)[0]] = true;
			}
		}

		const data = {
			categories: categories,
			series: [
				{
					name: title,
					data: series
				}
			]
		};

		let chartDataset: any = [];
		if (Array.isArray(series) && typeof series[0] === 'number') {
			seriesKeys = {};
			chartDataset.push({
				label: title && title !== 'false' ? title : '',
				data: series,
				fill: fillLines
					? {
							target: 'origin',
							above: generateGradient(borderColors[0]).gradientAbove, // Use gradient above the origin
							below: generateGradient(borderColors[0]).gradientBelow // Use gradient below the origin
						}
					: false,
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
				let type = 'line';
				if (s.indexOf('_') > -1) {
					type = s.split('_')[1];
				}

				const seriesData = series[s];
				i += 1;
				seriesKeys[s] = seriesKeys[s] ?? true;

				if (data) {
					chartDataset.push({
						label: s && s !== 'false' ? s.split('_')[0] : '',
						data: seriesData,
						type: type,
						order: type === 'line' ? 1 : 2,
						hidden: !seriesKeys[s],
						fill: fillLines
							? {
									target: 'origin',
									above: generateGradient(borderColors[i] ?? 'rgba(0, 100, 255, 1)').gradientAbove, // Use gradient above the origin
									below: generateGradient(borderColors[i] ?? 'rgba(0, 100, 255, 1)').gradientBelow // Use gradient below the origin
								}
							: false,
						borderColor: borderColors[i] ?? 'rgba(0, 100, 255, 1)',
						borderDash: borderDash[i] ?? [0, 0],
						tension: 0.3,
						max: 10000,
						backgroundColor: type === 'bar' ? borderColors[i] : undefined,
						yAxisID: type === 'bar' ? 'bar' : `y${i ?? ''}`,
						pointRadius: 0, // Hide points by default
						pointHoverRadius: 6 // Show points at this radius on hover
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
			showLabel = showLabel;
			setScales.y0 = {
				display: showYScales && (Object.keys(seriesKeys).length <= 0 || Boolean(Object.values(seriesKeys)[0])),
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
				display: showYScales && (Object.keys(seriesKeys).length <= 0 || Boolean(Object.values(seriesKeys)[1])),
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
			setScales.bar = {
				type: 'linear',
				display: showYScales && (Object.keys(seriesKeys).length <= 0 || Boolean(Object.values(seriesKeys)[2])), // TODO instead of 2 look for _bar
				position: 'right',
				ticks: {
					precision: 1,
					color: borderColors[1] ?? 'rgba(0,0,0,0.5)', // Font color for ticks
					font: {
						size: 10 // Font size for ticks
					}
				},
				max: barMax ? barMax * 3 : undefined,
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
					display: showLegend,
					labels: {
						usePointStyle: true,
						boxWidth: 6,
						boxHeight: 6
					}
				},
				tooltip: {
					backgroundColor: 'rgba(0,0,0,0.9)',
					bodySpacing: 5,
					boxPadding: 5,
					padding: 12,

					callbacks: {
						// labelColor: function (context) {
						// 	return {
						// 	};
						// }
						// // labelTextColor: function (context) {
						// // 	return '#543453';
						// // }
					}
				}
			}
			// ...lineOptions // Merge lineOptions here
		};

		if (chartJS) chartJS.destroy();

		chartJS = new Chart(refCanvas, {
			type: 'line',
			options: chartOptions,
			data: {
				labels: categories,
				datasets: chartDataset
			}
		});
	};

	let gradientAbove, gradientBelow;
	let processedColors = {};

	const generateGradient = (color: string) => {
		if (processedColors[color] === undefined) {
			const ctx = refCanvas.getContext('2d');
			let rgbColor = color?.replaceAll(' ', '') ?? color;
			let rgbColorBelow = color?.replaceAll(' ', '') ?? color;
			// add a bit of transaparency to the color
			if (rgbColor.endsWith(',1)')) {
				rgbColor = rgbColor.replace(',1)', ',0.5)');
			}
			if (rgbColorBelow.endsWith(',1)')) {
				rgbColorBelow = rgbColorBelow.replace(',1)', ',0.02)');
			}

			gradientAbove = ctx?.createLinearGradient(0, 0, 0, refCanvas.offsetHeight);
			gradientAbove?.addColorStop(0.2, rgbColor);
			gradientAbove?.addColorStop(1, rgbColorBelow);

			gradientBelow = ctx?.createLinearGradient(0, 0, 0, refCanvas.offsetHeight);
			gradientBelow?.addColorStop(0.5, rgbColorBelow);
			gradientBelow?.addColorStop(1, rgbColor);

			processedColors[color] = { gradientAbove, gradientBelow };

			return { gradientAbove, gradientBelow };
		} else {
			return processedColors[color] ?? { gradientAbove, gradientBelow };
		}
	};
</script>

<canvas bind:this={refCanvas} id="test" class="bbCharts b-r {size} {className}" {height} />

{#if showCheckboxes && seriesKeys && Object.keys(seriesKeys).length > 1}
	<div class="AlignRight pe-3 pb-1">
		<div class="d-flex gap-2 ns">
			{#each Object.keys(seriesKeys) as key, index}
				<Checkbox bgColor={borderColors[index]} text={key} size="sm" bind:checked={seriesKeys[key]} on:change={init} />
			{/each}
			<!-- <Checkbox text="USD" bgColor="rgba(0, 100, 255, 1)" size="sm" bind:checked={fiatChecked} on:check={() => handleSeries()} on:uncheck={() => handleSeries()} />
			{#if !pieSelectedLabel.startsWith('USD') && pieSelectedLabel !== 'total'}
				<Checkbox bgColor="rgba(250, 150, 0, 1)" text={pieSelectedLabel} size="sm" bind:checked={coinChecked} on:check={() => handleSeries()} on:uncheck={() => handleSeries()} />
			{/if} -->
		</div>
	</div>
{/if}

<style>
</style>
