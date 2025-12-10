<script lang="ts">
	import { SvgIcon } from '$lib/services/elements';
	import { fly } from 'svelte/transition';
	import { quadInOut } from 'svelte/easing';

	export let icon: string,
		delay: number,
		onClick: any = undefined,
		onKeyup: any = undefined,
		className: string = '',
		menuTitle: string;
</script>

<div
	in:fly={{ y: 15, delay: delay, duration: 200, easing: quadInOut }}
	class="bg-lightgrey card-hover b-r p20 flex flex-col items-center justify-center {className}"
	role="button"
	tabindex="0"
	on:keyup={(e) => e.key === 'Enter' && onKeyup()}
	on:click={onClick}
>
	<SvgIcon icon="/nopack/multicolor/{icon}" className="mb-3" size="sm" />
	<span class="t-6 fs90">{menuTitle}</span>
</div>

<style>
	.card-hover:hover {
		background-color: var(--bg-white);
		box-shadow: var(--shadow-ss);
	}

	div.card-hover > span {
		text-align: center;
	}
</style>
