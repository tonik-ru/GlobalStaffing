<script lang="ts">
	import Chart from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';
	import type { ChartConfiguration, ChartType, ChartOptions } from 'chart.js';
	import { createEventDispatcher } from 'svelte';

	export let type: 'pie' | 'doughnut' = 'pie';
	export let data: number[] | string[];
	export let dataSuffix: string = '';
	export let labels: string[] = [];
	export let className: string = '';
	export let height: number = 300;
	export let width: number = 300;
	export let selectedLabel: string = '';
	export let selectedAmount: number = 0;
	export let cutout: number = 70;
	export let legend: boolean = false;
	export let legendPosition: 'top' | 'bottom' | 'left' | 'right' = 'top';
	export let dataColors: string[] | 'primaryBigMonochromeOther' = [];
	export let showDataLabels: boolean = false;

	const dispatch = createEventDispatcher();
	let refCanvas: HTMLCanvasElement;

	let chartJS: Chart<typeof type>;
	onMount(() => {
		if (dataColors === 'primaryBigMonochromeOther') {
			// Find the index of the biggest value
			const maxValue = Math.max(...data.map((value) => Number(value)));
			const maxIndex = data.findIndex((value) => Number(value) === maxValue);

			// Create a sorted array of indices by value (descending)
			const sortedIndices = data
				.map((value, index) => ({ value: Number(value), index }))
				.sort((a, b) => b.value - a.value)
				.map((item) => item.index);

			// Generate colors
			dataColors = data.map((value, index) => {
				if (index === maxIndex) {
					// Biggest slice gets primary blue color
					return '#2563eb';
				} else {
					// Other slices get different shades of grey
					// Darker grey for larger values, lighter grey for smaller values
					const sortPosition = sortedIndices.indexOf(index);
					const greyIntensity = 120 + sortPosition * 20; // Range from 120 to 200+
					const clampedIntensity = Math.min(200, greyIntensity); // Cap at 200 to not get too light
					const hex = clampedIntensity.toString(16).padStart(2, '0');
					return `#${hex}${hex}${hex}`;
				}
			});
		}

		const pieData = {
			labels: labels,
			datasets: [
				{
					label: '',
					data: data,
					dataSuffix: dataSuffix,
					backgroundColor: dataColors.length > 0 ? dataColors : undefined,
					hoverOffset: 21
				}
			]
		};

		const ctx = refCanvas.getContext('2d');
		document.getElementById('bbChartsPie')?.addEventListener('click', (e) => {
			// Get the clicked segment index
			const activePoints = chartJS.getElementsAtEventForMode(e, 'nearest', { intersect: true }, true);

			if (chartJS && activePoints.length > 0) {
				// Get the internal index of the slice
				const clickedIndex = activePoints[0].index;

				// Get the label and value of the clicked slice
				let label: any = '';
				if (chartJS.data.labels) {
					label = chartJS.data.labels[clickedIndex];
				}
				const value = chartJS.data.datasets[0].data[clickedIndex];

				if (selectedLabel !== label) {
					selectedLabel = label;
					selectedAmount = value;
					dispatch('click', { label, value });
				} else {
					selectedLabel = '';
					selectedAmount = 0;
					dispatch('unselect');
				}

				// // Example action: alert the value
				// alert(`Currency: ${label}, Amount in Wallet: ${value}`);
			}
		});

		// Custom plugin to draw percentage labels
		const drawLabelsPlugin = {
			id: 'drawLabels',
			afterDatasetsDraw: (chart) => {
				if (!showDataLabels) return;

				const ctx = chart.ctx;
				const dataset = chart.data.datasets[0];
				const total = dataset.data.reduce((acc, val) => acc + Number(val), 0);

				chart.getDatasetMeta(0).data.forEach((segment, index) => {
					const value = dataset.data[index];
					const percentage = Math.round((Number(value) / total) * 100);

					// Get segment center position
					const { x, y } = segment.tooltipPosition();

					// Set text properties
					ctx.fillStyle = 'white';
					ctx.font = '500 12px Arial';
					ctx.textAlign = 'center';
					ctx.textBaseline = 'middle';

					// Draw percentage text
					ctx.fillText(`${percentage}%`, x, y - 8);
				});
			}
		};

		chartJS = new Chart(refCanvas, {
			type: type,
			data: pieData,
			plugins: [drawLabelsPlugin],
			options: {
				borderWidth: 0,
				circumference: 360,
				cutout: cutout,
				animation: {
					animateScale: false,
					animateRotate: false
				},
				responsive: true, // Ensures the pie chart is responsive
				maintainAspectRatio: false, // Set to false to fill the container
				aspectRatio: 1, // Change the aspect ratio
				plugins: {
					legend: {
						display: legend,
						position: legendPosition, // Position of the legend
						labels: {
							pointStyle: 'circle',
							usePointStyle: true,
							padding: 10,
							font: {
								size: 10
							}
						}
					},
					title: {
						display: false, // Display the chart title
						text: '' // Chart title
					},
					tooltip: {
						backgroundColor: 'rgba(0,0,0,0.9)',
						bodySpacing: 5,
						boxPadding: 5,
						padding: 12,

						callbacks: {
							label: function (context) {
								let label = context.label || '';

								if (label) {
									label += ': ';
								}
								if (context.parsed !== null) {
									label += context.parsed + dataSuffix;
								}
								return label;
							}
						}
					}
				},
				layout: {
					padding: {
						top: 20,
						right: 20,
						bottom: 20,
						left: 20
					}
				}
				// onClick: function (e, item) {
				// 	console.log(item);
				// 	return 0;
				// }
			}
		});
	});

	$: if (selectedLabel) {
		console.log(selectedLabel);
		selectSliceByLabel(chartJS, selectedLabel);
	}

	onDestroy(() => {
		if (chartJS) chartJS.destroy();
	});

	function selectSliceByLabel(chart, label) {
		const dataIndex = chart?.data?.labels?.indexOf(label);
		if (dataIndex === -1) {
			chart?.setActiveElements([]);
			chart?.update();
			dispatch('unselect');
			return;
		}
		chart?.setActiveElements([
			{
				datasetIndex: 0,
				index: dataIndex // Index of "Blue" in the data array
			}
		]);

		// Update the chart to reflect the change
		chart?.update();
	}
</script>

<canvas bind:this={refCanvas} id="bbChartsPie" class="bbChartsPie type-{type} {className}" {width} {height} />

<style>
</style>
