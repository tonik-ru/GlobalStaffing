<script lang="ts">
	import type { PageData } from './$types';
	import { RecurringModals } from '../../../components/modals/recurringModals';
	import { onMount } from 'svelte';
	import { goto } from '$app/navigation';

	onMount(() => {
		const recurringModals = new RecurringModals();
		recurringModals.noPermissions('');
		goto('/');
	});

	export let data: PageData;
</script>
