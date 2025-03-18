<script lang="ts">
    import type { PageData } from './$types';
    import ToggleButton from '$elements/ToggleButton.svelte';
    import { PaymentsInterface } from '$lib/components/Payments2/services';
    import Estimates from '$components/Payments2/Estimates.svelte';

    export let data: PageData;

</script>

<Estimates />