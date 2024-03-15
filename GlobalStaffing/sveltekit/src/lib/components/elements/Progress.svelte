<!--
    BBA Progress
    Developer: Nejc 
    Example of use:
       
-->
<script lang="ts">
	import { eTransactionStatus } from '$lib/services/misc/types';
	import { tweened } from 'svelte/motion';

	export let height: number = 3,
		min = 0,
		max = 100,
		required = false,
		minRequiredAmount = 100;

	export let progress = 25,
		confirmStatus: eTransactionStatus | undefined = undefined,
		className = '',
		kind = 'primary',
		animated = true,
		speed = 4;

	if (progress === 100) {
		animated = false;
		speed = 0;
		kind = 'success';
	}

	if (!$$props.kind && confirmStatus !== undefined) {
		switch (confirmStatus) {
			case eTransactionStatus.Complete:
				kind = 'success';
				break;
			case eTransactionStatus.Cancelled:
				kind = 'warning';
				break;
			case eTransactionStatus.Pending:
				kind = 'primary';
				break;
			default:
				kind = 'primary';
				break;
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
		class="progress bbProgress w100 b-r {className}"
		class:error
		style="height: {height}px;"
		class:animated={animated && progress < 100}
		data-required={required}
		data-reached={progress}
		data-minrequired={minRequiredAmount}
	>
		<div class="progress-bar b-r bg-{kind}" role="progressbar" style="width: {progress}%;" aria-valuenow={progress} data-valuemin={min} data-valuemax={max} />
		{#if animated && progress < 100}
			<div class="progress-animation force-gpu b-r bg-{kind}" style="height: {height}px; animation-duration: {speed - randomSpeed}s" />
		{/if}
	</div>
{/if}

<style>
	.progress {
		background-color: white;
		position: relative;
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
