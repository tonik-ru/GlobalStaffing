<script lang="ts">
	import { SvgIcon, Link } from '$lib/services/elements';
	export let text: string = '';
	export let title: string = '';
	export let kind: 'danger' | 'warning' | 'info' | 'success' | 'primary' = 'primary';
	export let className: string = '';
	export let titleClassName: string = '';
	export let textClassName: string = '';
	export let showBackground: boolean = true;
	export let customIcon: string = '';
	export let shortenMessage: boolean = false;
	export let shortenAt: number = 150;
	export let iconSize: number | undefined = undefined;

	$: kindIcon = 'warning-red';
	$: kindClass = '';
	$: showAllText = false;

	$: if (kind === 'warning') {
		kindIcon = 'warning-black';
		kindClass = 'text-warning';
	} else if (kind === 'info') {
		kindIcon = 'outline/info';
		kindClass = 'text-muted';
	} else {
		kindIcon = 'warning-red';
		kindClass = '';
	}

	$: if (customIcon) {
		kindIcon = customIcon;
	}
</script>

<div class="bb_note d-flex flex-row gap-2 ai-{title && text ? 's' : 's'} {showBackground ? 'bg-lightgrey p-3 b-r' : ''} {className}" role="alert">
	<SvgIcon icon={kindIcon} className={kindClass} size={iconSize ?? (title && text ? 18 : 18)} style="margin-top:{title && text ? '-1px' : '2px'};" />
	<div class="d-flex flex-column">
		{#if title}
			<span class="t-6 lh-1 {titleClassName}" class:lh-sm={text}>{title}</span>
		{/if}
		<span class="lh-sm fs90 mt-1 text-neutral wb-word {textClassName}" class:fs90={title}>
			{#if !shortenMessage || showAllText}
				{text}
			{:else}
				{text.slice(0, shortenAt)}
				{#if text.length > shortenAt}
					...
					<Link text="Show More" size="xs" kind="primary" className="ms-1 dib" onClick={() => (showAllText = true)} />
				{/if}
			{/if}
			{#if showAllText && text.length > shortenAt}
				<Link text="Show Less" size="xs" kind="primary" className="ms-1 dib" onClick={() => (showAllText = false)} />
			{/if}
		</span>
	</div>
</div>

<style>
</style>
