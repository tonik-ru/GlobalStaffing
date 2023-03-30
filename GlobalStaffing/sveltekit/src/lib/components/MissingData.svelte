<!--
    BBA Missing Data
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <Link url="https://google.com" icon="close-white" iconAlign="right" text="Click here to visit" />
-->
<script lang="ts">
	import { Button } from '$lib/services/elements';
	import { src, assets } from '$lib/services/utilities/general';

	export let title = '';
	export let text = '';
	export let buttonText = 'Add New';
	export let card = false;
	export let onClick: VoidFunction;
</script>

<div class="missingDataMessage" class:card>
	<img src="{assets}/content/images/modules/missingPayees@2x.png" width="105" alt="Missing Payees" />
	{#if title != ''}
		<span class="messageTitle">{title}</span>
	{/if}
	{#if text != ''}
		<span class="messageText">{text}</span>
	{/if}
	<Button text={buttonText} kind="primary round" className="btn-w2 btn-glow AlignCenter" size="lg" {onClick} />
</div>
