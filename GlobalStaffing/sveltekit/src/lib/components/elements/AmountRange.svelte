<script lang="ts">
	import { Label, Input } from '$lib/services/elements';

	export let label: string = '';
	export let tip: string = '';
	export let required: boolean = false;
	export let className: string = '';
	export let componentClass: string = '';
	export let componentDefaulClasses: string = 'form-control b-0 px-1';
	export let labelClass: string = '';
	export let elementClass: string = '';
	export let bgInputClass: string = 'bg-input';
	export let borderPill: boolean = false;
	export let startAmount: string | number | undefined = '';
	export let endAmount: string | number | undefined = '';
	export let size: string = 'md';
	export let width: number | string | undefined = undefined;
	export let placeholderStart: string = '';
	export let placeholderEnd: string = '';
	export let format: '' | String | 'currency' | '%' | 'int%' = '';
	export let selectAllOnFocus: boolean = false;

	let ref: HTMLDivElement;
</script>

<div
	bind:this={ref}
	class="bbAmountRange bbDaterange flex flex-col {className}"
	style="width: {width ? (typeof width === 'number' ? width + 'px' : width) : 'auto'};"
	data-required={required}
	data-filled={startAmount && endAmount ? 'true' : 'false'}
>
	{#if label}
		<Label text={label} {tip} className={labelClass} />
	{/if}

	<div class="b-1 b-r {bgInputClass} flex flex-row items-center gap-1 {elementClass}" class:br-100={borderPill}>
		<div class="flex-1">
			<Input
				className="w-full!"
				componentClass="{componentDefaulClasses} {componentClass} {size} text-center"
				placeholder={placeholderStart}
				inputmode="decimal"
				type="text"
				{format}
				bind:valueUnmasked={startAmount}
				selectAll={selectAllOnFocus}
			/>
		</div>
		<span class={bgInputClass}>-</span>
		<div class="flex-1">
			<Input
				className="w-full!"
				componentClass="{componentDefaulClasses} {componentClass} {size} text-center"
				placeholder={placeholderEnd}
				inputmode="decimal"
				type="text"
				{format}
				bind:valueUnmasked={endAmount}
				selectAll={selectAllOnFocus}
			/>
		</div>
	</div>
</div>
