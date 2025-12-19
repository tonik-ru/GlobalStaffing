<!--
    BBA Phone
    Developer: Nejc 
    Example of use:
    <Phone className="w-full! mb-3" label={_.GetLabel("Mobile Phone")} required bind:phoneNumber={phoneN} bind:phoneCode={phoneC} bind:selectedValue={countryCode} />
        
-->
<script lang="ts">
	import { onMount } from 'svelte';
	import { Dropdown, Input, Label } from '$lib/services/elements';
	import _ from '$lib/services/utilities/languages';
	import { getCountries } from '$lib/services/misc/getCountriesStates';
	import { Regex } from '$lib/services/utilities/regex';
	import { phone } from 'phone';

	export let className = '',
		label = '',
		tip = '',
		required = false,
		phoneCode = '',
		phoneCountry: any = '',
		phoneNumber = '',
		fullNumber = '',
		size: 'lg' | 'xs' | 'sm' | 'md' | 'xl' | 'xxl' = 'lg',
		codePlaceholder = 'Code',
		placeholder = 'Phone Number',
		disabled = false,
		hideCountryCode = false,
		defaultPhoneCountry = '';

	let countries: any, tmr: NodeJS.Timeout;

	onMount(async () => {
		countries = await getCountries();
		if (defaultPhoneCountry) {
			phoneCountry = defaultPhoneCountry;
		}
		parseFullNumber();
	});

	const focusInput = (selectedValue: any) => {
		if (!selectedValue) return;

		let ddIn = document.querySelector<HTMLInputElement>('.phDDIn');
		if (ddIn) ddIn.focus();

		combineNumer();
	};

	const handleInput = () => {
		clearTimeout(tmr);
		tmr = setTimeout(() => {
			if (phoneNumber.startsWith('+' + phoneCode)) {
				phoneNumber = phoneNumber.replace('+' + phoneCode, '');
			} else if (phoneNumber.startsWith('00' + phoneCode)) {
				phoneNumber = phoneNumber.replace('00' + phoneCode, '');
			}
			combineNumer();
		}, 100);
	};

	const combineNumer = () => {
		fullNumber = '+' + phoneCode + phoneNumber;
	};

	const parseFullNumber = () => {
		if (fullNumber && !phoneNumber) {
			let parsed = phone(fullNumber);
			// let match: any = fullNumber.matchAll(Regex.phoneFullSplit());
			// let matchArr = [...match];
			if ((fullNumber.startsWith('+') || fullNumber.startsWith('00')) && parsed.isValid) {
				phoneNumber = parsed.phoneNumber.split(parsed.countryCode)[1];
				phoneCode = parsed.countryCode;
				let codeNoPlus = phoneCode.startsWith('+') ? phoneCode.split('+')[1] : phoneCode;
				// phoneCountry = countries.find((i: any) => i.phoneCode == codeNoPlus);
				// phoneCountry = phoneCountry['code'];
				phoneCountry = parsed.countryIso2;
			} else {
				phoneNumber = fullNumber;
			}
		}
	};
</script>

<div class="bbPhone {className}">
	{#if label}
		<Label text={label} {tip} />
	{/if}
	<div class="flex gap-0">
		{#if !hideCountryCode}
			<Dropdown
				{disabled}
				search
				items={countries}
				{size}
				{required}
				placeholder={codePlaceholder}
				elementClass="br-h btr0 bbr0"
				className="codesDD"
				flags
				dropdownMinWidth={300}
				codes
				minimal
				itemsConstructor="text:name,value:code,value2:phoneCode"
				bind:selectedValue={phoneCountry}
				bind:selectedValue2={phoneCode}
				on:select={() => focusInput(phoneCode)}
			/>
		{/if}
		<Input
			{disabled}
			ID="codeDDIn"
			inputmode="tel"
			pattern={Regex.Phone()}
			className="flex-1"
			{required}
			{placeholder}
			onInput={() => handleInput()}
			componentClass="phDDIn {!hideCountryCode ? 'bl-h btl0 bbl0' : ''}"
			{size}
			bind:value={phoneNumber}
		/>
	</div>
</div>

<style>
	:global(.codesDD) {
		width: 120px !important;
	}
</style>
