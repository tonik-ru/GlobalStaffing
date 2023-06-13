<script lang="ts">
	import { Label } from '$lib/services/elements';
	import { truncate as trunc, capitalize as capi } from '$lib/services/utilities/format';
	import { onMount } from 'svelte';

	export let text: string;
	export let className: string = '';
	export let truncate: boolean = false;
	export let capitalize: boolean = false;
	export let cutAt: number | false = false;

	onMount(() => {
		if (truncate) {
			text = trunc(text, cutAt as number);
		}
		if (capitalize) {
			text = capi(text);
		}
		if (cutAt !== false && text.length > cutAt) {
			text = text.slice(0, cutAt) + '...';
		}
	});
</script>

<span class={className}>
	{text}
</span>
