<script lang="ts">
	import Chart from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';
	import type { ChartConfiguration, ChartType, ChartOptions } from 'chart.js';
	import { Checkbox } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';

	type kalman = {
		R: number;
		Q: number;
		A: number;
		B: number;
		C: number;
	}

	export let categories: string[] = [];
	export let series: number[] | {} = [];
	export let seriesDisplayFormat: Array<"currency"|"number"> = [];
	export let kalmanDataset: kalman[] = [];
	export let borderColors: string[] = ['rgba(0, 100, 255, 1)', 'rgba(250, 150, 0, 1)', 'rgba(0, 201, 40, 1)', 'rgba(250, 230, 0, 1)', 'rgba(200, 20, 20, 1)'];
	export let hoverborderColors: string[] = borderColors;
	export let borderDash: Array<number[]> = [[0, 0]];

	export let showCheckboxes = false;
	export let title: string | boolean = '';
	export let size: string = '';
	export let className: string = '';
	export let height: number = 300;
	// export let aspectRatio: number = 2;
	export let showLabel: boolean = true;
	// export let lineOptions: ChartConfiguration['options'] | undefined = undefined;
	export let showLegend = false;
	export let legendAlign: 'start' | 'center' | 'end' = 'center';
	export let showXScale = true;
	export let showYScales = true;
	export let fillLines = true;
	export let canvas100WidthHeight = false;
	export let onChartClick: ((evt: any, activeElements: any) => void) | undefined = undefined;

	let refCanvas: HTMLCanvasElement;
	let seriesKeys: any = {};
	let chartJS: Chart<'line'>;
	let _baritem = Object.values(series)[Object.keys(series).findIndex((i) => i.indexOf('_bar') > -1)];
	let barMax = typeof series === 'object' && _baritem ? Math.max(..._baritem) : undefined;

	onMount(async() => {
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
				index:i,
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

				let seriesData = series[s];
				i += 1;
				seriesKeys[s] = seriesKeys[s] ?? true;

				if (kalmanDataset.length && kalmanDataset[i]) {
					
					var kalmanFilter = new KalmanFilter( kalmanDataset[i] ?? {R: 0.01, Q: 10});
					seriesData = seriesData.map(function(v) {
						return kalmanFilter.filter(v);
					});
				}
			
				if (data) {
					chartDataset.push({
						label: s && s !== 'false' ? s.split('_')[0] : '',
						data: seriesData,
						type: type,
						order: type === 'line' ? 1 : 2,
						hidden: !seriesKeys[s],
						index:i,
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
						backgroundColor: type === 'bar' ? borderColors[i] : undefined,
						hoverBackgroundColor: type === 'bar' ? hoverborderColors[i] : undefined,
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
				min:0,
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
				min:0,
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
					color: borderColors[2] ?? 'rgba(0,0,0,0.5)', // Font color for ticks
					font: {
						size: 10 // Font size for ticks
					}
				},
				max: barMax ? barMax * 3 : undefined,
				min:0,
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
			responsive: canvas100WidthHeight ? false : true,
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
					align: !$device.desktop || $device.deviceSize === 'lg' || $device.deviceSize === 'md' ? 'start' : legendAlign,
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
					position: 'nearest',
					caretPadding: 20,
					callbacks: {
						label: function(context) {
							let label = context.dataset.label || '';
							if (seriesDisplayFormat.length) {
								const dataIndex = context.dataset.index;
								if (seriesDisplayFormat[dataIndex] === 'currency') {
									return `${label} ${FormatString.Currency(context.parsed.y)}`;
								}
							}
						}
					}
				}
			},
			onClick: function(evt, activeElements) {
                    // Get the active element (the element that was clicked)
                    if (activeElements.length > 0) {
                        const activeElement = activeElements[0];
                        const datasetIndex = activeElement.datasetIndex;
                        const index = activeElement.index;
                        // const label = this.data.labels[index];
                        // const value = this.data.datasets[datasetIndex].data[index];
                        
                        // Display the clicked data
                        if (onChartClick) {
							onChartClick(evt, activeElements);
						}
                    }
                },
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

	function kalmanFilter(data, R = 1, Q = 1) {
		let x = data[0]; // initial state
		let P = 1; // initial covariance
		const result = [x];

		for (let i = 1; i < data.length; i++) {
			// Prediction step
			P = P + Q;

			// Measurement update step
			const K = P / (P + R); // Kalman gain
			x = x + K * (data[i] - x);
			P = (1 - K) * P;

			result.push(x);
		}

		return result;
	}


	/*kalmanjs, Wouter Bulten, MIT, https://github.com/wouterbulten/kalmanjs */
var KalmanFilter=function(){"use strict";function s(t,i){for(var e=0;e<i.length;e++){var s=i[e];s.enumerable=s.enumerable||!1,s.configurable=!0,"value"in s&&(s.writable=!0),Object.defineProperty(t,s.key,s)}}return function(){function v(){var t=0<arguments.length&&void 0!==arguments[0]?arguments[0]:{},i=t.R,e=void 0===i?1:i,s=t.Q,n=void 0===s?1:s,r=t.A,h=void 0===r?1:r,a=t.B,o=void 0===a?0:a,u=t.C,c=void 0===u?1:u;!function(t,i){if(!(t instanceof i))throw new TypeError("Cannot call a class as a function")}(this,v),this.R=e,this.Q=n,this.A=h,this.C=c,this.B=o,this.cov=NaN,this.x=NaN}var t,i,e;return t=v,(i=[{key:"filter",value:function(t){var i=1<arguments.length&&void 0!==arguments[1]?arguments[1]:0;if(isNaN(this.x))this.x=1/this.C*t,this.cov=1/this.C*this.Q*(1/this.C);else{var e=this.predict(i),s=this.uncertainty(),n=s*this.C*(1/(this.C*s*this.C+this.Q));this.x=e+n*(t-this.C*e),this.cov=s-n*this.C*s}return this.x}},{key:"predict",value:function(){var t=0<arguments.length&&void 0!==arguments[0]?arguments[0]:0;return this.A*this.x+this.B*t}},{key:"uncertainty",value:function(){return this.A*this.cov*this.A+this.R}},{key:"lastMeasurement",value:function(){return this.x}},{key:"setMeasurementNoise",value:function(t){this.Q=t}},{key:"setProcessNoise",value:function(t){this.R=t}}])&&s(t.prototype,i),e&&s(t,e),v}()}();
</script>

<canvas bind:this={refCanvas} id="test" class="bbCharts b-r {size} {className} {canvas100WidthHeight ? 'canvas100WidthHeight' : ''} {onChartClick ? "c-p" : ""}" {height} />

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
	canvas.canvas100WidthHeight {
		height: 100% !important;
		width: 100% !important;
	}
</style>
