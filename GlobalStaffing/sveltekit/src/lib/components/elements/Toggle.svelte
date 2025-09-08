<script lang="ts">
	import { getContext } from 'svelte';
	import { createEventDispatcher } from 'svelte';
	import SpinLoader from '../loaders/SpinLoader.svelte';

	export let text: any = '',
		onClick: any = undefined,
		kind: any = 'button', // button, pill
		size: string = '',
		className: string = '',
		checked = false,
		required = false;

	const dispatch = createEventDispatcher();

	let ref;
	let group = getContext('ToggleGroup');
	let loading = false;
	// show loader icon while onClick is running
	const onClickHandler = async () => {
		if (onClick) {
			const rW = ref.style.width;
			ref.style.width = ref.offsetWidth + 'px';
			loading = true;
			Promise.resolve(onClick()).then(() => {
				ref.style.width = rW;
				loading = false;
			});
		}
	};
</script>

<div
	bind:this={ref}
	class="bbToggle {kind} {kind == 'button' ? (checked ? 'btn btn-primary' : 'btn btn-default s__3') : ''} {kind == 'pill'
		? checked
			? 'btn btn-primary round'
			: 'btn btn-default round'
		: ''} {className} {size != '' ? 'btn-' + size : ''}"
	class:active={checked}
	on:click|preventDefault={onClickHandler}
	on:keypress={(e) => e.key === 'Enter' && onClickHandler()}
	role="button"
	tabindex="0"
	data-required={required || undefined}
	aria-checked={(required && checked) || undefined}
	{...$$restProps}
>
	{#if loading}
		<SpinLoader size={16} transparent delay={false} />
	{:else}
		<slot />{text}
	{/if}
</div>
