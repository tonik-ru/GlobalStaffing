<script lang="ts">
	// import Chartist from 'chartist';
	// import 'chartist/dist/chartist.min.css';
	import { BarChart, Interpolation } from 'chartist';
	import { onMount } from 'svelte';
	import { device } from '$lib/services/utilities/general';

	export let categories: any = [],
		series: any = [],
		size: string = 'tiny',
		className: string = '',
		width: number = 80,
		height: number = 70,
		showPoint: boolean = false,
		showLine: boolean = true,
		showArea: boolean = true,
		showLabel: boolean = false,
		showGrid: boolean = false,
		chartPadding: number = 3,
		lineSmooth: number = 2,
		suffix: string = '';

	let ref: any, chart: any, chartData: any;

	$: isFocused = false;

	function ctPointLabels(options: any) {
		return function ctPointLabels(chart: any) {
			let tmr;
			if (chart instanceof BarChart) {
				chart.on('draw', function (data: any) {
					chartData = data;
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
						data: series
					}
				]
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
					offset: 0
				},
				axisY: {
					showGrid: showGrid,
					showLabel: showLabel,
					offset: 0
				},
				chartPadding: chartPadding,
				// low: 100,
				stretch: true,
				lineSmooth:
					lineSmooth > 0
						? Interpolation.simple({
								divisor: lineSmooth,
								fillHoles: false
						  })
						: false,
				plugins: [ctPointLabels({})]
			};

			var responsiveOptions = [];

			chart = new BarChart(el, data, options);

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
				<div data-t="<span class='t-6 fs90 db clear'>{serie} {suffix}</span><span class='t-4 fs80 db clear'>{categories[i]}</span>" />
			{/each}
		{/if}
	</div>
</div>

<style>
	:global(.bbChartsMin) {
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
	.bbChartsMin_ta:before {
		position: absolute;
		z-index: 2;
		content: '';
		display: block;
		width: 100%;
		height: 100%;
		background: rgb(255, 255, 255);
		background: linear-gradient(0deg, rgba(255, 255, 255, 0.85) 0%, rgba(255, 255, 255, 0) 100%);
		pointer-events: none !important;
		touch-action: none !important;
	}
	:global(.bbChartsMin_ta > div) {
		flex: 1;
		flex-grow: 1;
	}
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
		fill: #1f8fed;
	}
	:global(.ct-series-a .ct-bar, .ct-series-a .ct-line, .ct-series-a .ct-point, .ct-series-a .ct-slice-donut) {
		stroke: #1f8fed;
	}
</style>
