<script lang="ts">
	import { Label } from '$lib/services/elements';

	export let onClick: any = undefined,
		className: string = '',
		required = false,
		disabled: boolean | undefined = undefined,
		label: string = '',
		tip: string = '';

	let group = '',
		ref: any,
		isChecked = false,
		error = false,
		randomN = Math.floor(Math.random() * 10000);
	if (group == '') group = 'tGroup-' + randomN;

	const handleClick = () => {
		let chilActive = false;
		if (ref) {
			for (let child of ref.children) {
				if (child.classList.contains('active')) {
					chilActive = true;
					break;
				}
			}
		}
		isChecked = chilActive;
		if (isChecked) {
			error = false;
			ref.classList.remove('error');
		} else {
			error = true;
		}
	};
</script>

{#if label}
	<Label text={label} {tip} />
{/if}
<div
	bind:this={ref}
	id={group}
	class="bbToggleGroup d-flex gap-2 {className}"
	class:disabled
	class:error
	on:click|preventDefault={onClick}
	on:click|preventDefault={required ? () => handleClick() : undefined}
	{...$$restProps}
	aria-required={required || undefined}
	aria-checked={isChecked || undefined}
>
	<slot />
</div>

<style>
	.bbToggleGroup.error {
		outline-width: 2px;
		outline-color: var(--color-danger);
		outline-offset: 2px;
		outline-style: solid;
		border-radius: var(--border-radius);
	}
</style>
