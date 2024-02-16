<script lang="ts">
	type T = $$Generic;
	export let items: Array<T>;
	export let gutter: 1 | 2 | 3 | 4 | 5 = 5;
	export let className = '';
</script>

<div class="bbDG2 {className}">
	{#each items as item, i}
		<slot {item} />
	{/each}
</div>
