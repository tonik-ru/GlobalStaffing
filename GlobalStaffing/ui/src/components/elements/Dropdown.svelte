<!--<svelte:options tag="bba-dropdown" />-->

<script lang="ts">
	export let value = 0;
</script>

<select bind:value={value} class="form-control">
    <option value="0">Test 1</option>
    <option value="1">Test 2</option>
</select>

selected is: {value}

<style>
    select {background: red;}
</style>

