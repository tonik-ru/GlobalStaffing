<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->

<script lang="ts">

	export let step:number;
	export let className = "";

</script>

<div class="bbStep w100 {className}" data-step={step}>
  <slot/>
</div>

<style>

</style>