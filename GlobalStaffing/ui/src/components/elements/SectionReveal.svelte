<!--
    BBA Section Reveal
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->

<script lang="ts">
  import {SvgIcon} from '../../services/elements';
  import { scale, fly } from 'svelte/transition';

  export let text : string = 'Advanced Options';
  export let className : string = '';

  let reveal = false;

</script>

<div class="BBSR d-flex flex-column align-content-center justify-content-center gap-3 w100 {className}">
  {#if reveal}
    <div in:fly={{y:-50, duration:250}} class="w100">
      <slot/>
    </div>
  {/if}
  {#if !reveal} <!-- hide reveal button once revealed // see how public reacts to this feature, if complains bring back option to hide again by removing this IF-->
    <span class="BBSR_trig c-p text-center ns p-r" on:click={()=> reveal = !reveal} class:active={reveal}>
      <span class="AlignCenter br-100 p-r t-6 z2 lh-1 d-inline-flex align-self-center flex-row align-content-center justify-content-center gap-2">
        {text} <SvgIcon icon="arrow-down" className={reveal ? "r180" : ""} size={13} />
      </span>
    </span>
  {/if}
</div>

<style>
  .BBSR_trig:after {content: ""; width:100%; height:2px; border-radius:20px; background:var(--bg-default); position:absolute; top:50%; left:0; z-index: 1;}
  .BBSR_trig:hover:after {background: var(--bg-default-hover);}
  .BBSR_trig > span {background: var(--bg-default); font-size:12px; padding:8px 15px;}
  .BBSR_trig:hover > span {background: var(--bg-default-hover); font-size:12px; padding:8px 15px;}
</style>