<!--
    BBA Label
    Developer: Nejc 
    Example of use:
        <Label text="Label Text" LabelFor="" />
-->
<script lang="ts">
	import { onMount } from 'svelte';

	import { SvgIcon, Tip } from '$lib/services/elements';

	export let text: string = '';
	export let subText: string = '';
	export let className: string = '';
	export let labelFor: string = '';
	export let tip = '';
	export let tipClass: string = '';
	export let tipSize: number = 16;

	let includesAsterisk = false;
	onMount(() => {
		if (text.includes('*')) {
			includesAsterisk = true;
		}
	});
	$: if (text) {
		includesAsterisk = text.includes('*');
	}
</script>

<label class="form-label ns {className}" for={labelFor}>
	<div>
		<div class="d-flex flex-row gap-1 ac-c">
			{#if !includesAsterisk}
				{text}
			{:else}
				{text.split('*')[0]}
				<span class="text-danger"> *</span>
				{#if text.split('*')[1]}
					{text.split('*')[1]}
				{/if}
			{/if}

			{#if tip}
				<Tip tooltip={tip.length < 80 ? tip : undefined} title={text} text={tip} className={tipClass} size={tipSize} />
			{/if}
		</div>
		{#if subText}
			<span class="fs80 lh-1 d-flex flex-1">
				{subText}
			</span>
		{/if}
	</div>
</label>
