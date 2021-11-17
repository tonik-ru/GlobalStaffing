<!--
    BBA Progress
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
       
-->

<script lang="ts">

  export const height = 3
  export let progress = 25
  export const min = 0
  export const max = 100
  export let className = "";
  export let kind = "primary";
  export let animated = true;
  export let speed = 4;

  let randomSpeed = Number( Math.abs(Math.random() * (0.6 - 0.1 + 0.1) + 0.1).toFixed(2));

</script>


<div class="progress w100 b-r {className}" style="height: {height}px;" class:animated={animated && progress < 100}>
    <div class="progress-bar b-r bg-{kind}" role="progressbar" style="width: {progress}%;" aria-valuenow={progress} aria-valuemin={min} aria-valuemax={max}></div>
    {#if animated && progress < 100} 
      <div class="progress-animation force-gpu b-r bg-{kind}" style="height: {height}px; animation-duration: {speed - randomSpeed}s"></div>
    {/if}
</div>

<style>
    .progress {background-color: white; position:relative;}
    .progress-animation { position:absolute; top:0; left:0; z-index: 1;opacity: 0.2; width:0%; transform: translate3d(0, 0, 0);  animation-name: changewidth;animation-iteration-count: infinite;animation-direction:forward; animation-fill-mode: forward; }

    @keyframes changewidth {
    0% {
      width: 0;
      left:0;
    }
    70% {
      width: 100%;
      right:0;
      left:0;

    }
    100% {
      width: 0%;
      right:0;
      left:100%;
    }
  }
</style>