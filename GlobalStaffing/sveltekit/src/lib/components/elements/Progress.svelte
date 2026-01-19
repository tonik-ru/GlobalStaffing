<script lang="ts">
	import { eTransactionStatus } from '$lib/services/misc/types';
	import { reducedMotionStore } from '$lib/services/misc/reducedMotion';

	export let height: number = 3,
		min = 0,
		max = 100,
		required = false,
		minRequiredAmount = 100;

	export let progress = 25,
		confirmStatus: eTransactionStatus | undefined = undefined,
		className = '',
		animated = true,
		speed = 4;

	export let background: 'success' | 'warning' | 'error' | 'info' | 'primary' | 'default' | 'white' = 'white';
	export let kind: 'success' | 'warning' | 'error' | 'info' | 'primary' | 'default' | 'danger' = 'primary';

	$: shouldAnimate = animated && !$reducedMotionStore;

	if (progress === 100) {
		animated = false;
		speed = 0;
		kind = 'success';
	}

	$: if (!$$props.kind && confirmStatus !== undefined) {
		if (confirmStatus === eTransactionStatus.Complete) {
			kind = 'success';
		} else if (confirmStatus === eTransactionStatus.Cancelled) {
			kind = 'warning';
		} else if (confirmStatus === eTransactionStatus.Pending) {
			kind = 'primary';
		} else {
			kind = 'primary';
		}
	}

	let error = false;

	$: if (progress === minRequiredAmount) {
		error = false;
	} else {
		error = true;
	}

	let randomSpeed = Number(Math.abs(Math.random() * (0.6 - 0.1 + 0.1) + 0.1).toFixed(2));
</script>

{#if progress}
	<div
		class="progress bg-{background} bbProgress w-full! b-r {className}"
		class:error
		style="height: {height}px;"
		class:animated={shouldAnimate && progress < 100}
		data-required={required}
		data-reached={progress}
		data-minrequired={minRequiredAmount}
	>
		<div class="progress-bar b-r bg-{kind}" role="progressbar" style="width: {progress}%;" aria-valuenow={progress} data-valuemin={min} data-valuemax={max} />
		{#if shouldAnimate && progress < 100}
			<div class="progress-animation force-gpu b-r bg-{kind}" style="height: {height}px; animation-duration: {speed - randomSpeed}s" />
		{/if}
	</div>
{/if}

<style>
	.progress {
		position: relative;
	}
	.progress.bg-default {
		background: var(--bg-default);
	}
	.progress.bg-white {
		background: var(--bg-white);
	}
	.progress.bg-success {
		background: var(--bg-success);
	}
	.progress.bg-warning {
		background: var(--bg-warning);
	}
	.progress.bg-error {
		background: var(--bg-error);
	}
	.progress.bg-frame {
		background: var(--bg-frame);
	}
	.progress.bg-frame-alt {
		background: var(--bg-frame-alt);
	}
	.progress.bg-whitesmoke {
		background: var(--bg-whitesmoke);
	}
	.progress.bg-darksmoke {
		background: var(--bg-darksmoke);
	}
	.progress.bg-primary {
		background: var(--bg-primary);
	}
	.progress.bg-primary-alt {
		background: var(--bg-primary-alt);
	}
	.progress.bg-primary-rgb {
		background: var(--bg-primary-rgb);
	}

	.progress-bar.bg-default {
		background-color: #5e5e5e7a;
	}
	.progress-animation {
		position: absolute;
		top: 0;
		left: 0;
		z-index: 1;
		opacity: 0.3;
		width: 0%;
		transform: translate3d(0, 0, 0);
		animation-name: changewidth;
		animation-iteration-count: infinite;
		animation-direction: forward;
		animation-fill-mode: forward;
	}

	@keyframes changewidth {
		0% {
			width: 0;
			left: 0;
		}
		70% {
			width: 100%;
			right: 0;
			left: 0;
		}
		100% {
			width: 0%;
			right: 0;
			left: 100%;
		}
	}
</style>
