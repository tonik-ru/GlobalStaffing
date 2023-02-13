<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
	import { scale } from 'svelte/transition';
	import { onMount } from 'svelte';
	export let steps: any = [];
	export let activeStep: any = null;
	export let className = '';
	export let completed = false;

	$: active = activeStep ? activeStep : '';

	$: activeIndex = steps ? steps.findIndex((step: any) => step.step == active) : 0;

	let isMounted = false;
	onMount(() => {
		isMounted = true;
	});

	function handleActiveTab(step: any) {
		activeStep = null;
		active = step.name;
		if (step.step) {
			// that active component can be loaded outside
			activeStep = step.step;
		}
	}
</script>

<div class="bbStepsBar w100 d-flex flex-row ai-c {className}">
	{#each steps as step, i}
		<span in:scale={{ duration: 500, start: isMounted ? 0.8 : 1 }} class="flex-1 {!completed && i == activeIndex ? 'active' : i < activeIndex ? 'done' : !completed ? '' : 'done'}"
			><i />{step.name}</span>
	{/each}
</div>

<style>
	.bbStepsBar {
		max-width: 850px;
	}
	.bbStepsBar > span {
		font-size: 12px;
		font-weight: 600;
		position: relative;
		display: table-cell;
		text-align: center;
		vertical-align: middle;
		padding-top: 2px;
		color: var(--text-muted-light);
	}
	.bbStepsBar > span::before {
		content: '';
		display: block;
		width: 16px;
		height: 16px;
		z-index: 2;
		background: var(--border-color-light);
		border-radius: 50%;
		position: absolute;
		top: -20px;
		left: calc(50% - 8px);
	}
	.bbStepsBar > span::after {
		content: '';
		display: block;
		width: 100%;
		height: 2px;
		position: absolute;
		top: -13px;
		left: 50%;
		background: var(--border-color-light);
	}
	.bbStepsBar > span.done {
		color: #51af2b;
	}
	.bbStepsBar > span.done::before {
		width: 19px;
		height: 19px;
		top: -20px;
		left: calc(50% - 10px);
		background: url(/assets/content/icons/check-white.svg) center center no-repeat #77d351;
		background-size: 11px 11px;
	}
	.bbStepsBar > span.done::after {
		background: #77d351;
	}
	.bbStepsBar > span.active {
		color: var(--text-color);
	}
	.bbStepsBar > span.active::before {
		transform: scale(1);
		border: 3px solid var(--border-color-light);
		background: linear-gradient(10deg, #f79533, #f37055, #ef4e7b, #a166ab, #5073b8, #1098ad, #07b39b, #6fba82);
		border-radius: 50%;
		z-index: 3;
		animation: animatedgradient 3.5s ease alternate infinite;
		-webkit-animation: animatedgradient 3.5s ease alternate infinite;
		background-size: 300% 300%;
	}
	.bbStepsBar > span.active i {
		border-width: 3px;
		background: var(--bg-white);
		border-radius: 50%;
		width: 19px;
		height: 19px;
		display: block;
		position: absolute;
		top: -22px;
		z-index: 1;
		left: calc(50% - 10px);
	}
	.bbStepsBar > span.active i::after {
		content: '';
		position: absolute;
		top: 0px;
		left: 0px;
		width: 20px;
		height: 20px;
		background: linear-gradient(60deg, #f79533, #f37055, #ef4e7b, #a166ab, #5073b8, #1098ad, #07b39b, #6fba82);
		border-radius: 50%;
		z-index: -1;
		animation: animatedgradient 3s ease alternate infinite;
		-webkit-animation: animatedgradient 3s ease alternate infinite;
		background-size: 300% 300%;
	}

	.bbStepsBar > span:last-of-type::after {
		display: none;
	}
</style>
