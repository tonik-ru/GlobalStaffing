<!--
    BBA Label
    Developer: Nejc Fleimisch Bezlaj
    Example of use:
    <Phone className="w100 mb-3" label={_.GetLabel("Mobile Phone")} required bind:phoneNumber={phoneN} bind:phoneCode={phoneC} bind:selectedValue={countryCode} />
        
-->
<script lang="ts">
	import { onMount } from 'svelte';

	import { Dropdown, Input, Label } from '../../services/elements';
	import _ from '../../services/utilities/languages';
	import { getCountries } from '../../services/misc/getCountriesStates';
	import { Regex } from '../../services/utilities/regex';

	export let className = '',
		label = '',
		required,
		phoneCode = '',
		phoneNumber = '',
		selectedValue = '',
		size = 'lg',
		codePlaceholder = 'Code',
		placeholder = 'Phone Number',
		disabled = false,
		hideCountryCode = false;

	let countries;
	onMount(async () => {
		countries = await getCountries();
		if (phoneCode && !selectedValue) selectedValue = phoneCode;
	});

	const focusInput = (selectedValue) => {
		if (!selectedValue) return;

		let ddIn = document.querySelector<HTMLInputElement>('.phDDIn');
		if (ddIn) ddIn.focus();
	};

	let tmr;
	const handleInput = () => {
		clearTimeout(tmr);
		setTimeout(() => {
			if (phoneNumber.indexOf(phoneCode) > -1) {
				phoneNumber = phoneNumber.replace(phoneCode, '');
			} else if (phoneNumber.startsWith('+')) {
				phoneNumber = '';
			}
		}, 100);
	};
</script>

<div class="bbPhone {className}">
	{#if label}
		<Label text={label} />
	{/if}
	<div class="d-flex gap-0">
		{#if !hideCountryCode}
			<Dropdown
				{disabled}
				search
				items={countries}
				{size}
				required
				placeholder={codePlaceholder}
				elementClass="br-h btr0 bbr0"
				className="codesDD"
				flags
				codes
				minimal
				itemsConstructor="text:name,value:code"
				bind:selectedValue
				bind:selectedValue2={phoneCode}
				on:select={() => focusInput(selectedValue)} />
		{/if}
		<Input
			{disabled}
			ID="codeDDIn"
			type="tel"
			pattern={Regex.Phone()}
			className="flex-1"
			{required}
			{placeholder}
			onInput={() => handleInput()}
			componentClass="phDDIn {!hideCountryCode ? 'bl-h btl0 bbl0' : ''}"
			{size}
			bind:value={phoneNumber} />
	</div>
</div>

<style>
	:global(.codesDD) {
		width: 111px !important;
	}
</style>
