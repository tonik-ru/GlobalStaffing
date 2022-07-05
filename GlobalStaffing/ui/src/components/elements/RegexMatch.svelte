<script lang="ts">
	import fetch from '../../services/utilities/fetch';
	import { createEventDispatcher, onMount } from 'svelte';

	export let regex: RegExp = undefined;
	export let regexReject: RegExp = undefined;
	export let value: any = '';
	let match = false;

	const dispatch = createEventDispatcher();

	let mounted = false;
	onMount(async () => {
		checkRegex();
		mounted = true;
	});

	const checkRegex = () => {
		let re;
		if (regex) {
			re = new RegExp(regex);
			if (re.test(value)) {
				match = true;
			} else {
				match = false;
			}
		} else if (regexReject) {
			re = new RegExp(regexReject);
			if (re.test(value)) {
				match = false;
			} else {
				match = true;
			}
		}
	};

	$: {
		if (value && mounted) {
			checkRegex();
		}
	}
</script>

{#if match}
	<slot />
{/if}
