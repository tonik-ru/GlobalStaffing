<!--
    BBA Link
    Developer: Nejc 
    Example of use:
        
-->
<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { colors } from '$lib/services/misc/tagsColors';
	import { onMount } from 'svelte';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbCB-' + randomN,
		text = '',
		checked = false,
		className = '',
		componentClass = '',
		labelClass = '',
		align = 'center',
		required = false,
		disabled = false,
		size: '' | 'sm' | 'xs' = '', // nothing = default, sm
		pill = false,
		bgColor = '',
		textColor = '',
		name = '',
		group: string[] | undefined = undefined,
		value: string | number | boolean = '';

	const dispatch = createEventDispatcher();
	if (disabled) required = false;

	let ref: HTMLDivElement;
	const handleClick = (event: UI.mouseEventH) => {
		let t;
		if (event && event.target) {
			t = event.target;
			// PREVENT CHECKING A CHECKBOX IF LINK WAS CLICKED/BUTTON - EXAMPLE TERMS OF USE LINK...
			if (t && (t.nodeName == 'A' || t.nodeName == 'BUTTON')) {
				return false;
			}
		}
		checked = !checked;
		if (typeof value === 'boolean') {
			if (checked) {
				value = true;
			} else {
				value = false;
			}
		}
		if (ref && checked) ref.classList.remove('error');
		dispatch('checked', { checked });
		if (checked) {
			dispatch('check');
		} else {
			dispatch('uncheck');
		}
		dispatch('change', { checked });
	};

	$: updateChekbox(group);
	$: updateGroup(checked);

	let isMounted = false;
	onMount(() => {
		if (typeof value === 'boolean') {
			if (value === true) {
				checked = true;
			} else {
				checked = false;
			}
		}
		isMounted = true;
	});

	function updateChekbox(group: string[] | undefined) {
		if (group === undefined) return;
		checked = group.indexOf(value.toString()) >= 0;
	}

	function updateGroup(checked: boolean) {
		if (group === undefined) return;
		const index = group.indexOf(value.toString());
		if (checked) {
			if (index < 0) {
				group.push(value.toString());
				group = group;
			}
		} else {
			if (index >= 0) {
				group.splice(index, 1);
				group = group;
			}
		}
	}

	const matchingTextColor = (bgColor: string) => {
		let color: { bg: string; text: string }[] = colors.filter((c) => c.bg === bgColor);
		if (color.length) {
			return color[0].text;
		}
		return '#000';
	};
</script>

{#if isMounted}
	<div
		bind:this={ref}
		class="bbCB {className} {disabled ? 'disabled' : ''} {size} {pill ? 'pill btn round' : ''} {pill && checked ? 'btn-primary active' : pill ? 'btn-default' : ''} {pill && size
			? 'btn-' + size + ''
			: ''}"
		aria-checked={checked || undefined}
		data-required={required || undefined}
		aria-disabled={disabled || undefined}
		on:click={handleClick}
		{...$$restProps}
		style={bgColor && pill && !checked ? `background-color:${bgColor}; color:${matchingTextColor(bgColor)}` : ''}
		role="button"
		tabindex="0"
	>
		{#if group?.length}
			<input {id} type="checkbox" bind:checked {name} bind:group value={value || undefined} />
		{:else}
			<input {id} type="checkbox" bind:checked {name} value={value || undefined} />
		{/if}
		<div class="d-flex flow-column align-items-{align} gap-15 {componentClass}">
			{#if !pill}
				<div class="cb db position-relative">
					<span style={checked ? `background-color:${bgColor}; border-color:${bgColor} ` : ''}></span>
				</div>

				{#if text || $$slots.default}
					<div class="cb_c {labelClass}">
						{text}<slot />
					</div>
				{/if}
			{:else}
				{text}<slot />
			{/if}
		</div>
	</div>
{/if}

<style>
	.bbCB input {
		display: none;
	}
	.bbCB > div {
		cursor: pointer;
	}
	.bbCB .cb {
		width: 21px;
		height: 21px;
		min-width: 21px;
	}
	.cb_c {
		line-height: 21px;
	}
	.bbCB.sm .cb {
		width: 16px;
		height: 16px;
		min-width: 16px;
	}
	.bbCB.sm .cb_c {
		line-height: 21px;
		font-size: 90%;
	}

	.bbCB.xs .cb {
		width: 14px;
		height: 14px;
		min-width: 14px;
	}
	.bbCB.xs .cb_c {
		line-height: 18px;
		font-size: 80%;
	}
	.bbCB.error .cb span {
		border: 2px solid var(--color-danger);
	}
	.bbCB .cb span {
		position: absolute;
		top: 0;
		left: 0;
		display: block;
		width: 100%;
		border-radius: 4px;
		height: 100%;
		pointer-events: none;
		content: '';
		background-color: var(--bg-white);
		border: 1px solid var(--border-color-dark);
	}
	.bbCB .cb::after {
		position: absolute;
		top: 0;
		left: 0;
		display: block;
		width: 100%;
		height: 100%;
		content: '';
		background: no-repeat 50% / 50% 50%;
	}
	.bbCB input:checked + div .cb span {
		background: var(--bba-primary);
		border-color: var(--bba-primary);
	}
	.bbCB input:checked + div .cb::after {
		background-image: url("data:image/svg+xml,%3csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 8 8'%3e%3cpath fill='%23fff' d='M6.564.75l-3.59 3.612-1.538-1.55L0 4.26 2.974 7.25 8 2.193z'/%3e%3c/svg%3e");
	}
</style>
