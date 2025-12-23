<script lang="ts">
	import Chart from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';
	import type { ChartConfiguration, ChartType, ChartOptions } from 'chart.js';
	import { createEventDispatcher } from 'svelte';
	import { FormatString } from '$services/utilities/format';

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
	export let seriesDisplayFormat: 'currency' | 'number' | 'percentage' | '' = '';
	export let gradients: boolean = false;
	export let padding = {
		top: 20,
		right: 20,
		bottom: 20,
		left: 20
	};

	const dispatch = createEventDispatcher();
	let refCanvas: HTMLCanvasElement;
	let clickHandler: ((e: MouseEvent) => void) | undefined = undefined;
	let mouseEnterHandler: (() => void) | undefined = undefined;
	let mouseLeaveHandler: (() => void) | undefined = undefined;
	let tooltipEl: HTMLDivElement;

	let chartJS: Chart;

	function externalTooltipHandler(context) {
		const { chart, tooltip } = context;

		if (!tooltipEl) return;

		if (tooltip.opacity === 0) {
			tooltipEl.style.opacity = '0';
			return;
		}

		if (tooltip.body) {
			const titleLines = tooltip.title || [];
			const bodyLines = tooltip.body.map((b) => b.lines);

			let innerHtml = '<div>';

			titleLines.forEach((title) => {
				innerHtml += '<div style="font-weight: 600; margin-bottom: 4px;">' + title + '</div>';
			});

			bodyLines.forEach((body, i) => {
				const colors = tooltip.labelColors[i];
				const style = 'background:' + colors.backgroundColor + '; border-color:' + colors.borderColor + '; width: 10px; height: 10px; display: inline-block; margin-right: 8px; border-radius: 50%;';
				const span = '<span style="' + style + '"></span>';
				innerHtml += '<div style="display: flex; align-items: center;">' + span + body + '</div>';
			});

			innerHtml += '</div>';

			tooltipEl.innerHTML = innerHtml;
		}

		const canvasRect = chart.canvas.getBoundingClientRect();

		tooltipEl.style.opacity = '1';
		tooltipEl.style.left = canvasRect.left + tooltip.caretX + 'px';
		tooltipEl.style.top = canvasRect.top + tooltip.caretY + 'px';
	}

	function initChart() {
		if (!refCanvas || chartJS) return;
		if (!data || data.length === 0 || !labels || labels.length === 0) return;

		let processedColors = dataColors;
		if (dataColors === 'primaryBigMonochromeOther') {
			const maxValue = Math.max(...data.map((value) => Number(value)));
			const maxIndex = data.findIndex((value) => Number(value) === maxValue);

			const sortedIndices = data
				.map((value, index) => ({ value: Number(value), index }))
				.sort((a, b) => b.value - a.value)
				.map((item) => item.index);

			const borderColors: string[] = new Array(data.length);

			processedColors = data.map((value, index) => {
				if (index === maxIndex) {
					borderColors[index] = '#2563eb';
					return '#2563eb';
				} else {
					const sortPosition = sortedIndices.indexOf(index);
					const greyIntensity = 120 + sortPosition * (80 / (data.length - 1));
					const clampedIntensity = Math.min(200, greyIntensity);
					const hex = Math.round(clampedIntensity).toString(16).padStart(2, '0');
					const greyColor = `#${hex}${hex}${hex}`;
					borderColors[index] = greyColor;
					return greyColor;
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
					backgroundColor: Array.isArray(processedColors) && processedColors.length > 0 ? processedColors : undefined,
					hoverOffset: 21,
					spacing: 0
				}
			]
		};

		const ctx = refCanvas.getContext('2d');
		clickHandler = (e: MouseEvent) => {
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
					selectedAmount = Number(value);
					dispatch('click', { label, value });
				} else {
					selectedLabel = '';
					selectedAmount = 0;
					dispatch('unselect');
				}

				// // Example action: alert the value
				// alert(`Currency: ${label}, Amount in Wallet: ${value}`);
			}
		};

		// Custom plugin to draw percentage labels
		const drawLabelsPlugin = {
			id: 'drawLabels',
			afterDatasetsDraw: (chart) => {
				if (!showDataLabels) return;

				const ctx = chart.ctx;
				const dataset = chart.data.datasets[0];
				const meta = chart.getDatasetMeta(0);

				// Get legend items to check visibility
				const legendItems = chart.legend.legendItems || [];

				// Calculate total for visible segments only
				let visibleTotal = 0;
				meta.data.forEach((segment, index) => {
					const legendItem = legendItems[index];
					const isVisible = legendItem ? !legendItem.hidden : true;
					if (isVisible) {
						visibleTotal += Number(dataset.data[index]);
					}
				});

				// Only draw labels for visible segments
				meta.data.forEach((segment, index) => {
					const legendItem = legendItems[index];
					const isVisible = legendItem ? !legendItem.hidden : true;

					// Skip if segment is hidden via legend
					if (!isVisible) return;

					const value = dataset.data[index];
					const percentage = Math.round((Number(value) / visibleTotal) * 100);

					// Skip if percentage is 0 or NaN
					if (!percentage || isNaN(percentage)) return;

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

		// Custom plugin to draw gradient overlay
		const gradientOverlayPlugin = {
			id: 'gradientOverlay',
			afterDatasetsDraw: (chart) => {
				if (!gradients) return;

				const ctx = chart.ctx;
				const chartArea = chart.chartArea;

				// Calculate center and radius
				const centerX = (chartArea.left + chartArea.right) / 2;
				const centerY = (chartArea.top + chartArea.bottom) / 2;
				const radius = Math.min((chartArea.right - chartArea.left) / 2, (chartArea.bottom - chartArea.top) / 2);

				// Create radial gradient
				const gradient = ctx.createRadialGradient(centerX, centerY, 0, centerX, centerY, radius);
				gradient.addColorStop(0, 'rgba(255, 255, 255, 0.2)'); // Light white at center
				gradient.addColorStop(0.7, 'rgba(255, 255, 255, 0.05)'); // Fade to lighter
				gradient.addColorStop(1, 'rgba(255, 255, 255, 0)'); // Transparent at edges

				// Save current state
				ctx.save();

				// Create circular clipping path to match the pie chart
				ctx.beginPath();
				ctx.arc(centerX, centerY, radius, 0, 2 * Math.PI);
				ctx.clip();

				// Fill with gradient
				ctx.fillStyle = gradient;
				ctx.fillRect(chartArea.left, chartArea.top, chartArea.right - chartArea.left, chartArea.bottom - chartArea.top);

				// Restore state
				ctx.restore();
			}
		};

		chartJS = new Chart(refCanvas, {
			type: type,
			data: pieData,
			plugins: [drawLabelsPlugin, gradientOverlayPlugin],
			options: {
				borderWidth: 0,
				circumference: 360,
				cutout: cutout,
				animation: {
					animateScale: false,
					animateRotate: false
				},
				responsive: false,
				maintainAspectRatio: true,
				aspectRatio: 1,
				plugins: {
					legend: {
						display: legend,
						position: legendPosition, // Position of the legend
						labels: {
							pointStyle: 'circle',
							usePointStyle: true,
							padding: 8,
							font: {
								size: 9
							},
							pointStyleWidth: 7,
							boxWidth: 5,
							boxHeight: 5
						}
					},
					title: {
						display: false, // Display the chart title
						text: '' // Chart title
					},
					tooltip: {
						enabled: false,
						position: 'average',
						external: externalTooltipHandler,
						callbacks: {
							label: function (context) {
								let label = context.label || '';

								if (label) {
									label += ': ';
								}
								if (context.parsed !== null) {
									if (seriesDisplayFormat === 'currency') {
										label += FormatString.Currency(context.parsed);
									} else if (seriesDisplayFormat === 'number') {
										label += context.parsed + (dataSuffix ? ' ' + dataSuffix : '');
									} else if (seriesDisplayFormat === 'percentage') {
										label += context.parsed + '%';
									} else {
										label += context.parsed + dataSuffix;
									}
								}
								return label;
							}
						}
					}
				},
				layout: {
					padding: padding
				}
				// onClick: function (e, item) {
				// 	console.log(item);
				// 	return 0;
				// }
			}
		} as any);

		mouseEnterHandler = () => {
			if (chartJS?.data?.datasets?.[0]) {
				(chartJS.data.datasets[0] as any).spacing = 1;
				chartJS.update('none');
			}
		};

		mouseLeaveHandler = () => {
			if (chartJS?.data?.datasets?.[0]) {
				(chartJS.data.datasets[0] as any).spacing = 0;
				chartJS.update('none');
			}
		};

		refCanvas?.addEventListener('click', clickHandler);
		refCanvas?.addEventListener('mouseenter', mouseEnterHandler);
		refCanvas?.addEventListener('mouseleave', mouseLeaveHandler);
	}

	onMount(() => {
		initChart();
	});

	$: if (data && labels && data.length > 0 && labels.length > 0) {
		if (!chartJS && refCanvas) {
			initChart();
		} else if (chartJS) {
			chartJS.data.labels = labels;
			if (chartJS.data.datasets?.[0]) {
				(chartJS.data.datasets[0].data as any) = data as any;
			}
			chartJS.update();
		}
	}

	$: if (selectedLabel) {
		console.log(selectedLabel);
		selectSliceByLabel(chartJS, selectedLabel);
	}

	onDestroy(() => {
		if (clickHandler && refCanvas) {
			refCanvas.removeEventListener('click', clickHandler);
		}
		if (mouseEnterHandler && refCanvas) {
			refCanvas.removeEventListener('mouseenter', mouseEnterHandler);
		}
		if (mouseLeaveHandler && refCanvas) {
			refCanvas.removeEventListener('mouseleave', mouseLeaveHandler);
		}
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

<div class="pie-chart-wrapper relative">
	<canvas bind:this={refCanvas} class="bbChartsPie type-{type} {className}" {width} {height} style="width: {width}px; height: {height}px;" />
	<div bind:this={tooltipEl} class="chart-tooltip" />
</div>

<style>
	.pie-chart-wrapper {
		display: inline-block;
		position: relative;
		overflow: visible !important;
	}
	.pie-chart-wrapper :global(canvas) {
		display: block;
	}
	.chart-tooltip {
		position: fixed;
		background: rgba(0, 0, 0, 0.9);
		color: white;
		border-radius: 4px;
		padding: 12px;
		pointer-events: none;
		opacity: 0;
		transition: opacity 0.2s ease;
		font-size: 12px;
		line-height: 1.5;
		z-index: 9999;
		transform: translate(-50%, -100%);
		margin-top: -10px;
		white-space: nowrap;
		box-shadow: 0 4px 6px rgba(0, 0, 0, 0.3);
	}
</style>
