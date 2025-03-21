<script lang="ts">
	import type { PageData } from './$types';
	import { device } from '$lib/services/utilities/general';
	import ToggleButton from '$elements/ToggleButton.svelte';
	import { PaymentsInterface } from '$lib/components/Payments3/services';
	import FlexParent from '$elements/FlexShell/FlexParent.svelte';
	import FlexChild from '$elements/FlexShell/FlexChild.svelte';
	import Transfer from '$lib/components/Payments3/Transfer.svelte';
	import Amount from '$lib/components/Payments3/Amount.svelte';
	import Pay from '$lib/components/Payments3/Pay.svelte';
	import Wizard from '$lib/components/Payments3/Wizard.svelte';

	export let data: PageData;
</script>


<Wizard>
	<slot />
</Wizard>
