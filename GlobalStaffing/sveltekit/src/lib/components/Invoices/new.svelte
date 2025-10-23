<script lang="ts">
	import _ from '$lib/services/utilities/languages';
	import { FormatString } from '$lib/services/utilities/format';
	import { Dates } from '$lib/services/utilities/dates';
	import { permissions } from '$lib/services/utilities/permissions';
	import { Button, Context, Grid, Label, Link, Device, ModalHandler, Ticket } from '$lib/services/elements';
	import Invoice from './Invoice.svelte';
	import InvoiceStatus from './InvoiceStatus.svelte';
	import PageTitle from '../PageTitle.svelte';
	import { device } from '$lib/services/utilities/general';
	import { Invoices, InvoicesInterface } from './services';
	import { onMount } from 'svelte';
	import MissingData from '../MissingData.svelte';
	import InvoiceLoader from '../loaders/InvoiceLoader.svelte';
	import ActivityLoader from '../loaders/ActivityLoader.svelte';
	import { goto } from '$app/navigation';
	import { gotoAdvanced } from '$lib/services/utilities/urls';

	const invoices = new Invoices();
	export let edit = false;

	let isMounted = false;
	onMount(async () => {
		// await invoices.loadInvoices();
		isMounted = true;
	});
</script>

{#if isMounted}
	<Invoice {edit} />
{:else}
	<InvoiceLoader />
	<ActivityLoader />
{/if}
