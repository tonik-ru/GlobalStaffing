<script lang="ts">
	import Chartist from 'chartist';
	import 'chartist/dist/chartist.min.css';
	import { afterUpdate, onMount, tick } from 'svelte';
	import clone from 'just-clone';
	import { arraysEqual } from '../../services/utilities/general';

	export let categories = [];
	export let series;
	export let total;
	export let size: string = 'tiny';
	export let className: string = '';
	export let width: number = 80;
	export let height: number = 80;
	export let colorASuccess: boolean = false;
	export let colorADanger: boolean = false;
	export let colorBSuccess: boolean = false;
	export let colorBDanger: boolean = false;

	let ref;
	let chart;

	let prevSeries = [];

	let isMounted = false;
	onMount(() => {
		runPie();
		isMounted = true;
	});

	afterUpdate(async () => {
		await tick();
		if (isMounted && !arraysEqual(series, prevSeries)) {
			runPie();
		}
	});

	const runPie = () => {
		// console.log('run pie');
		if (ref) {
			let el = ref;
			var data = {
				labels: categories,
				series: series,
			};

			var options = {
				donut: true,
				donutWidth: 15,
				total: total,
				showLabel: false,
			};

			var responsiveOptions = [];

			chart = new Chartist.Pie(el, data, options);
			prevSeries = clone(series);
		}
	};
</script>

<div bind:this={ref} class="bbPieMin {size} {className}" class:colorASuccess class:colorADanger class:colorBSuccess class:colorBDanger style="width:{width}px;height:{height}px;" />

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

	:global(.colorASuccess .ct-series-a .ct-area, .colorASuccess .ct-series-a .ct-slice-donut-solid, .colorASuccess .ct-series-a .ct-slice-pie, .colorBSuccess .ct-series-b .ct-area, .colorBSuccess
			.ct-series-b
			.ct-slice-donut-solid, .colorBSuccess .ct-series-b .ct-slice-pie) {
		fill: var(--color-success);
	}
	:global(.colorADanger .ct-series-a .ct-area, .colorADanger .ct-series-a .ct-slice-donut-solid, .colorADanger .ct-series-a .ct-slice-pie, .colorBDanger .ct-series-b .ct-area, .colorBDanger
			.ct-series-b
			.ct-slice-donut-solid, .colorBDanger .ct-series-b .ct-slice-pie) {
		fill: var(--color-danger);
	}

	:global(.colorASuccess .ct-series-a .ct-bar, .colorASuccess .ct-series-a .ct-line, .colorASuccess .ct-series-a .ct-point, .colorASuccess .ct-series-a .ct-slice-donut, .colorBSuccess
			.ct-series-b
			.ct-bar, .colorBSuccess .ct-series-b .ct-line, .colorBSuccess .ct-series-b .ct-point, .colorBSuccess .ct-series-b .ct-slice-donut) {
		stroke: var(--color-success);
	}

	:global(.colorADanger .ct-series-a .ct-bar, .colorADanger .ct-series-a .ct-line, .colorADanger .ct-series-a .ct-point, .colorADanger .ct-series-a .ct-slice-donut, .colorBDanger
			.ct-series-b
			.ct-bar, .colorBDanger .ct-series-b .ct-line, .colorBDanger .ct-series-b .ct-point, .colorBDanger .ct-series-b .ct-slice-donut) {
		stroke: var(--color-danger);
	}
</style>
