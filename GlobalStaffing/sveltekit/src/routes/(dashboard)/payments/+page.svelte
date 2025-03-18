<script lang="ts">
	import type { PageData } from './$types';
	import ToggleButton from '$elements/ToggleButton.svelte';
	import { PaymentsInterface } from '$lib/components/Payments2/services';

	import FlexParent from '$elements/FlexShell/FlexParent.svelte';
	import FlexChild from '$elements/FlexShell/FlexChild.svelte';
	import Transfer from '$lib/components/Payments2/Transfer.svelte';
	import Pay from '$lib/components/Payments2/Pay.svelte';


	export let data: PageData;
</script>


<div class="">
	<ToggleButton
			nav
			className="AlignCenter dminW60"
			iconPosition="left"
			iconSize={18}
			forceInitialRun
			equalButtonSize
			spread
			items={$PaymentsInterface.ui.wizardStepsBar.initial}
			bind:selectedValue={$PaymentsInterface.ui.wizardType}
		/>
		<!-- on:select={() => payments.handleType($PaymentsInterface.ui.wizardType, true)} -->
</div>

<Transfer />

