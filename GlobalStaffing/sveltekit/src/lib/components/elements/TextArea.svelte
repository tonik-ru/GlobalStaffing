<!--
    BBA TextArea
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        <TextArea placeholder="" className="" componentClass="" bind:value={propName} />

-->
<script lang="ts">
	import { Label } from '$lib/services/elements';

	/* Element options */
	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbTextArea-' + randomN;
	export let name = 'bbTextArea-' + randomN;
	export let value: any = null;
	export let label = '';
	export let className: string = '';
	export let componentClass: string = '';
	export let placeholder: string = '';
	export let selectAll = undefined;
	export let onInput: any = undefined;
	export let ref: any = null;
	export let disabled = false;
	export let required: boolean | undefined = undefined;
	export let height = 80;
	/* End element options */

	if (disabled) required = false;

	// onDestroy(() => {
	//     value = "";
	// });

	/* HIGHLIGHT ON INPUT FOCUS OPTION */
	let highlightOnFocus: any = undefined;
	if (selectAll != undefined && value != '') {
		highlightOnFocus = () => {
			ref.select();
		};
	}

	const textAreaInput = () => {
		if (!ref) return;
		if (ref.value && ref.classList.contains('error')) {
			ref.classList.remove('error');
		}
	};
</script>

<div class="bbTextArea {className}">
	{#if label != ''}
		<Label text={label} />
	{/if}
	<!-- bind:this="{ref}" -->
	<textarea
		{id}
		name={id != '' && !id.startsWith('bbTextArea') && name.startsWith('bbTextArea') ? id : name}
		on:focus={highlightOnFocus || undefined}
		class="form-control{componentClass != '' ? ' ' + componentClass : ''}"
		bind:this={ref}
		bind:value
		on:input={textAreaInput}
		on:input={onInput || undefined}
		{placeholder}
		data-required={required}
		aria-disabled={disabled || undefined}
		style="min-height:{height}px"
		{...$$restProps}
	/>
</div>

<style>
	/* .bbTextArea textarea {
		min-height: 80px;
	} */
</style>
