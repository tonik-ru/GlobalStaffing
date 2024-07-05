<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	export let text: string = '';
	export let title: string = '';
	export let kind: 'danger' | 'warning' | 'info' | 'success' | 'primary' = 'primary';
	export let className: string = '';
	export let showBackground: boolean = true;
	export let customIcon: string = '';

	let kindIcon = 'warning-red';
	let kindClass = '';

	if (kind === 'warning') {
		kindIcon = 'warning-black';
		kindClass = 'text-warning';
	} else if (kind === 'info') {
		kindIcon = 'info';
		kindClass = 'text-muted';
	} else {
		kindIcon = 'warning-red';
		kindClass = '';
	}

	if (customIcon) {
		kindIcon = customIcon;
	}
</script>

<div class="bb_note d-flex flex-row gap-2 ai-{title && text ? 't' : 'c'} {showBackground ? 'bg-lightgrey p-3 b-r' : ''} {className}" role="alert">
	<SvgIcon icon={kindIcon} className={kindClass} size={title && text ? 18 : 24} />
	<div class="d-flex flex-column">
		{#if title}
			<span class="t-6 lh-1" class:lh-sm={text}>{title}</span>
		{/if}
		<span class="lh-sm fs90" class:fs90={title}>
			{text}
		</span>
	</div>
</div>

<style>
</style>
