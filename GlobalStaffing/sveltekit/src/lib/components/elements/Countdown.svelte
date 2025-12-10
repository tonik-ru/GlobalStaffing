<script lang="ts">
	import { createEventDispatcher, onDestroy } from 'svelte';
	import { tweened } from 'svelte/motion';
	import { linear as easing } from 'svelte/easing';
	import { fly } from 'svelte/transition';

	const dispatch = createEventDispatcher();

	export let countdown = 60;
	export let devideFactor = 1;
	export let className = '';
	export let componentClass = '';
	export let timerClass = '';
	export let circle = true;
	export let tiny = false;
	export let restartOnReachEnd = false;
	export let isClock = false;
	export let reverse = false;
	export let pause = false;
	export let pulse: boolean | number = false;
	export let timeBasedClass = { timeleft: 3, class: '' };
	// supported classes: "danger"

	let timeBasedClassExtract = '';
	let pulseClass = pulse === true ? 'pulse' : '';

	if (isClock) {
		countdown = 60 / devideFactor;
	}

	let now = Date.now();
	let end = now + countdown * 1000;

	let count: number, h: number, m: number, s: number;
	$: {
		count = Math.round((end - now) / 1000);
		let t = new Date().getSeconds();
		if (isClock) {
			count = countdown - t;
			if (count < 0) {
				count = count + countdown;
			}
			h = Math.floor(count / 3600);
			m = Math.floor((count - h * 3600) / 60);
			s = count - h * 3600 - m * 60;
			if (restartOnReachEnd && s < 1) {
				s = countdown;
				offset.set(1, { duration: 0 });
				rotation.set(360, { duration: 0 });
			}
		} else {
			h = Math.floor(count / 3600);
			m = Math.floor((count - h * 3600) / 60);
			s = count - h * 3600 - m * 60;
		}

		offset.set(Math.max(count - 1, 0) / countdown + (reverse ? 1 : 0));
		rotation.set((Math.max(count - 1, 0) / countdown + (reverse ? 1 : 0)) * 360);

		if (timeBasedClass && timeBasedClass.class && count <= timeBasedClass.timeleft) {
			timeBasedClassExtract = timeBasedClass.class;
		} else {
			timeBasedClassExtract = '';
		}

		if (typeof pulse == 'number') {
			if (count <= pulse) {
				pulseClass = 'pulse';
			} else {
				pulseClass = '';
			}
		}
	}

	// $:console.log(count);

	let reset = false;
	function updateTimer() {
		now = Date.now();
	}

	let interval = setInterval(updateTimer, 1000);
	$: if (pause) {
		clearInterval(interval);
	} else {
		clearInterval(interval);
		setInterval(updateTimer, 1000);
	}

	$: if (count === 0 && !pause) {
		clearInterval(interval);
		dispatch('done');
		if (restartOnReachEnd) {
			timeBasedClassExtract = '';
			if (typeof pulse == 'number') {
				pulseClass = '';
			}
			handleReset();
		}
	}

	const duration = 1000;

	let offset = tweened(1, { duration });
	let rotation = tweened(360, { duration });

	function handleReset() {
		reset = true;
		offset.set(1, { duration: 0 });
		rotation.set(360, { duration: 0 });
		now = Date.now();
		end = now + countdown * 1000;
		interval = setInterval(updateTimer, 1000);
	}

	function padValue(value: number | string, length = 2, char = '0') {
		const { length: currentLength } = value.toString();
		if (currentLength >= length) return value.toString();
		return `${char.repeat(length - currentLength)}${value}`;
	}

	onDestroy(() => {
		clearInterval(interval);
		window.removeEventListener('blur', handleBlur);
	});

	//if window/tab blur and timer is out, the run done event
	const handleBlur = () => {
		console.log('blur', count);
		if (count === 0) {
			dispatch('done');
		}
	};
	window.addEventListener('blur', handleBlur);
</script>

