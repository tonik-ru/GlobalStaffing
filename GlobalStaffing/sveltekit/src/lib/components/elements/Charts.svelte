<script lang="ts">
	import Chart, { Tooltip } from 'chart.js/auto';
	import { onDestroy, onMount } from 'svelte';
	import type { ChartConfiguration, ChartType, ChartOptions } from 'chart.js';
	import { Checkbox } from '$lib/services/elements';
	import { device } from '$lib/services/utilities/general';
	import { FormatString } from '$lib/services/utilities/format';

	/**
	 * Intelligently rounds a number based on its magnitude and the display format.
	 * - Currency: delegates to FormatString.Currency (no additional rounding)
	 * - Percentage: rounds to whole if close, otherwise up to 2 decimals
	 * - Number: uses significant figures for small numbers, 2 decimals max for larger
	 */
	const intelligentRound = (value: number, format?: 'currency' | 'number' | 'percentage'): string => {
		if (!isFinite(value)) return String(value);

		// Currency is already handled by FormatString.Currency
		if (format === 'currency') {
			return FormatString.Currency(value);
		}

		const absValue = Math.abs(value);

		// For very small numbers (< 0.01), preserve significant figures - must check BEFORE whole number check
		if (absValue > 0 && absValue < 0.01) {
			const magnitude = Math.floor(Math.log10(absValue));
			const decimals = Math.min(Math.abs(magnitude) + 2, 10);
			const rounded = parseFloat(value.toFixed(decimals));
			return rounded.toLocaleString(undefined, { maximumFractionDigits: decimals });
		}

		// Check if number is essentially whole (within tolerance)
		if (Math.abs(value - Math.round(value)) < 0.0001) {
			return Math.round(value).toLocaleString();
		}

		// For numbers < 1, use up to 2-4 decimal places as needed
		if (absValue < 1) {
			const twoDecRounded = Math.round(value * 100) / 100;
			if (Math.abs(value - twoDecRounded) < 0.0001) {
				return twoDecRounded.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
			}
			return value.toLocaleString(undefined, { maximumFractionDigits: 4 });
		}

		// For numbers >= 1, check if 1 decimal is enough
		const oneDecRounded = Math.round(value * 10) / 10;
		if (Math.abs(value - oneDecRounded) < 0.01) {
			if (Math.abs(oneDecRounded - Math.round(oneDecRounded)) < 0.0001) {
				return Math.round(value).toLocaleString();
			}
			return oneDecRounded.toLocaleString(undefined, { minimumFractionDigits: 1, maximumFractionDigits: 1 });
		}

		// Default: use 2 decimal places
		return value.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 });
	};

	const deepMerge = <T extends Record<string, any>>(target: T, source: Partial<T> | undefined): T => {
		if (!source) return target;
		const result = { ...target };
		for (const key in source) {
			const sourceVal = source[key];
			const targetVal = result[key];
			if (sourceVal && typeof sourceVal === 'object' && !Array.isArray(sourceVal) && targetVal && typeof targetVal === 'object' && !Array.isArray(targetVal)) {
				result[key] = deepMerge(targetVal, sourceVal);
			} else if (sourceVal !== undefined) {
				result[key] = sourceVal as T[Extract<keyof T, string>];
			}
		}
		return result;
	};

	// Register custom tooltip positioner that follows the mouse cursor
	(Tooltip.positioners as any).cursor = function (elements: any, eventPosition: { x: number; y: number }) {
		return {
			x: eventPosition.x,
			y: eventPosition.y
		};
	};

	type kalman = {
		R: number;
		Q: number;
		A: number;
		B: number;
		C: number;
	};

	export let categories: string[] = [];
	export let series: number[] | {} = [];
	export let seriesDisplayFormat: Array<'currency' | 'number' | 'percentage'> | 'currency' | 'number' | 'percentage' = [];
	export let seriesDisplayFormatSuffix: string | number | Array<string | number> = '';
	export let seriesDisplayFormatPrefix: string | number | Array<string | number> = '';
	export let kalmanDataset: kalman[] = [];
	export let borderColors: Array<string | null | 'profit'> = ['rgba(0, 100, 255, 1)', 'rgba(250, 150, 0, 1)', 'rgba(0, 201, 40, 1)', 'rgba(250, 230, 0, 1)', 'rgba(200, 20, 20, 1)'];
	export let hoverborderColors: Array<string | null> = borderColors;
	export let dataColors: string[] | 'primaryBigMonochromeOther' = [];
	export let borderDash: Array<number[]> = [[0, 0]];
	export let width: number | string | undefined = '100%';
	export let height: number | string = 300;
	export let maintainAspectRatio = false;
	export let responsive = true;
	export let showCheckboxes = false;
	export let title: string | boolean = '';
	export let className: string = '';
	// export let aspectRatio: number = 2;
	export let showLabel: boolean = true;
	export let singleScale: boolean = false;
	export let showGrid: boolean = true;
	export let lineOptions: ChartConfiguration['options'] | undefined = undefined;
	export let showLegend: boolean | 'top' | 'bottom' = false;
	export let legendAlign: 'start' | 'center' | 'end' = 'center';
	export let legendPadding: number | { top?: number; right?: number; bottom?: number; left?: number } = 0;
	export let showXScale = true;
	export let showYScales = true;
	export let fillLines = true;
	export let suggestedMin: number | Array<number | undefined> | undefined = undefined;
	export let suggestedMax: number | Array<number | undefined> | undefined = undefined;
	export let onChartClick: ((evt: any, activeElements: any) => void) | undefined = undefined;

	let refCanvas: HTMLCanvasElement;
	let seriesKeys: any = {};
	let chartJS: Chart;
	let _baritem: any = Object.values(series)[Object.keys(series).findIndex((i) => i.indexOf('_bar') > -1)];
	let barMax = typeof series === 'object' && _baritem ? Math.max(..._baritem) : undefined;

	// const simpleHash = (str: string): string => {
	// 	let hash = 0;
	// 	for (let i = 0; i < str.length; i++) {
	// 		const char = str.charCodeAt(i);
	// 		hash = (hash << 5) - hash + char;
	// 		hash = hash & hash;
	// 	}
	// 	return Math.abs(hash).toString(36);
	// };

	// const generateChartID = (): string => {
	// 	const identifier = typeof series === 'object' && !Array.isArray(series) ? Object.keys(series).sort().join('-') : title || 'chart';
	// 	return `Chart-${simpleHash(String(identifier))}`;
	// };

	export let id: string;

	const CHARTS_COOKIE_NAME = 'charts_settings';

	const getAllChartsSettings = (): Record<string, any> => {
		if (typeof document === 'undefined') return {};
		const value = `; ${document.cookie}`;
		const parts = value.split(`; ${CHARTS_COOKIE_NAME}=`);
		if (parts.length === 2) {
			const cookieValue = parts.pop()?.split(';').shift();
			if (cookieValue) {
				try {
					return JSON.parse(decodeURIComponent(cookieValue));
				} catch (e) {
					return {};
				}
			}
		}
		return {};
	};

	const saveAllChartsSettings = (allSettings: Record<string, any>) => {
		if (typeof document === 'undefined') return;
		const expires = new Date();
		expires.setTime(expires.getTime() + 365 * 24 * 60 * 60 * 1000);
		document.cookie = `${CHARTS_COOKIE_NAME}=${encodeURIComponent(JSON.stringify(allSettings))};expires=${expires.toUTCString()};path=/`;
	};

	const loadSeriesKeysFromCookie = () => {
		const allSettings = getAllChartsSettings();
		return allSettings[id] || null;
	};

	const saveSeriesKeysToCookie = () => {
		const allSettings = getAllChartsSettings();
		allSettings[id] = seriesKeys;
		saveAllChartsSettings(allSettings);
	};

	const handleCheckboxChange = () => {
		saveSeriesKeysToCookie();
		init();
	};

	const initializeSeriesKeys = () => {
		const savedKeys = loadSeriesKeysFromCookie();
		if (savedKeys && typeof series === 'object' && !Array.isArray(series)) {
			Object.keys(series).forEach((key) => {
				if (key in savedKeys) {
					seriesKeys[key] = savedKeys[key];
				} else if (!(key in seriesKeys)) {
					seriesKeys[key] = true;
				}
			});
		}
	};

	onMount(async () => {
		initializeSeriesKeys();
		init();
	});

	// Reactive statement to reinitialize chart when theme changes
	$: if (chartJS && $device.darkMode !== undefined) {
		init();
	}

	onDestroy(() => {
		if (chartJS) chartJS.destroy();
	});

	const init = () => {
		const ctx = refCanvas?.getContext('2d');
		if (!ctx) return;

		const normalizedBorderColors = Array.isArray(borderColors) ? borderColors : [borderColors as any];

		const generateGradient = (color: string | null | undefined) => {
			if (!color || color === 'profit') return { gradientAbove: undefined, gradientBelow: undefined };

			let rgbColor = '';
			let rgbColorBelow = '';

			if (color.startsWith('#')) {
				const hex = color.slice(1);
				const r = parseInt(hex.substring(0, 2), 16);
				const g = parseInt(hex.substring(2, 4), 16);
				const b = parseInt(hex.substring(4, 6), 16);
				rgbColor = `rgba(${r}, ${g}, ${b}, 0.4)`;
				rgbColorBelow = `rgba(${r}, ${g}, ${b}, 0.02)`;
			} else if (color.includes('rgba') || color.includes('rgb')) {
				const cleanColor = color.replaceAll(' ', '');
				const match = cleanColor.match(/rgba?\((\d+),(\d+),(\d+)(?:,([\d.]+))?\)/);
				if (match) {
					const r = match[1];
					const g = match[2];
					const b = match[3];
					rgbColor = `rgba(${r}, ${g}, ${b}, 0.4)`;
					rgbColorBelow = `rgba(${r}, ${g}, ${b}, 0.02)`;
				}
			}

			if (!rgbColor) return { gradientAbove: undefined, gradientBelow: undefined };

			const standardHeight = Number(height) ?? 250;

			const gradientAbove = ctx.createLinearGradient(0, 0, 0, standardHeight);
			gradientAbove.addColorStop(0, rgbColor);
			gradientAbove.addColorStop(1, rgbColorBelow);

			const gradientBelow = ctx.createLinearGradient(0, 0, 0, standardHeight);
			gradientBelow.addColorStop(0, rgbColorBelow);
			gradientBelow.addColorStop(1, rgbColor);

			return { gradientAbove, gradientBelow };
		};

		// Normalize series lengths when dealing with multiple series - MUST happen before data object creation
		if (typeof series === 'object' && !Array.isArray(series)) {
			const maxLength = categories?.length ?? 0;

			// Ensure all series arrays match the categories length
			// This handles cases where data points are missing for some series
			for (let key in series) {
				if (Array.isArray(series[key]) && series[key].length < maxLength) {
					// Pad the array to match categories length with NaN
					const paddedArray = [...series[key]];
					while (paddedArray.length < maxLength) {
						paddedArray.push(NaN);
					}
					series[key] = paddedArray;
				}
			}
		}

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

		if (dataColors === 'primaryBigMonochromeOther') {
			// Check if series is an array or object with multiple series
			if (Array.isArray(series)) {
				// Handle single series array
				const maxValue = Math.max(...series.map((value) => Number(value)));
				const maxIndex = series.findIndex((value) => Number(value) === maxValue);

				// Create a sorted array of indices by value (descending)
				const sortedIndices = series
					.map((value, index) => ({ value: Number(value), index }))
					.sort((a, b) => b.value - a.value)
					.map((item) => item.index);

				// Initialize borderColors array to match series length
				borderColors = new Array(series.length);

				// Generate colors
				dataColors = series.map((value, index) => {
					if (index === maxIndex) {
						// Biggest slice gets primary blue color
						borderColors[index] = '#2563eb';
						return '#2563eb';
					} else {
						// Other slices get different shades of grey
						// Darker grey for larger values, lighter grey for smaller values
						const sortPosition = sortedIndices.indexOf(index);
						const greyIntensity = 120 + sortPosition * (80 / (series.length - 1)); // Adjust grey range based on number of items
						const clampedIntensity = Math.min(200, greyIntensity); // Cap at 200 to not get too light
						const hex = Math.round(clampedIntensity).toString(16).padStart(2, '0');
						const greyColor = `#${hex}${hex}${hex}`;
						borderColors[index] = greyColor;
						return greyColor;
					}
				});
			} else if (typeof series === 'object' && series !== null) {
				// Handle multiple series object
				const seriesKeys = Object.keys(series);
				const numSeries = seriesKeys.length;

				// Initialize borderColors array to match number of series
				borderColors = new Array(numSeries);

				// Find the series with the maximum total value
				let maxSeriesTotal = -Infinity;
				let maxSeriesIndex = 0;

				seriesKeys.forEach((key, index) => {
					const seriesData = series[key];
					if (Array.isArray(seriesData)) {
						const total = seriesData.reduce((sum, val) => sum + Number(val), 0);
						if (total > maxSeriesTotal) {
							maxSeriesTotal = total;
							maxSeriesIndex = index;
						}
					}
				});

				// Generate colors for each series
				dataColors = seriesKeys.map((key, index) => {
					if (index === maxSeriesIndex) {
						// Biggest series gets primary blue color
						borderColors[index] = '#2563eb';
						return '#2563eb';
					} else {
						// Other series get different shades of grey
						const greyIntensity = 120 + index * (80 / (numSeries - 1)); // Distribute grey tones evenly
						const clampedIntensity = Math.min(200, greyIntensity);
						const hex = Math.round(clampedIntensity).toString(16).padStart(2, '0');
						const greyColor = `#${hex}${hex}${hex}`;
						borderColors[index] = greyColor;
						return greyColor;
					}
				});
			}
		}

		let chartDataset: any = [];
		if (Array.isArray(series) && typeof series[0] === 'number') {
			seriesKeys = {};
			const singleSeriesColor = normalizedBorderColors[0] ?? '#2563eb';
			const gradients = generateGradient(singleSeriesColor);
			const hasFill = fillLines && gradients.gradientAbove && gradients.gradientBelow;
			chartDataset.push({
				label: title && title !== 'false' ? title : '',
				data: series,
				fill: hasFill
					? {
							target: 'origin',
							above: gradients.gradientAbove,
							below: gradients.gradientBelow
						}
					: false,
				borderColor: singleSeriesColor,
				tension: 0.4,
				index: 0,
				yAxisID: 'y0',
				pointRadius: 0,
				pointHoverRadius: 8,
				spanGaps: true
			});
		} else if (typeof series === 'object') {
			const array = Object.keys(series);

			const isScaleHiddenByLineOptions = (scaleId: string): boolean => {
				return lineOptions?.scales?.[scaleId]?.ticks?.display === false;
			};

			const getSeriesSuffix = (index: number): string => {
				return Array.isArray(seriesDisplayFormatSuffix) ? String(seriesDisplayFormatSuffix[index] ?? '') : String(seriesDisplayFormatSuffix ?? '');
			};

			const findVisibleScaleWithSameSuffix = (myIndex: number, mySuffix: string): string | null => {
				for (let j = 0; j < array.length; j++) {
					if (j === myIndex) continue;
					const otherSuffix = getSeriesSuffix(j);
					if (otherSuffix === mySuffix) {
						const otherScaleId = j === 0 ? 'y0' : `y${j}`;
						if (!isScaleHiddenByLineOptions(otherScaleId) && seriesKeys[array[j]] !== false) {
							return otherScaleId;
						}
					}
				}
				return null;
			};

			let i = -1;
			for (let s of array) {
				let type = 'line';
				if (s.indexOf('_') > -1) {
					type = s.split('_')[1];
				}

				let seriesData = series[s];
				i += 1;
				seriesKeys[s] = seriesKeys[s] ?? true;

				if (!Array.isArray(seriesData)) {
					continue;
				}

				if (kalmanDataset.length && kalmanDataset[i]) {
					var kalmanFilter = new KalmanFilter(kalmanDataset[i] ?? { R: 0.01, Q: 10 });
					seriesData = seriesData.map(function (v) {
						return kalmanFilter.filter(v);
					});
				}

				if (data) {
					const isProfitLine = normalizedBorderColors[i] === 'profit';
					const profitGreen = 'rgba(0, 180, 80, 1)';
					const profitRed = 'rgba(220, 50, 50, 1)';

					const currentBorderColor = isProfitLine ? profitGreen : (normalizedBorderColors[i] ?? 'rgba(0, 100, 255, 1)');
					const currentGradients = isProfitLine
						? { gradientAbove: generateGradient(profitGreen).gradientAbove, gradientBelow: generateGradient(profitRed).gradientBelow }
						: generateGradient(currentBorderColor);

					const hasFill = fillLines && currentGradients.gradientAbove && currentGradients.gradientBelow;

					let assignedYAxisID: string;
					if (singleScale) {
						assignedYAxisID = 'y0';
					} else if (chartDataset.length === 0) {
						assignedYAxisID = 'y0';
					} else if (type === 'bar') {
						assignedYAxisID = 'bar';
					} else {
						const myScaleId = `y${i}`;
						if (isScaleHiddenByLineOptions(myScaleId)) {
							const mySuffix = getSeriesSuffix(i);
							const fallbackScale = findVisibleScaleWithSameSuffix(i, mySuffix);
							assignedYAxisID = fallbackScale ?? myScaleId;
						} else {
							assignedYAxisID = myScaleId;
						}
					}

					chartDataset.push({
						label: s && s !== 'false' ? s.split('_')[0] : '',
						data: seriesData,
						type: type,
						order: type === 'line' ? 1 : 2,
						hidden: !seriesKeys[s],
						index: i,
						fill: hasFill
							? {
									target: 'origin',
									above: currentGradients.gradientAbove,
									below: currentGradients.gradientBelow
								}
							: false,
						borderColor: currentBorderColor,
						segment: isProfitLine
							? {
									borderColor: (ctx: any) => {
										const p0 = ctx.p0.parsed.y;
										const p1 = ctx.p1.parsed.y;
										const avg = (p0 + p1) / 2;
										return avg < 0 ? profitRed : profitGreen;
									}
								}
							: undefined,
						borderDash: borderDash[i] ?? [0, 0],
						tension: 0.3,
						backgroundColor: type === 'bar' ? normalizedBorderColors[i] : undefined,
						hoverBackgroundColor: type === 'bar' ? hoverborderColors[i] : undefined,
						yAxisID: assignedYAxisID,
						originalScaleId: `y${i}`,
						showYScales: singleScale ? false : true,
						pointRadius: 0,
						pointHoverRadius: 6,
						spanGaps: true
					});
				}
			}
		}

		const getVisibleSeriesMinMax = (yAxisID: string): { min: number | undefined; max: number | undefined } => {
			if (Array.isArray(series)) {
				const nums = series.filter((n): n is number => typeof n === 'number' && isFinite(n));
				if (nums.length === 0) return { min: undefined, max: undefined };
				const min = Math.min(...nums);
				const max = Math.max(...nums);
				return { min: min >= 0 ? 0 : min, max };
			}
			const visibleData: number[] = [];
			chartDataset.forEach((dataset: any) => {
				if (!dataset.hidden && dataset.yAxisID === yAxisID && Array.isArray(dataset.data)) {
					visibleData.push(...(dataset.data.filter((n: any) => typeof n === 'number' && isFinite(n)) as number[]));
				}
			});
			if (visibleData.length === 0) return { min: undefined, max: undefined };
			const min = Math.min(...visibleData);
			const max = Math.max(...visibleData);
			const range = max - min;
			const topPadding = range > 0 ? range * 0.1 : Math.abs(max) * 0.1 || 0.1;
			const calculatedMin = min >= 0 ? 0 : min - (range > 0 ? range * 0.1 : Math.abs(min) * 0.1);
			return { min: calculatedMin, max: max + topPadding };
		};

		const hasVisibleDataOnScale = (yAxisID: string): boolean => {
			return chartDataset.some((dataset: any) => !dataset.hidden && dataset.yAxisID === yAxisID);
		};

		const hasVisibleDataOriginallyOnScale = (scaleId: string): boolean => {
			return chartDataset.some((dataset: any) => !dataset.hidden && dataset.originalScaleId === scaleId);
		};

		const anyVisibleNonHiddenScaleHasOriginalData = (excludeScaleId: string): boolean => {
			const scales = ['y0', 'y1', 'y2'];
			for (const s of scales) {
				if (s === excludeScaleId) continue;
				const hiddenByOpts = lineOptions?.scales?.[s]?.ticks?.display === false;
				if (!hiddenByOpts && hasVisibleDataOriginallyOnScale(s)) {
					return true;
				}
			}
			return false;
		};

		const prepareScaleVisibility = () => {
			const hiddenScales = ['y0', 'y1', 'y2'].filter((s) => lineOptions?.scales?.[s]?.ticks?.display === false);
			for (const hiddenScale of hiddenScales) {
				if (hasVisibleDataOriginallyOnScale(hiddenScale) && !anyVisibleNonHiddenScaleHasOriginalData(hiddenScale)) {
					chartDataset.forEach((dataset: any) => {
						if (!dataset.hidden && dataset.originalScaleId === hiddenScale) {
							dataset.yAxisID = hiddenScale;
						}
					});
				}
			}
		};

		prepareScaleVisibility();

		const shouldShowScale = (scaleId: string): boolean => {
			const isHiddenByLineOptions = lineOptions?.scales?.[scaleId]?.ticks?.display === false;
			const hasData = hasVisibleDataOnScale(scaleId);

			if (!hasData) return false;

			if (isHiddenByLineOptions) {
				return !anyVisibleNonHiddenScaleHasOriginalData(scaleId);
			}
			return true;
		};

		let y0ShouldShow = true;
		let y1ShouldShow: boolean | undefined = undefined;
		let y2ShouldShow: boolean | undefined = undefined;
		let barShouldShow: boolean | undefined = undefined;

		let setScales: ChartOptions['scales'] = {
			x: {
				display: showXScale,
				type: 'category',
				ticks: {
					color: 'rgba(150,150,150,0.5)',
					font: {
						size: 9
					}
				},
				grid: { display: showGrid, color: $device.darkMode ? 'rgba(255,255,255,0.03)' : 'rgba(0,0,0,0.03)' }
			}
		};
		if (chartDataset.length > 1 && !singleScale) {
			showLabel = showLabel;
			const y0Bounds = getVisibleSeriesMinMax('y0');
			y0ShouldShow = shouldShowScale('y0');
			setScales.y0 = {
				display: y0ShouldShow,
				border: {
					display: y0ShouldShow
				},
				ticks: {
					precision: 4,
					color: normalizedBorderColors[0] ? normalizedBorderColors[0] : $device.darkMode ? 'rgba(255,255,255,0.5)' : 'rgba(0,0,0,0.5)',
					font: {
						size: 9
					},
					padding: y0ShouldShow ? 5 : 0,
					callback: function (label, index, labels) {
						if (typeof label !== 'number' || !isFinite(label)) return label;
						let _seriesDisplayFormat = Array.isArray(seriesDisplayFormat) ? seriesDisplayFormat[0] : seriesDisplayFormat;
						let _seriesDisplayFormatPrefix = Array.isArray(seriesDisplayFormatPrefix) ? seriesDisplayFormatPrefix[0] : seriesDisplayFormatPrefix;
						let _seriesDisplayFormatSuffix = Array.isArray(seriesDisplayFormatSuffix) ? seriesDisplayFormatSuffix[0] : seriesDisplayFormatSuffix;
						try {
							let formattedLabel = intelligentRound(label, _seriesDisplayFormat);
							return `${_seriesDisplayFormatPrefix ? _seriesDisplayFormatPrefix : ''}${formattedLabel}${_seriesDisplayFormatSuffix ? _seriesDisplayFormatSuffix : ''}`;
						} catch {
							return label;
						}
					}
				},
				min: $$props.suggestedMin !== undefined ? $$props.suggestedMin : y0Bounds.min,
				max: $$props.suggestedMax !== undefined || (Array.isArray($$props.suggestedMax) && $$props.suggestedMax[0]) ? ($$props.suggestedMax?.[0] ?? $$props.suggestedMax) : y0Bounds.max,
				grid: { display: showGrid, drawOnChartArea: showGrid, color: $device.darkMode ? 'rgba(255,255,255,0.04)' : 'rgba(0,0,0,0.05)' }
			};
			if (Object.keys(seriesKeys).length > 1) {
				const y1Bounds = getVisibleSeriesMinMax('y1');
				y1ShouldShow = shouldShowScale('y1');
				setScales.y1 = {
					type: 'linear',
					display: y1ShouldShow,
					border: {
						display: y1ShouldShow
					},
					position: 'right',
					ticks: {
						precision: 1,
						color: normalizedBorderColors[1] ? normalizedBorderColors[1] : $device.darkMode ? 'rgba(255,255,255,0.5)' : 'rgba(0,0,0,0.5)',
						font: {
							size: 9
						},
						padding: y1ShouldShow ? 5 : 0,
						callback: function (label, index, labels) {
							if (typeof label !== 'number' || !isFinite(label)) return label;
							let _seriesDisplayFormat = Array.isArray(seriesDisplayFormat) ? seriesDisplayFormat[1] : seriesDisplayFormat;
							let _seriesDisplayFormatPrefix = Array.isArray(seriesDisplayFormatPrefix) ? seriesDisplayFormatPrefix[1] : seriesDisplayFormatPrefix;
							let _seriesDisplayFormatSuffix = Array.isArray(seriesDisplayFormatSuffix) ? seriesDisplayFormatSuffix[1] : seriesDisplayFormatSuffix;
							try {
								let formattedLabel = intelligentRound(label, _seriesDisplayFormat);
								return `${_seriesDisplayFormatPrefix ? _seriesDisplayFormatPrefix : ''}${formattedLabel}${_seriesDisplayFormatSuffix ? _seriesDisplayFormatSuffix : ''}`;
							} catch {
								return label;
							}
						}
					},
					min: $$props.suggestedMin !== undefined ? $$props.suggestedMin : y1Bounds.min,
					max: $$props.suggestedMax !== undefined || (Array.isArray($$props.suggestedMax) && $$props.suggestedMax[1]) ? ($$props.suggestedMax?.[1] ?? $$props.suggestedMax) : y1Bounds.max,
					grid: {
						display: showGrid,
						drawOnChartArea: false,
						color: $device.darkMode ? 'rgba(255,255,255,0.03)' : 'rgba(0,0,0,0.05)'
					}
				};
				const y2Bounds = getVisibleSeriesMinMax('y2');
				y2ShouldShow = shouldShowScale('y2');
				setScales.y2 = {
					type: 'linear',
					display: y2ShouldShow,
					border: {
						display: y2ShouldShow
					},
					position: 'left',
					ticks: {
						precision: 1,
						color: normalizedBorderColors[2] ? normalizedBorderColors[2] : $device.darkMode ? 'rgba(255,255,255,0.5)' : 'rgba(0,0,0,0.5)',
						font: {
							size: 9
						},
						padding: y2ShouldShow ? 5 : 0,
						callback: function (label, index, labels) {
							if (typeof label !== 'number' || !isFinite(label)) return label;
							let _seriesDisplayFormat = Array.isArray(seriesDisplayFormat) ? seriesDisplayFormat[2] : seriesDisplayFormat;
							let _seriesDisplayFormatPrefix = Array.isArray(seriesDisplayFormatPrefix) ? seriesDisplayFormatPrefix[2] : seriesDisplayFormatPrefix;
							let _seriesDisplayFormatSuffix = Array.isArray(seriesDisplayFormatSuffix) ? seriesDisplayFormatSuffix[2] : seriesDisplayFormatSuffix;
							try {
								let formattedLabel = intelligentRound(label, _seriesDisplayFormat);
								return `${_seriesDisplayFormatPrefix ? _seriesDisplayFormatPrefix : ''}${formattedLabel}${_seriesDisplayFormatSuffix ? _seriesDisplayFormatSuffix : ''}`;
							} catch {
								return label;
							}
						}
					},
					min: $$props.suggestedMin !== undefined ? $$props.suggestedMin : y2Bounds.min,
					max: $$props.suggestedMax !== undefined || (Array.isArray($$props.suggestedMax) && $$props.suggestedMax[2]) ? ($$props.suggestedMax?.[2] ?? $$props.suggestedMax) : y2Bounds.max,
					grid: {
						display: showGrid,
						drawOnChartArea: false,
						color: $device.darkMode ? 'rgba(255,255,255,0.03)' : 'rgba(0,0,0,0.05)'
					}
				};
			}
			if (Object.keys(series).some((key) => key.includes('_bar'))) {
				const barBounds = getVisibleSeriesMinMax('bar');
				barShouldShow = shouldShowScale('bar');
				setScales.bar = {
					type: 'linear',
					display: barShouldShow,
					position: 'right',
					border: {
						display: barShouldShow
					},
					ticks: {
						precision: 4,
						color: normalizedBorderColors[2] ? normalizedBorderColors[2] : $device.darkMode ? 'rgba(255,255,255,0.5)' : 'rgba(0,0,0,0.5)',
						font: {
							size: 9
						},
						padding: barShouldShow ? 5 : 0,
						callback: function (label, index, labels) {
							if (typeof label !== 'number' || !isFinite(label)) return label;
							let _seriesDisplayFormat = Array.isArray(seriesDisplayFormat) ? seriesDisplayFormat[2] : seriesDisplayFormat;
							let _seriesDisplayFormatPrefix = Array.isArray(seriesDisplayFormatPrefix) ? seriesDisplayFormatPrefix[2] : seriesDisplayFormatPrefix;
							let _seriesDisplayFormatSuffix = Array.isArray(seriesDisplayFormatSuffix) ? seriesDisplayFormatSuffix[2] : seriesDisplayFormatSuffix;
							try {
								let formattedLabel = intelligentRound(label, _seriesDisplayFormat);
								return `${_seriesDisplayFormatPrefix ? _seriesDisplayFormatPrefix : ''}${formattedLabel}${_seriesDisplayFormatSuffix ? _seriesDisplayFormatSuffix : ''}`;
							} catch {
								return label;
							}
						}
					},
					min: $$props.suggestedMin !== undefined ? $$props.suggestedMin : barBounds.min,
					max: $$props.suggestedMax !== undefined || (Array.isArray($$props.suggestedMax) && $$props.suggestedMax[2]) ? ($$props.suggestedMax?.[2] ?? $$props.suggestedMax) : barBounds.max,
					grid: {
						display: showGrid,
						drawOnChartArea: false,
						color: $device.darkMode ? 'rgba(255,255,255,0.04)' : 'rgba(0,0,0,0.05)'
					}
				};
			}
		} else {
			showLabel = showLabel;

			const y0Bounds = getVisibleSeriesMinMax('y0');
			setScales.y0 = {
				display: showYScales,
				position: 'right',
				ticks: {
					precision: 4,
					color: $device.darkMode ? 'rgba(255,255,255,0.4)' : 'rgba(0,0,0,0.5)',
					font: {
						size: 9
					},
					callback: function (label, index, labels) {
						if (typeof label !== 'number' || !isFinite(label)) return label;
						let _seriesDisplayFormat = Array.isArray(seriesDisplayFormat) ? seriesDisplayFormat[0] : seriesDisplayFormat;
						let _seriesDisplayFormatPrefix = Array.isArray(seriesDisplayFormatPrefix) ? seriesDisplayFormatPrefix[0] : seriesDisplayFormatPrefix;
						let _seriesDisplayFormatSuffix = Array.isArray(seriesDisplayFormatSuffix) ? seriesDisplayFormatSuffix[0] : seriesDisplayFormatSuffix;
						try {
							let formattedLabel = intelligentRound(label, _seriesDisplayFormat);
							return `${_seriesDisplayFormatPrefix ? _seriesDisplayFormatPrefix : ''}${formattedLabel}${_seriesDisplayFormatSuffix ? _seriesDisplayFormatSuffix : ''}`;
						} catch {
							return label;
						}
					}
				},
				min: $$props.suggestedMin !== undefined ? $$props.suggestedMin : y0Bounds.min,
				max: $$props.suggestedMax !== undefined || (Array.isArray($$props.suggestedMax) && $$props.suggestedMax[3]) ? ($$props.suggestedMax?.[3] ?? $$props.suggestedMax) : y0Bounds.max,
				grid: {
					display: showGrid,
					drawOnChartArea: true,
					color: $device.darkMode ? 'rgba(255,255,255,0.04)' : 'rgba(0,0,0,0.05)'
				}
			};
		}

		// console.log(lineOptions);
		const normalizedLineOptions = lineOptions ? JSON.parse(JSON.stringify(lineOptions)) : {};
		const applyScaleVisibility = (scaleId: string, shouldShow: boolean) => {
			if (!normalizedLineOptions?.scales) normalizedLineOptions.scales = {};
			if (!normalizedLineOptions.scales[scaleId]) normalizedLineOptions.scales[scaleId] = {};
			if (!normalizedLineOptions.scales[scaleId].ticks) normalizedLineOptions.scales[scaleId].ticks = {};
			normalizedLineOptions.scales[scaleId].ticks.display = shouldShow;
		};
		if (chartDataset.length > 1 && !singleScale) {
			applyScaleVisibility('y0', y0ShouldShow);
			applyScaleVisibility('y1', y1ShouldShow ?? false);
			applyScaleVisibility('y2', y2ShouldShow ?? false);
			if (Object.keys(series).some((key) => key.includes('_bar'))) {
				applyScaleVisibility('bar', barShouldShow ?? false);
			}
		} else {
			applyScaleVisibility('y0', true);
		}

		let chartOptions: any = {
			// responsive: canvas100WidthHeight ? false : true,
			responsive: responsive,
			maintainAspectRatio: maintainAspectRatio,
			interaction: {
				mode: 'index',
				intersect: false
			},
			scales: setScales,
			borderWidth: 1.3,
			animation: false,

			// animations: {
			// 	tension: {
			// 		duration: 1000,
			// 		easing: 'linear',
			// 		from: 1,
			// 		to: 0,
			// 		loop: true
			// 	}
			// },
			layout: {
				padding: {
					top: 0,
					bottom: 0,
					left: 0,
					right: 0
				}
			},
			plugins: {
				legend: {
					display: showLegend === 'top' || showLegend === 'bottom' ? true : showLegend,
					align: !$device.desktop || $device.deviceSize === 'lg' || $device.deviceSize === 'md' ? 'start' : legendAlign,
					position: showLegend === 'top' ? 'top' : showLegend === 'bottom' ? 'bottom' : undefined,
					labels: {
						font: {
							size: 11,
							weight: 400
						},
						usePointStyle: false,
						boxWidth: 14,
						boxHeight: 14,
						padding: 10,
						generateLabels: function (chart: any) {
							const datasets = chart.data.datasets;
							return datasets.map((dataset: any, i: number) => {
								const meta = chart.getDatasetMeta(i);
								const isVisible = !meta.hidden;
								return {
									text: dataset.label,
									fontColor: isVisible ? ($device.darkMode ? 'rgba(255,255,255,0.5)' : 'rgba(0,0,0,0.5)') : $device.darkMode ? 'rgba(255,255,255,0.3)' : 'rgba(0,0,0,0.3)',
									fillStyle: 'transparent',
									strokeStyle: 'transparent',
									lineWidth: 0,
									hidden: false,
									index: i,
									datasetIndex: i,
									_actualFillStyle: isVisible ? dataset.borderColor : 'transparent',
									_actualStrokeStyle: dataset.borderColor,
									_isVisible: isVisible
								};
							});
						}
					},
					onHover: function (event: any, legendItem: any, legend: any) {
						if (event.native?.target && 'style' in event.native.target) {
							(event.native.target as HTMLElement).style.cursor = 'pointer';
						}

						const chart = legend.chart;
						chart._isHoveringLegend = true;
						const hoveredIndex = legendItem.datasetIndex;

						// ignore hover if legend item is hidden/disabled
						const meta = chart.getDatasetMeta(hoveredIndex);
						const isHidden = meta.hidden === true || (meta.hidden === null && chart.data.datasets[hoveredIndex].hidden);
						if (isHidden) {
							return;
						}

						// Dim all datasets except the hovered one
						chart.data.datasets.forEach((dataset: any, index: number) => {
							const meta = chart.getDatasetMeta(index);
							if (!meta.hidden) {
								if (index === hoveredIndex) {
									// Highlight the hovered dataset
									dataset.borderWidth = 2.5;
									dataset.borderColor = dataset._originalBorderColor || dataset.borderColor;
								} else {
									// Dim other datasets
									if (!dataset._originalBorderColor) {
										dataset._originalBorderColor = dataset.borderColor;
									}
									dataset.borderWidth = 0.5;
									// Reduce opacity of other lines
									const color = dataset._originalBorderColor || dataset.borderColor;
									dataset.borderColor = color.replace(/[\d.]+\)$/g, '0.1)');
								}
							}
						});

						chart.update('none'); // Update without animation
					},
					onLeave: function (event: any, legendItem: any, legend: any) {
						if (event.native?.target && 'style' in event.native.target) {
							(event.native.target as HTMLElement).style.cursor = 'default';
						}

						const chart = legend.chart;
						chart._isHoveringLegend = false;

						// Restore all datasets to their original state (except hidden ones)
						chart.data.datasets.forEach((dataset: any, index: number) => {
							const meta = chart.getDatasetMeta(index);
							const isHidden = meta.hidden === true || (meta.hidden === null && dataset.hidden);

							if (!isHidden) {
								if (dataset._originalBorderColor) {
									dataset.borderColor = dataset._originalBorderColor;
								}
								dataset.borderWidth = 1.3;
							}
						});

						chart.update('none'); // Update without animation
					},
					onClick: function (event: any, legendItem: any, legend: any) {
						const chart = legend.chart;
						const index = legendItem.datasetIndex;
						const meta = chart.getDatasetMeta(index);

						const isCurrentlyHidden = meta.hidden === true || (meta.hidden === null && chart.data.datasets[index].hidden);

						const seriesName = chart.data.datasets[index].label;
						if (typeof series === 'object' && !Array.isArray(series)) {
							const fullKey = Object.keys(series).find((key) => key.split('_')[0] === seriesName);
							if (fullKey) {
								seriesKeys[fullKey] = isCurrentlyHidden;
								saveSeriesKeysToCookie();
							}
						}

						requestAnimationFrame(() => init());
					}
				},
				tooltip: {
					enabled: function (context: any) {
						return !context.chart._isHoveringLegend;
					},
					backgroundColor: 'rgba(0,0,0,0.9)',
					bodySpacing: 5,
					boxPadding: 5,
					padding: 12,
					position: 'cursor',
					caretPadding: 20,
					callbacks: {
						label: function (context: any) {
							let label = context.dataset.label || '';
							let datasetindex = context.datasetIndex;
							let _seriesDisplayFormatSuffix = Array.isArray(seriesDisplayFormatSuffix) ? seriesDisplayFormatSuffix[context.dataset.index] : seriesDisplayFormatSuffix;
							const value = context.parsed.y;
							const format = Array.isArray(seriesDisplayFormat) ? seriesDisplayFormat[datasetindex] : seriesDisplayFormat;

							if (format === 'currency') {
								return `${label} ${FormatString.Currency(value)} ${_seriesDisplayFormatSuffix}`;
							} else if (format === 'percentage') {
								return `${label} ${intelligentRound(value, 'percentage')}% ${_seriesDisplayFormatSuffix}`;
							} else {
								return `${label} ${intelligentRound(value, 'number')} ${_seriesDisplayFormatSuffix}`;
							}
						}
					}
				}
			},
			onClick: function (evt, activeElements) {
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
			}
			// ...lineOptions // Merge lineOptions here
		};

		if (chartJS) chartJS.destroy();

		// Helper function to draw rounded rectangle
		function roundRect(ctx: any, x: number, y: number, width: number, height: number, radius: number) {
			ctx.beginPath();
			ctx.moveTo(x + radius, y);
			ctx.lineTo(x + width - radius, y);
			ctx.quadraticCurveTo(x + width, y, x + width, y + radius);
			ctx.lineTo(x + width, y + height - radius);
			ctx.quadraticCurveTo(x + width, y + height, x + width - radius, y + height);
			ctx.lineTo(x + radius, y + height);
			ctx.quadraticCurveTo(x, y + height, x, y + height - radius);
			ctx.lineTo(x, y + radius);
			ctx.quadraticCurveTo(x, y, x + radius, y);
			ctx.closePath();
		}

		// Custom plugin to add padding around the legend
		const legendPaddingPlugin = {
			id: 'legendPadding',
			beforeInit: function (chart: any) {
				const originalFit = chart.legend.fit;
				chart.legend.fit = function () {
					originalFit.call(this);

					const padding =
						typeof legendPadding === 'number'
							? { top: legendPadding, right: legendPadding, bottom: legendPadding, left: legendPadding }
							: {
									top: legendPadding.top ?? 0,
									right: legendPadding.right ?? 0,
									bottom: legendPadding.bottom ?? 0,
									left: legendPadding.left ?? 0
								};

					this.height += padding.top + padding.bottom;
					this.width += padding.left + padding.right;

					// Store padding for use in positioning
					this._customPadding = padding;
				};
			},
			afterUpdate: function (chart: any) {
				const legend = chart.legend;
				if (legend && legend._customPadding) {
					const padding = legend._customPadding;
					// Adjust legend position based on padding
					legend.top += padding.top;
					legend.left += padding.left;
				}
			}
		};

		// Custom plugin to draw rounded legend boxes and checkmarks
		const legendCheckmarkPlugin = {
			id: 'legendCheckmark',
			beforeDraw: function (chart: any) {
				const legend = chart.legend;
				if (!legend || !legend.legendItems) return;

				legend.legendItems.forEach((item: any, index: number) => {
					const meta = chart.getDatasetMeta(item.datasetIndex);
					const isVisible = !meta.hidden;
					item.fontColor = isVisible ? ($device.darkMode ? 'rgba(255,255,255,0.5)' : 'rgba(0,0,0,0.5)') : $device.darkMode ? 'rgba(255,255,255,0.3)' : 'rgba(0,0,0,0.3)';
				});
			},
			afterDatasetsDraw: function (chart: any) {
				const legend = chart.legend;
				if (!legend || !legend.legendItems || !legend.legendHitBoxes) return;

				const ctx = chart.ctx;
				const borderRadius = 3;

				legend.legendItems.forEach((item: any, index: number) => {
					const hitBox = legend.legendHitBoxes[index];
					if (!hitBox) return;

					const boxX = hitBox.left;
					const boxY = hitBox.top;
					const boxWidth = 14;
					const boxHeight = 14;

					const meta = chart.getDatasetMeta(item.datasetIndex);
					const isVisible = !meta.hidden;

					ctx.save();

					if (isVisible) {
						ctx.fillStyle = item._actualFillStyle;
						roundRect(ctx, boxX, boxY, boxWidth, boxHeight, borderRadius);
						ctx.fill();

						const centerX = boxX + boxWidth / 2;
						const centerY = boxY + boxHeight / 2;
						const checkSize = 8;

						ctx.strokeStyle = '#ffffff';
						ctx.lineWidth = 2.5;
						ctx.lineCap = 'round';
						ctx.lineJoin = 'round';
						ctx.beginPath();
						ctx.moveTo(centerX - checkSize / 2, centerY);
						ctx.lineTo(centerX - checkSize / 4, centerY + checkSize / 2);
						ctx.lineTo(centerX + checkSize / 2, centerY - checkSize / 2);
						ctx.stroke();
					} else {
						ctx.strokeStyle = item._actualStrokeStyle;
						ctx.lineWidth = 2;
						roundRect(ctx, boxX, boxY, boxWidth, boxHeight, borderRadius);
						ctx.stroke();
					}

					ctx.restore();
				});
			}
		};

		chartJS = new Chart(refCanvas, {
			type: 'line',
			options: deepMerge(chartOptions, normalizedLineOptions),
			data: {
				labels: categories,
				datasets: chartDataset
			},
			plugins: [legendPaddingPlugin, legendCheckmarkPlugin]
		});

		chartDataset.forEach((dataset: any, index: number) => {
			if (dataset.hidden) {
				const meta = chartJS.getDatasetMeta(index);
				meta.hidden = true;
			}
		});
		chartJS.update('none');
	};

	/*kalmanjs, Wouter Bulten, MIT, https://github.com/wouterbulten/kalmanjs */
	var KalmanFilter = (function (this: any) {
		'use strict';

		function defineProperties(target, props) {
			for (var i = 0; i < props.length; i++) {
				var descriptor = props[i];
				descriptor.enumerable = descriptor.enumerable || false;
				descriptor.configurable = true;
				if ('value' in descriptor) descriptor.writable = true;
				Object.defineProperty(target, descriptor.key, descriptor);
			}
		}

		function _classCallCheck(instance: any, Constructor: any) {
			if (!(instance instanceof Constructor)) {
				throw new TypeError('Cannot call a class as a function');
			}
		}

		var KalmanFilter = (function () {
			function KalmanFilter(this: any, options?: any) {
				options = arguments.length > 0 && arguments[0] !== undefined ? arguments[0] : {};
				var R = options.R,
					Q = options.Q,
					A = options.A,
					B = options.B,
					C = options.C;

				_classCallCheck(this, KalmanFilter);

				this.R = R !== undefined ? R : 1;
				this.Q = Q !== undefined ? Q : 1;
				this.A = A !== undefined ? A : 1;
				this.B = B !== undefined ? B : 0;
				this.C = C !== undefined ? C : 1;
				this.cov = NaN;
				this.x = NaN;
			}

			defineProperties(KalmanFilter.prototype, [
				{
					key: 'filter',
					value: function filter(z) {
						var u = arguments.length > 1 && arguments[1] !== undefined ? arguments[1] : 0;

						if (isNaN(this.x)) {
							this.x = (1 / this.C) * z;
							this.cov = (1 / this.C) * this.Q * (1 / this.C);
						} else {
							var predX = this.predict(u);
							var predCov = this.uncertainty();

							// Kalman gain
							var K = predCov * this.C * (1 / (this.C * predCov * this.C + this.Q));

							// Correction
							this.x = predX + K * (z - this.C * predX);
							this.cov = predCov - K * this.C * predCov;
						}

						return this.x;
					}
				},
				{
					key: 'predict',
					value: function predict() {
						var u = arguments.length > 0 && arguments[0] !== undefined ? arguments[0] : 0;

						return this.A * this.x + this.B * u;
					}
				},
				{
					key: 'uncertainty',
					value: function uncertainty() {
						return this.A * this.cov * this.A + this.R;
					}
				},
				{
					key: 'lastMeasurement',
					value: function lastMeasurement() {
						return this.x;
					}
				},
				{
					key: 'setMeasurementNoise',
					value: function setMeasurementNoise(Q) {
						this.Q = Q;
					}
				},
				{
					key: 'setProcessNoise',
					value: function setProcessNoise(R) {
						this.R = R;
					}
				}
			]);

			return KalmanFilter;
		})();

		return KalmanFilter;
	})();

	// Add helper function
	function calculateStepSize(data: number[] | Record<string, number[]>): number | undefined {
		if (Array.isArray(data)) {
			const numbers = data.filter((n): n is number => typeof n === 'number');
			return numbers.length > 0 && Math.min(...numbers) < 0.01 ? 0.001 : undefined;
		}
		return undefined;
	}
