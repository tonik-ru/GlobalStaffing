<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->

<script lang="ts">

	export let activeStep:number;
	export let className = "";

</script>

<div class="bbSteps w100 {className}">
  
	<slot/>
	
</div>

<style>

</style>