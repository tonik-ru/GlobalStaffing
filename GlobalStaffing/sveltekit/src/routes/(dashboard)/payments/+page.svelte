<script lang="ts">
    import type { PageData } from '../Payment/$types';
    import Wizard from '$lib/components/Payments2/Wizard.svelte';

    export let data: PageData;
</script>

<Wizard />