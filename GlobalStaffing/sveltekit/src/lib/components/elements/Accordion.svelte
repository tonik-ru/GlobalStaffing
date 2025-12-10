<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { fly } from 'svelte/transition';
	import Storage from '$lib/services/utilities/storage';
	import { onMount } from 'svelte';

	export let id: string = '';
	export let title: string = '';
	export let open: boolean = false;
	export let className: string = '';
	export let contentClassName: string = '';

	const randomID = Math.random().toString(36).substring(2, 15) + Math.random().toString(36).substring(2, 15);
	const storage = new Storage();

	onMount(() => {
		if (id) {
			const storedAcc = storage.get('bbAcc') ?? '';
			const storedAddObject = storedAcc ? JSON.parse(storedAcc) : {};
			open = storedAddObject[id] === 'true';
		}
	});

	const handleClick = (node: Event) => {
		const target = node.target as HTMLElement;
		if (target) {
			if (target.closest('.bbAccordion_header') || target.classList.contains('bbAccordion_content')) {
				open = !open;
				if (id) {
					const storedAcc = storage.get('bbAcc') ?? '';
					const storedAddObject = storedAcc ? JSON.parse(storedAcc) : {};
					if (open) {
						storedAddObject[id] = String(open);
					} else {
						delete storedAddObject[id];
					}
					storage.set('bbAcc', JSON.stringify(storedAddObject));
				}
			}
		}
	};
</script>

<div id={id ?? `bbAcc-${randomID}`} class="bbAccordion b-1 b-r p-0 {className}" on:click={handleClick} on:keyup={(e) => e.key === 'Enter' && handleClick(e)} role="button" tabindex="0">
	<div class="bbAccordion_header ns c-p bg-whitesmoke b-r flex flex-row items-center justify-between gap-2 px-2 py-1">
		<span class="t-6 fs90">{title}</span>
		<SvgIcon icon="arrow-down" className={open ? 'r180' : ''} size={11} />
	</div>
	{#if open}
		<div in:fly={{ y: -50, duration: 100 }} class="bbAccordion_content bt-1 p-2 {contentClassName}">
			<slot />
		</div>
	{/if}
</div>

<style>
</style>
