<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Modal, Dropzone, Input, ChartsMinimal, Tags, Step, Label, Button, ImageGallery, Context, DataGrid } from '../../services/elements';
	import { Transactions, TransactionsInterface } from './services';
	import PageTitle from '../PageTitle.svelte';
	import { isProduction } from '../../services/utilities/general';

	const core = new Transactions();

	onMount(async () => {});

	onDestroy(() => {});
</script>

{#if !isProduction}
	<!-- TEMPORARY REMOVE ONCE COMPONENT IS FINISHED-->

	<PageTitle title="Transactions">
		<!-- <svelte:fragment slot="button">
            <Button text="Edit Tags" size="lg" className="btn-glow btn-w2" onClick={() => (editTags = !editTags)} />
        </svelte:fragment> -->
	</PageTitle>

	<div class="container">TEST 123</div>
{/if}
