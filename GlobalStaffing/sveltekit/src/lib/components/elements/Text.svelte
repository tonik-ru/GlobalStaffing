<script lang="ts">
	import { Label } from '$lib/services/elements';
	import { truncate as trunc, capitalize as capi } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';

	export let text: string;
	export let className: string = '';
	export let truncate: boolean = false;
	export let capitalize: boolean = false;
	export let cutAt: number | false = false;

	let textCut = '';

	onMount(() => {
		// text = handleTextCut(text);
	});

	const handleTextCut = () => {
		text = 'Lorem ipsum aasd asd aksdlas kdlasdkasld kasldk';
		textCut = text;
		if (truncate) {
			textCut = trunc(text, cutAt as number);
		}
		if (capitalize) {
			textCut = capi(text);
		}
		if (cutAt !== false && text.length > cutAt) {
			textCut = text.slice(0, cutAt) + '...';
		}
		return textCut;
	};

	$: {
		textCut = handleTextCut();
	}
</script>

{#key cutAt}
	<span class={className} data-tip={text}>
		{textCut}
	</span>
{/key}
