<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import { SvgIcon, Dropdown, Dropzone, Input, ChartsMinimal, Tags, Step, Label, Button, ModalHandler, Context, DataGrid } from '../../services/elements';
	import PageTitle from '../PageTitle.svelte';

	onMount(async () => {});

	onDestroy(() => {});
</script>

<PageTitle title="Reports">
	<!-- <svelte:fragment slot="button">
		<Button text="Edit Tags" size="lg" className="btn-glow btn-w2" onClick={() => (editTags = !editTags)} />
	</svelte:fragment> -->
</PageTitle>

<div class="container">
	<div class="col-4">
		<Dropdown placeholder="Select Report" />
	</div>
</div>
