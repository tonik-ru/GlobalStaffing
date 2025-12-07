<script lang="ts">
	import type { PageData } from './$types';
	import Editor from '$lib/components/Sequencer/Editor.svelte';

	export let data: PageData;
</script>

<Editor />
