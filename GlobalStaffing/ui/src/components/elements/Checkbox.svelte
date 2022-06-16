<!--
    BBA Link
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
        
-->
<script lang="ts">
	import { createEventDispatcher } from 'svelte';
	import { colors } from '../../services/misc/tagsColors';

	let randomN = Math.floor(Math.random() * 10000);
	export let id = 'bbCB-' + randomN;
	export let text = '';
	export let checked = false;
	export let className = '';
	export let componentClass = '';
	export let align = 'center';
	export let required = false;
	export let disabled = false;
	export let size = ''; // nothing = default, sm
	export let pill = false;
	export let bgColor = '';
	export let textColor = '';

	export let name = '';
	export let group: any = '';
	export let value = undefined;

	const dispatch = createEventDispatcher();
	if (disabled) required = false;

	let ref;

	const handleClick = (event) => {
		let t;
		if (event && event.target) {
			t = event.target;
			// PREVENT CHECKING A CHECKBOX IF LINK WAS CLICKED/BUTTON - EXAMPLE TERMS OF USE LINK...
			if (t && (t.nodeName == 'A' || t.nodeName == 'BUTTON')) {
				return false;
			}
		}

		checked = !checked;
		if (ref && checked) ref.classList.remove('error');
		dispatch('checked', { checked });
		if (checked) {
			dispatch('check');
		} else {
			dispatch('uncheck');
		}
	};

	$: updateChekbox(group);
	$: updateGroup(checked);

	function updateChekbox(group) {
		if (!group) return;
		checked = group.indexOf(value) >= 0;
	}

	function updateGroup(checked) {
		if (!group) return;
		const index = group.indexOf(value);
		if (checked) {
			if (index < 0) {
				group.push(value);
				group = group;
			}
		} else {
			if (index >= 0) {
				group.splice(index, 1);
				group = group;
			}
		}
	}

	const matchingTextColor = (bgColor) => {
		let color: any = colors.filter((c) => c.bg === bgColor);
		if (color.length) {
			return color[0].text;
		}
		return '#000';
	};
</script>

<div
	bind:this={ref}
	class="bbCB {className} {disabled ? 'disabled' : ''} {size} {pill ? 'pill btn round' : ''} {pill && checked ? 'btn-primary active' : pill ? 'btn-default' : ''} {pill && size
		? 'btn-' + size + ''
		: ''}"
	aria-checked={checked || undefined}
	aria-required={required || undefined}
	aria-disabled={disabled || undefined}
	on:click={handleClick}
	{...$$restProps}
	style={bgColor && pill && !checked ? `background-color:${bgColor}; color:${matchingTextColor(bgColor)}` : ''}>
	{#if group}
		<input {id} type="checkbox" bind:checked {name} bind:group value={value || undefined} />
	{:else}
		<input {id} type="checkbox" bind:checked {name} value={value || undefined} />
	{/if}
	<div class="d-flex flow-column align-items-{align} gap-1 {componentClass}">
		{#if !pill}
			<div class="cb db p-r" />
			<div class="cb_c">
				{text}<slot />
			</div>
		{:else}
			{text}<slot />
		{/if}
	</div>
</div>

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
	.bbCB.error .cb::before {
		border: 2px solid var(--color-danger);
	}
	.bbCB .cb::before {
		position: absolute;
		top: 0;
		left: 0;
		display: block;
		width: 100%;
		border-radius: var(--border-radius);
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
	.bbCB input:checked + div .cb::before {
		background: var(--bg-primary);
		border-color: var(--bg-primary);
	}
	.bbCB input:checked + div .cb::after {
		background-image: url("data:image/svg+xml,%3csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 8 8'%3e%3cpath fill='%23fff' d='M6.564.75l-3.59 3.612-1.538-1.55L0 4.26 2.974 7.25 8 2.193z'/%3e%3c/svg%3e");
	}
</style>
