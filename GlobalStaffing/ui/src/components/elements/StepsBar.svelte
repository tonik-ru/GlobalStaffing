<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
	export let steps = [];
	export let activeStep = null;
	export let className = '';
	export let completed = false;

	$: active = activeStep ? activeStep : '';

	$: activeIndex = steps ? steps.findIndex((step) => step.step == active) : 0;

	function handleActiveTab(step) {
		activeStep = null;
		active = step.name;
		if (step.step) {
			// that active component can be loaded outside
			activeStep = step.step;
		}
	}
</script>

<div class="bbStepsBar w100 d-flex flex-row align-items-center {className}">
	{#each steps as step, i}
		<span class="flex-1 {!completed && i == activeIndex ? 'active' : i < activeIndex ? 'done' : !completed ? '' : 'done'}"><i />{step.name}</span>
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
		padding-top: 5px;
		color: #bec6d0;
	}
	.bbStepsBar > span::before {
		content: '';
		display: block;
		width: 16px;
		height: 16px;
		z-index: 2;
		background: var(--border-color);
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
		background: #eaeaea;
	}
	.bbStepsBar > span.done {
		color: #51af2b;
	}
	.bbStepsBar > span.done::before {
		width: 24px;
		height: 24px;
		top: -24px;
		left: calc(50% - 12px);
		background: url(/ui/public/content/icons/check-white.svg) center center no-repeat #77d351;
		background-size: 13px 13px;
	}
	.bbStepsBar > span.done::after {
		background: #77d351;
	}
	.bbStepsBar > span.active {
		color: #13171e;
	}
	.bbStepsBar > span.active::before {
		transform: scale(1);
		border: 3px solid white;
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
		top: -2px;
		left: -2px;
		width: 24px;
		height: 24px;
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
