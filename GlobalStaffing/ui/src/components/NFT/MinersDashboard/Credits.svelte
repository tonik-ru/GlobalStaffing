<script lang="ts">
	import { onDestroy, onMount } from 'svelte';
	import {
		SvgIcon,
		Modal,
		Dropzone,
		Checkbox,
		CheckboxBasic,
		Input,
		ChartsMinimal,
		Charts,
		ToggleButton,
		Tags,
		Dropdown,
		Label,
		Button,
		ImageGallery,
		VirtualList,
		DataGrid,
		Search,
		ColorSelector,
		TextArea,
		Link,
		ToggleSwitch,
		Tabs,
	} from '../../../services/elements';
	import { CreditsInterface, Credits } from './services';
	import { menus } from '../../../services/utilities/stores';
	import PageTitle from '../../PageTitle.svelte';
	import { delegate } from 'tippy.js';
	import { fly } from 'svelte/transition';
	import { device } from '../../../services/utilities/general';
	import Data from '../../../services/utilities/data';
	import { ActivityLoader } from '../../../services/loaders';
	import { FormatString } from '../../../services/utilities/format';

	let mounted = false;
	const core = new Credits();

	onMount(async () => {
		//temp move buttons until router. Use router layout when ready
		let btns = document.getElementById('w_pt_btns');
		let pageTitleSlot = document.getElementById('pt_btnSlot');
		if (btns && pageTitleSlot) {
			pageTitleSlot.appendChild(btns);
		}

		mounted = true;
	});
</script>

<div id="w_pt_btns">
	<Button text="Issue Credit" size="lg" className="btn-glow btn-w2" onClick={() => ($CreditsInterface.ui.issueNewCredit = true)} />
</div>

<div class="container">
	{#if mounted}
		<div>Transactions</div>
	{:else}
		<ActivityLoader />
	{/if}
</div>

{#if $CreditsInterface.ui.issueNewCredit}
	<Modal bind:open={$CreditsInterface.ui.issueNewCredit} contentClass="p0" title="Issue Credit" width={650} kind="crystal">
		<div class="row g-3">
			<div class="col-12">asdasdassda</div>
		</div>
	</Modal>
{/if}

<style>
</style>
