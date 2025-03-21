<script lang="ts">
    import type { PageData } from './$types';
    import { PaymentsInterface, Payments } from '$lib/components/Payments3/services';

    import { onMount } from 'svelte';

    export let data: PageData;
    
    let isMounted = false;
    let payments = new Payments();

    onMount(async () => {
        // await payments.init();
        isMounted = true;
    });
</script>

<div class="d-flex flex-column flex-md-row gap-4 w100">
    <div id="payWrapSlot" class="d-flex flex-column gap-4 w100  bg-frame p-4 b-r ss">
        asdasdasdas

    </div>
</div>