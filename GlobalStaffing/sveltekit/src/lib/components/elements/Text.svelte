<script lang="ts">
	import { device } from '$lib/services/utilities/general';
	import { truncate as trunc, capitalize as capi, shorten } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';
	import Clipboard from './Clipboard.svelte';

	export let text: string;
	export let className: string = '';
	export let truncate: boolean = false;
	export let capitalize: boolean = false;
	export let cutAt: number = 0;
	export let tooltip = true;
	export let clipboard: boolean = false;

	let textCut = '';

	onMount(() => {
		if (!$device.desktop) {
			tooltip = false;
		}
		// text = handleTextCut(text);
	});

	const handleTextCut = () => {
		textCut = text;
		if (truncate) {
			textCut = trunc(text, cutAt);
		} else if (cutAt > 0 && text.length > cutAt) {
			textCut = text.slice(0, cutAt) + '...';
		} else {
			tooltip = false;
		}
		if (capitalize) {
			textCut = capi(text);
		}

		return textCut;
	};

	$: {
		textCut = handleTextCut();
	}
</script>

{#key cutAt}
	<span class="bbText {clipboard ? 'd-flex ai-c' : ''} {className}" data-tip-interact={tooltip ? (text.length > 300 ? text.slice(0, 300) + '...' : text) : undefined}>
		{textCut}
		{#if clipboard}
			<Clipboard clipboard={text} tooltip={false} />
		{/if}
	</span>
{/key}
