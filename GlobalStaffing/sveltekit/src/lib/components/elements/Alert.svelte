<script lang="ts">
	export let text: string = '';
	export let title: string = '';
	export let kind: 'danger' | 'warning' | 'info' | 'success' | 'primary' = 'primary';
	export let className: string = '';
</script>

<div class="bbAlert alert-{kind} {className} " role="alert">
	{#if title}
		<span class="alert-heading db t-6">{title}</span>
	{/if}
	{text}
</div>

<style>
	.bbAlert {
		border: 1px solid transparent;
		border-radius: 0.25rem;
		padding: 0.5rem 0.5rem;
		position: relative;
	}
</style>
