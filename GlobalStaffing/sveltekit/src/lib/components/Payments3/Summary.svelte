<script lang="ts">
    import { PaymentsInterface } from './services';
    import Dropdown from '$elements/Dropdown.svelte';
    import Input from '$elements/Input.svelte';
    import RouteSettings from './Components/RouteSettings.svelte';
</script>

<!-- <h6 class="fs110 m-0 p-0">Transfer Estimates</h6> -->

<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 bg-frame p-4 b-r ss">
    <span class="t-6 lh-sm m-0 p-0">Sending</span>
</div>

<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 bg-frame p-4 b-r ss">
    <span class="t-6 lh-sm m-0 p-0">Receiving</span>
</div>

<div id="paymentsSummary" class="d-flex flex-column gap-2 w100 p-0">
    <RouteSettings />
</div>

<style>
    .routeSettings tr td {padding:3px 0;}
</style>