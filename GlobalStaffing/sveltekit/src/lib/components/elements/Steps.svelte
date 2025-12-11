<!--
    BBA Link
    Developer: Nejc 
    Example of use:
        
-->

<script lang="ts">
	export let activeStep: number;
	export let className = '';
</script>

<div class="bbSteps !w-full {className}">
	<slot />
</div>

<style>
</style>