<main class="{className} {timeBasedClassExtract} {tiny ? 'tiny' : ''} {reverse ? 'reverse' : ''} {pulseClass} {circle ? 'circle' : ''}">
	{#if circle}
		<svg
			in:fly={{ y: -5 }}
			viewBox={tiny ? '-4 -4 8 8' : '-50 -50 100 100'}
			preserveAspectRatio="xMaxYMax meet"
			width={circle ? (tiny ? 1 : 250) : 300}
			height={circle ? (tiny ? 1 : 250) : 80}
			class={componentClass}
			{...$$restProps}
		>
			<title>Remaining: {count}</title>
			{#if circle}
				<g fill="none" stroke="currentColor" stroke-width={tiny ? 1.2 : 2}>
					<circle class="cd_emptycircle" stroke="currentColor" r={tiny ? '3' : '46'} />
					<path
						class="cd_fillcircle"
						stroke="hsl(208, 100%, 50%)"
						d={tiny ? 'M 0 -3 a 3 3 0 0 0 0 6 3 3 0 0 0 0 -6' : 'M 0 -46 a 46 46 0 0 0 0 92 46 46 0 0 0 0 -92'}
						pathLength="1"
						stroke-dasharray="1"
						stroke-dashoffset={$offset}
					/>
				</g>
				{#if !tiny}
					<g fill="hsl(208, 100%, 50%)" stroke="none">
						<g transform="rotate({$rotation})">
							<g transform="translate(0 -46)">
								<circle r="4" />
							</g>
						</g>
					</g>
				{/if}
			{/if}

			{#if !tiny}
				<g fill="currentColor" text-anchor="middle" dominant-baseline="baseline" font-size={circle ? 13 : 80}>
					<text x="-3" y={circle ? 6.5 : 10}>
						{#each Object.entries({ h, m, s }) as [key, value], i}
							{#if countdown > 60 ** (2 - i)}
								<tspan dx="3" font-weight="bold">{padValue(value)}</tspan><tspan dx="0.5" font-size={circle ? 7 : 50}>{key}</tspan>
							{/if}
						{/each}
					</text>
				</g>
			{/if}
		</svg>
	{/if}

	{#if !circle}
		<div class="countDownTimer h4 flex items-end gap-0 {timerClass}">
			{#if count > 0}
				{#each Object.entries({ h, m, s }) as [key, value], i}
					{#if countdown > 60 ** (2 - i)}
						<span class="fs120 t-8" style="line-height:1em">{padValue(value)}</span>
						<span class="fs80 t-4" style="line-height:1em; margin-right:1px; position:relative; bottom:1.5px;">{key}</span>
					{/if}
				{/each}
			{:else}
				EXPIRED
			{/if}
		</div>
	{/if}

	<!-- <div in:fly={{ y: -10, delay: 120 }}>
    <button on:click={handleNew}>New timer</button>

    {#if isPaused}
      <button disabled={isResetting || count === 0} on:click={handleStart}>
        <span class="visually-hidden">Start timer</span>

        <svg viewBox="-50 -50 100 100" width="30" height="30">
          <g
            fill="none"
            stroke="currentColor"
            stroke-width="20"
            stroke-linecap="round"
            stroke-linejoin="round"
          >
            <path d="M -25 -40 l 60 40 -60 40z" />
          </g>
        </svg>
      </button>
    {:else}
      <button disabled={isResetting || count === 0} on:click={handlePause}>
        <span class="visually-hidden">Pause timer</span>
        <svg viewBox="-50 -50 100 100" width="30" height="30">
          <g
            fill="none"
            stroke="currentColor"
            stroke-width="20"
            stroke-linecap="round"
            stroke-linejoin="round"
          >
            <path d="M -25 -30 v 60 m 50 0 v -60" />
          </g>
        </svg>
      </button>
    {/if}

    <button on:click={handleReset}>Reset timer</button>
  </div> -->
</main>

<style>
	main.circle {
		padding: 0rem 1rem;
	}
	main svg {
		transform-origin: center;
	}
	main.tiny svg {
		transform: scale(1.06);
	}
	main.tiny.reverse:not(.danger) circle.cd_emptycircle {
		color: var(--bg-default) !important;
	}
	main.danger circle.cd_emptycircle {
		color: #ff666635 !important;
	}
	main.danger path.cd_fillcircle {
		stroke: #c11d1de0 !important;
	}

	main.pulse svg {
		animation-name: pulse;
		animation-duration: 1s;
		animation-timing-function: cubic-bezier(0.64, -0.08, 0.13, 1.45);
		animation-direction: reverse;
		animation-iteration-count: infinite;
		animation-play-state: running;
	}

	main > svg {
		width: 100%;
		height: auto;
		display: block;
		margin: 0 auto;
	}

	div {
		display: flex;
		align-items: center;
		justify-content: space-between;
	}

	@supports (display: grid) {
		div {
			display: grid;
			grid-template-columns: repeat(3, minmax(0, 1fr));
			justify-content: initial;
			justify-items: center;
		}
	}

	@keyframes pulse {
		0% {
			transform: scale(1.05);
		}

		50% {
			transform: scale(1.2);
		}

		100% {
			transform: scale(1.05);
		}
	}
</style>
