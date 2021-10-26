<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->

<script lang="ts">

  export let steps = []
  export let activeStep = null;
  export let className = "";

  $: active = activeStep ? activeStep : "";

  function handleActiveTab(step){
      activeStep = null;
      active = step.name;
      if(step.step){ // that active component can be loaded outside
        activeStep = step.step
      }
    }

</script>

<div class="bbSteps w100 d-flex flex-row align-items-center {className}">
  {#each steps as step,i }
    <span class="flex-1 {active == step.step ? "active" : steps[i+1] && steps[i+1].step == active ? "done" : ""}"><i></i>{step.name}</span>
  {/each}
</div>

<style>
	.bbSteps {max-width:850px;}
	.bbSteps > span { font-size: 12px; font-weight: 600; position: relative; display: table-cell; text-align: center; vertical-align: middle; padding-top: 5px; color: #bec6d0; }
	.bbSteps > span::before { content: ""; display: block; width: 16px; height: 16px; z-index: 2; background: #ececec; border-radius: 50%; position: absolute; top: -20px; left: calc(50% - 8px); }
	.bbSteps > span::after { content: ""; display: block; width: 100%; height: 2px; position: absolute; top: -13px; left: 50%; background: #eaeaea; }
	.bbSteps > span.done { color: #51af2b; }
	.bbSteps > span.done::before { width: 24px; height: 24px; top: -24px; left: calc(50% - 12px); background: url(/ui/src/content/icons/check-white.svg) center center no-repeat #77d351; background-size: 13px 13px; }
	.bbSteps > span.done::after { background: #77d351; }
	.bbSteps > span.active { color: #13171E; }
	.bbSteps > span.active::before {transform: scale(1);border: 3px solid white;background: linear-gradient(10deg, #f79533, #f37055, #ef4e7b, #a166ab, #5073b8, #1098ad, #07b39b, #6fba82); border-radius: 50%; z-index: 3; animation: animatedgradient 3.5s ease alternate infinite; -webkit-animation: animatedgradient 3.5s ease alternate infinite; background-size: 300% 300%;}
	.bbSteps > span.active i { border-width: 3px; background: white; border-radius: 50%; width: 19px; height: 19px; display: block; position: absolute; top: -22px; z-index: 1; left: calc(50% - 10px); }
	.bbSteps > span.active i::after { content: ''; position: absolute; top: -2px; left: -2px; width: 24px; height: 24px; background: linear-gradient(60deg, #f79533, #f37055, #ef4e7b, #a166ab, #5073b8, #1098ad, #07b39b, #6fba82); border-radius: 50%; z-index: -1; animation: animatedgradient 3s ease alternate infinite; -webkit-animation: animatedgradient 3s ease alternate infinite; background-size: 300% 300%; }

  .bbSteps > span:last-of-type::after { display:none;}

  @keyframes animatedgradient {
		0% { background-position: 0% 50%; }
		50% { background-position: 100% 50%; }
		100% { background-position: 0% 50%; }
	}
	@-webkit-keyframes animatedgradient {
		0% { background-position: 0% 50%; }
		50% { background-position: 100% 50%; }
		100% { background-position: 0% 50%; }
	}
</style>