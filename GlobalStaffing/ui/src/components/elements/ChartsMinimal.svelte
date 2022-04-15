<script lang="ts">
	import Chartist from 'chartist';
	import 'chartist/dist/chartist.min.css';
	import { onMount } from 'svelte';
	import Data from '../../services/utilities/data';
	import { device } from '../../services/utilities/general';

	export let categories = [];
	export let series = [];
	export let size: string = 'tiny';
	export let className: string = '';
	export let width: number = 80;
	export let height: number = 70;
	export let showPoint: boolean = false;
	export let showLine: boolean = true;
	export let showArea: boolean = true;
	export let showLabel: boolean = false;
	export let showGrid: boolean = false;
	export let chartPadding: number = 3;
	export let lineSmooth: number = 2;

	let ref;
	$: isFocused = false;
	let chart;
	let chartData;
	function ctPointLabels(options) {
		return function ctPointLabels(chart) {
			let tmr;
			if (chart instanceof Chartist.Line) {
				chart.on('draw', function (data) {
					chartData = data;
					// clearTimeout(tmr);
					// tmr = setTimeout(() => {
					// 	if (!data || !data.element || !data.element._node || (data.series != undefined && data.series.processed)) return;
					// 	let ta = data.element._node.closest('.bbChartsMin').querySelector('.bbChartsMin_ta');
					// 	for (let i in data.series.data) {
					// 		ta.innerHTML += `<div data-t="<span class='t-6 fs90 db clear'>${data.series.data[i]} TH</span><span class='t-4 fs80 db clear'>${categories[i]}</span>"></div>`;
					// 	}
					// 	data.series.processed = true;
					// }, 300);
				});
			}
		};
	}
	onMount(() => {
		if (ref) {
			let el = ref;
			var data = {
				labels: categories,
				series: [
					{
						data: series,
					},
				],
			};

			var options = {
				showPoint: showPoint,
				showLine: showLine,
				showArea: showArea,
				fullWidth: true,
				fullHeight: true,
				showLabel: showLabel,
				axisX: {
					showGrid: showGrid,
					showLabel: showLabel,
					offset: 0,
				},
				axisY: {
					showGrid: showGrid,
					showLabel: showLabel,
					offset: 0,
				},
				chartPadding: chartPadding,
				// low: 100,
				stretch: true,
				lineSmooth:
					lineSmooth > 0
						? Chartist.Interpolation.simple({
								divisor: lineSmooth,
								fillHoles: false,
						  })
						: false,
				plugins: [ctPointLabels({})],
			};

			var responsiveOptions = [
				// [
				//   "screen and (min-width: 641px) and (max-width: 1024px)",
				//   {
				//     showPoint: false,
				//     axisX: {
				//       labelInterpolationFnc: function (value) {
				//         return "Week " + value;
				//       },
				//     },
				//   },
				// ],
				// [
				//   "screen and (max-width: 640px)",
				//   {
				//     showLine: false,
				//     axisX: {
				//       labelInterpolationFnc: function (value) {
				//         return "W" + value;
				//       },
				//     },
				//   },
				// ],
			];

			chart = new Chartist.Line(el, data, options);

			setTimeout(() => {
				chart.detach();
			}, 1000);
		}
	});

	const handleFocus = () => {
		isFocused = true;
	};
	const handleBlur = () => {
		isFocused = false;
	};
</script>

<div bind:this={ref} class="bbChartsMin {size} {className}" style="width:{width}px;height:{height}px;" on:mouseenter={handleFocus} on:mouseleave={handleBlur}>
	<div class="bbChartsMin_ta d-flex flex-row gap-0">
		{#if $device.desktop && isFocused && chartData && chartData.element && chartData.element._node && chartData.series}
			{#each chartData.series.data as serie, i}
				<div data-t="<span class='t-6 fs90 db clear'>${serie} TH</span><span class='t-4 fs80 db clear'>${categories[i]}</span>" />
			{/each}
		{/if}
	</div>
</div>

<style>
	.bbChartsMin {
		position: relative;
	}
	.bbChartsMin_ta {
		width: 100%;
		height: 100%;
		position: absolute;
		z-index: 2;
		top: 0;
		left: 0;
		right: 0;
		bottom: 0;
	}
	:global(.bbChartsMin_ta > div) {
		flex: 1;
		flex-grow: 1;
	}
	/* .bbChartsMin.tiny:before {
		content: '';
		position: absolute;
		bottom: 0;
		left: 0;
		width: 100%;
		height: 22px;
		background: linear-gradient(0deg, rgba(255, 255, 255, 1) 10%, rgba(255, 255, 255, 0) 100%);
		z-index: 10;
	} */
	:global(.bbChartsMin svg) {
		width: 100%;
		height: 100%;
	}
	:global(.bbChartsMin.tiny svg .ct-line) {
		stroke-width: 1px !important;
	}
	:global(.bbChartsMin.tiny svg .ct-point) {
		stroke-width: 4px !important;
	}
	:global(.ct-chart-line) {
		display: table !important;
		vertical-align: middle;
	}
	:global(.ct-series-a .ct-area, .ct-series-a .ct-slice-donut-solid, .ct-series-a .ct-slice-pie) {
		fill: var(--bba-primary);
	}
	:global(.ct-series-a .ct-bar, .ct-series-a .ct-line, .ct-series-a .ct-point, .ct-series-a .ct-slice-donut) {
		stroke: var(--bba-primary);
	}
</style>
