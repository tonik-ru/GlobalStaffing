<script lang="ts">
	import Chart from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';
	import type { ChartConfiguration, ChartType, ChartOptions } from 'chart.js';
	import { createEventDispatcher } from 'svelte';

	export let type: 'pie' | 'doughnut' = 'pie';
	export let data: number[];
	export let dataSuffix: string = '';
	export let labels: string[] = [];
	export let className: string = '';
	export let height: number = 300;
	export let width: number = 300;
	export let selectedLabel: string = '';
	export let selectedAmount: number = 0;
	export let cutout: number = 70;

	const dispatch = createEventDispatcher();
	let refCanvas: HTMLCanvasElement;

	let chartJS: Chart<typeof type>;
	onMount(() => {
		const pieData = {
			labels: labels,
			datasets: [
				{
					label: '',
					data: data,
					dataSuffix: dataSuffix,
					// backgroundColor: ['rgb(255, 99, 132)', 'rgb(54, 162, 235)', 'rgb(255, 205, 86)'],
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

		chartJS = new Chart(refCanvas, {
			type: type,
			data: pieData,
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
						display: false,
						position: 'top' // Position of the legend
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
		debugger;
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