</script>

<div class="chart-container" style="position: relative !important; height:{typeof height === 'number' ? `${height}px` : height}; width:{typeof width === 'number' ? `${width}px` : width}">
	<canvas bind:this={refCanvas} {id} class="bbCharts b-r {className}  {onChartClick ? 'c-p' : ''}" />
</div>
{#if showCheckboxes && seriesKeys && Object.keys(seriesKeys).length > 1}
	<div class="AlignRight pe-3 pb-1">
		<div class="ns flex flex-wrap gap-2">
			{#each Object.keys(seriesKeys) as key, index}
				<Checkbox bgColor={borderColors[index] ?? 'rgba(0, 100, 255, 1)'} text={key} size="xs" componentClass="nowrap" bind:checked={seriesKeys[key]} on:change={handleCheckboxChange} />
			{/each}
			<!-- <Checkbox text="USD" bgColor="rgba(0, 100, 255, 1)" size="sm" bind:checked={fiatChecked} on:check={() => handleSeries()} on:uncheck={() => handleSeries()} />
			{#if !pieSelectedLabel.startsWith('USD') && pieSelectedLabel !== 'total'}
				<Checkbox bgColor="rgba(250, 150, 0, 1)" text={pieSelectedLabel} size="sm" bind:checked={coinChecked} on:check={() => handleSeries()} on:uncheck={() => handleSeries()} />
			{/if} -->
		</div>
	</div>
{/if}

<style>
	.bbCharts {
		width: 100% !important;
		min-height: 100px !important;
	}
</style>
